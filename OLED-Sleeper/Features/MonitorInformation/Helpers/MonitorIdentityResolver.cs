using OLED_Sleeper.Features.MonitorInformation.Models;
using Serilog;

namespace OLED_Sleeper.Features.MonitorInformation.Helpers
{
    /// <summary>
    /// Works out which monitor each desktop surface belongs to and how Windows numbers it. This is a static helper class and does not hold any state.
    /// </summary>
    public static class MonitorIdentityResolver
    {
        /// <summary>
        /// Works out the identity of every desktop surface.
        /// </summary>
        /// <param name="surfaces">The desktop surfaces.</param>
        /// <param name="displayPaths">The paths of every connected panel. Empty when the display configuration could not be read.</param>
        /// <returns>The identities, keyed by the surface's device name. Keys are not case-sensitive.</returns>
        public static Dictionary<string, MonitorIdentity> Resolve(
            IEnumerable<DesktopSurface> surfaces, IReadOnlyList<DisplayPath> displayPaths)
        {
            var displayNumbers = DisplayNumbering.Assign(displayPaths);
            var activePaths = displayPaths
                .Where(path => path.IsActive && displayNumbers.ContainsKey(path.DevicePath))
                .OrderBy(path => displayNumbers[path.DevicePath])
                .ToList();

            return surfaces.ToDictionary(
                surface => surface.DeviceName,
                surface => Identify(surface, activePaths, displayNumbers),
                StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Works out the identity of one desktop surface. Its monitor is the panel on the surface's own display path.
        /// When there are several such paths, the panel with the lowest display number is used.
        /// </summary>
        /// <param name="surface">The desktop surface.</param>
        /// <param name="activePaths">The active display paths, ordered by display number.</param>
        /// <param name="displayNumbers">The display number of every connected panel, by device path.</param>
        /// <returns>The identity. The hardware ID is the first panel's when no display path matches one of the panels.</returns>
        private static MonitorIdentity Identify(
            DesktopSurface surface, List<DisplayPath> activePaths, Dictionary<string, int> displayNumbers)
        {
            var surfacePath = activePaths.Find(path => IsSame(path.GdiDeviceName, surface.DeviceName));
            var owner = surface.Panels.FirstOrDefault(
                panel => panel.HardwareId.Length > 0 && IsSame(panel.DevicePath, surfacePath?.DevicePath));

            if (owner == null && surface.Panels.Count > 1)
            {
                Log.Debug("{DeviceName} reports {Count} monitors and no active display path named one of them. Falling back to {HardwareId}.",
                    surface.DeviceName, surface.Panels.Count, surface.Panels[0].HardwareId);
            }

            return new MonitorIdentity(
                (owner ?? surface.Panels.FirstOrDefault())?.HardwareId ?? string.Empty,
                surfacePath == null ? null : displayNumbers[surfacePath.DevicePath],
                BuildTopologyLabel(surface, activePaths, displayNumbers));
        }

        /// <summary>
        /// Builds the label Windows shows for a duplicated surface. A panel that is turned off is left out.
        /// </summary>
        /// <param name="surface">The desktop surface.</param>
        /// <param name="activePaths">The active display paths, ordered by display number.</param>
        /// <param name="displayNumbers">The display number of every connected panel, by device path.</param>
        /// <returns>The display numbers from lowest to highest, such as <c>1|2</c>. Empty when the surface is not duplicated.</returns>
        private static string BuildTopologyLabel(
            DesktopSurface surface, List<DisplayPath> activePaths, Dictionary<string, int> displayNumbers)
        {
            var sharingNumbers = surface.Panels
                .Where(panel => activePaths.Exists(path => IsSame(path.DevicePath, panel.DevicePath)))
                .Select(panel => displayNumbers[panel.DevicePath])
                .Order()
                .ToList();

            return sharingNumbers.Count > 1 ? string.Join('|', sharingNumbers) : string.Empty;
        }

        /// <summary>
        /// Compares two device names or device paths. The comparison is not case-sensitive.
        /// </summary>
        /// <param name="first">The first name or path.</param>
        /// <param name="second">The second name or path.</param>
        /// <returns>True when both are the same; otherwise, false.</returns>
        private static bool IsSame(string first, string? second) =>
            string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
    }
}
