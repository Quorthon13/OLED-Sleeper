using OLED_Sleeper.Features.MonitorInformation.Models;
using System.Text.RegularExpressions;

namespace OLED_Sleeper.Features.MonitorInformation.Helpers
{
    /// <summary>
    /// Numbers displays the way the Windows display settings do. This is a static helper class and does not hold any state.
    /// </summary>
    public static class DisplayNumbering
    {
        /// <summary>
        /// Numbers every connected panel, starting at 1. Panels are sorted by graphics adapter and then by connector,
        /// and a panel that is turned off still gets a number.
        /// </summary>
        /// <param name="displayPaths">The paths of every connected panel, in any order.</param>
        /// <returns>The display numbers, keyed by device path. Keys are not case-sensitive.</returns>
        public static Dictionary<string, int> Assign(IEnumerable<DisplayPath> displayPaths)
        {
            return displayPaths
                .Where(path => !string.IsNullOrEmpty(path.DevicePath))
                .DistinctBy(path => path.DevicePath, StringComparer.OrdinalIgnoreCase)
                .OrderBy(path => path.AdapterId)
                .ThenBy(GetConnectorId)
                .Select((path, index) => (path.DevicePath, Number: index + 1))
                .ToDictionary(entry => entry.DevicePath, entry => entry.Number, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Reads the connector ID from a panel's device path. This ID stays the same while the panel is duplicated.
        /// </summary>
        /// <param name="path">The display path.</param>
        /// <returns>The connector ID, or the target ID when the device path has no connector ID.</returns>
        private static uint GetConnectorId(DisplayPath path)
        {
            var match = Regex.Match(path.DevicePath, @"&UID(\d+)#", RegexOptions.IgnoreCase);
            return match.Success && uint.TryParse(match.Groups[1].Value, out uint connectorId)
                ? connectorId
                : path.TargetId;
        }
    }
}
