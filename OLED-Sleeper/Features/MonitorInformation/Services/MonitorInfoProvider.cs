using OLED_Sleeper.Features.MonitorInformation.Helpers;
using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.Features.MonitorInformation.Services.Interfaces;
using OLED_Sleeper.Native;
using Serilog;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;

namespace OLED_Sleeper.Features.MonitorInformation.Services
{
    /// <summary>
    /// Reads the attached monitors through the Win32 display APIs and probes them over DDC/CI.
    /// Implements <see cref="IMonitorInfoProvider"/> for dependency injection.
    /// </summary>
    public class MonitorInfoProvider : IMonitorInfoProvider
    {
        private const int MaxQueryAttempts = 3;

        /// <inheritdoc />
        public List<MonitorInfo> GetAllMonitorsBasicInfo()
        {
            var identitiesByDeviceName = MonitorIdentityResolver.Resolve(ReadDesktopSurfaces(), ReadDisplayPaths());
            var monitors = new List<MonitorInfo>();

            NativeMethods.MonitorEnumProc callback = (IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.Rect lprcMonitor, IntPtr dwData) =>
            {
                var mi = new NativeMethods.MonitorInfoEx { cbSize = Marshal.SizeOf(typeof(NativeMethods.MonitorInfoEx)) };
                if (NativeMethods.GetMonitorInfo(hMonitor, ref mi))
                {
                    NativeMethods.GetDpiForMonitor(hMonitor, NativeMethods.MonitorDpiType.MDT_EFFECTIVE_DPI, out uint dpiX, out _);
                    identitiesByDeviceName.TryGetValue(mi.szDevice, out var identity);

                    if (string.IsNullOrEmpty(identity?.HardwareId))
                    {
                        Log.Debug("No hardware ID resolved for {DeviceName}.", mi.szDevice);
                    }

                    monitors.Add(new MonitorInfo
                    {
                        DeviceName = mi.szDevice,
                        HardwareId = identity?.HardwareId ?? string.Empty,
                        TopologyLabel = identity?.TopologyLabel ?? string.Empty,
                        Bounds = new Rect(
                            mi.rcMonitor.left,
                            mi.rcMonitor.top,
                            mi.rcMonitor.right - mi.rcMonitor.left,
                            mi.rcMonitor.bottom - mi.rcMonitor.top),
                        IsPrimary = (mi.dwFlags & NativeMethods.MONITORINFOF_PRIMARY) == NativeMethods.MONITORINFOF_PRIMARY,
                        Dpi = dpiX,
                        DisplayNumber = identity?.DisplayNumber ?? ParseDisplayNumber(mi.szDevice),
                        IsDisplayNumberFallback = identity?.DisplayNumber == null
                    });
                }
                return true;
            };

            NativeMethods.EnumDisplayMonitors(nint.Zero, nint.Zero, callback, nint.Zero);
            return monitors;
        }

        /// <inheritdoc />
        public DdcCiCapabilities GetDdcCiCapabilities(MonitorInfo monitor)
        {
            bool isSupported = false;
            uint maxBrightness = 0;
            string deviceName = monitor.DeviceName;
            NativeMethods.MonitorEnumProc callback = (IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.Rect lprcMonitor, IntPtr dwData) =>
            {
                var mi = new NativeMethods.MonitorInfoEx();
                mi.cbSize = Marshal.SizeOf(mi);
                if (NativeMethods.GetMonitorInfo(hMonitor, ref mi) && mi.szDevice == deviceName)
                {
                    uint count = CountPhysicalMonitors(hMonitor);
                    var physicalMonitors = new NativeMethods.PHYSICAL_MONITOR[count];
                    if (NativeMethods.GetPhysicalMonitorsFromHMONITOR(hMonitor, count, physicalMonitors))
                    {
                        foreach (var physicalMonitor in physicalMonitors)
                        {
                            if (!NativeMethods.GetCapabilitiesStringLength(physicalMonitor.hPhysicalMonitor, out _)) continue;

                            isSupported = true;

                            if (NativeMethods.GetVCPFeatureAndVCPFeatureReply(
                                    physicalMonitor.hPhysicalMonitor, NativeMethods.VCP_CODE_BRIGHTNESS, nint.Zero, out _, out var reportedMax))
                            {
                                maxBrightness = reportedMax;
                            }
                            break;
                        }
                        NativeMethods.DestroyPhysicalMonitors(count, physicalMonitors);
                    }
                }
                return !isSupported; // Stop enumerating once we've found and checked our monitor.
            };

            NativeMethods.EnumDisplayMonitors(nint.Zero, nint.Zero, callback, nint.Zero);
            Log.Debug("DDC/CI probe for {HardwareId} on {DeviceName}: supported {IsSupported}, maximum brightness {MaxBrightness}.",
                monitor.HardwareId, deviceName, isSupported, maxBrightness);
            return new DdcCiCapabilities(isSupported, maxBrightness);
        }

        /// <summary>
        /// Counts the physical monitors behind a display monitor handle. A duplicated desktop surface has one
        /// per panel, and <see cref="NativeMethods.GetPhysicalMonitorsFromHMONITOR"/> fails outright unless the
        /// array it is handed is exactly that size.
        /// </summary>
        /// <param name="hMonitor">Handle to the display monitor.</param>
        /// <returns>The number of physical monitors, or one when the count could not be read.</returns>
        private static uint CountPhysicalMonitors(nint hMonitor)
        {
            if (!NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(hMonitor, out uint count) || count == 0)
            {
                return 1;
            }

            return count;
        }

        /// <summary>
        /// Reads the surfaces that make up the desktop and the panels listed under each one.
        /// </summary>
        /// <returns>The desktop surfaces.</returns>
        private static List<DesktopSurface> ReadDesktopSurfaces()
        {
            var surfaces = new List<DesktopSurface>();
            var adapter = new NativeMethods.DISPLAY_DEVICE { cb = Marshal.SizeOf(typeof(NativeMethods.DISPLAY_DEVICE)) };

            for (uint adapterIndex = 0; NativeMethods.EnumDisplayDevices(null, adapterIndex, ref adapter, 0); adapterIndex++)
            {
                if ((adapter.StateFlags & NativeMethods.DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) == 0) continue;

                surfaces.Add(new DesktopSurface(adapter.DeviceName, ReadSurfacePanels(adapter.DeviceName)));
            }

            return surfaces;
        }

        /// <summary>
        /// Reads the panels Windows lists under a desktop surface.
        /// </summary>
        /// <param name="surfaceDeviceName">The surface's device name, such as <c>\\.\DISPLAY1</c>.</param>
        /// <returns>The panels. The hardware ID is empty on a panel that reported none.</returns>
        private static List<SurfacePanel> ReadSurfacePanels(string surfaceDeviceName)
        {
            var panels = new List<SurfacePanel>();
            var monitorDevice = new NativeMethods.DISPLAY_DEVICE { cb = Marshal.SizeOf(typeof(NativeMethods.DISPLAY_DEVICE)) };

            for (uint childIndex = 0; NativeMethods.EnumDisplayDevices(surfaceDeviceName, childIndex, ref monitorDevice, 0); childIndex++)
            {
                string hardwareId = monitorDevice.DeviceID ?? string.Empty;
                bool devicePathRead = NativeMethods.EnumDisplayDevices(
                    surfaceDeviceName, childIndex, ref monitorDevice, NativeMethods.EDD_GET_DEVICE_INTERFACE_NAME);

                panels.Add(new SurfacePanel(hardwareId, devicePathRead ? monitorDevice.DeviceID ?? string.Empty : string.Empty));
            }

            return panels;
        }

        /// <summary>
        /// Reads the display path of every connected panel. Panels turned off in the Windows display settings are included.
        /// </summary>
        /// <returns>The paths, active ones first. Empty when the display configuration could not be read.</returns>
        private static List<DisplayPath> ReadDisplayPaths()
        {
            return QueryDisplayPaths()
                .Where(path => IsActive(path) || path.targetInfo.targetAvailable)
                .DistinctBy(path => (path.targetInfo.adapterId, path.targetInfo.id))
                .Select(path => new DisplayPath(
                    ((long)path.targetInfo.adapterId.HighPart << 32) | path.targetInfo.adapterId.LowPart,
                    path.targetInfo.id,
                    ReadDevicePath(path.targetInfo),
                    IsActive(path) ? ReadGdiDeviceName(path.sourceInfo) : string.Empty,
                    IsActive(path)))
                .ToList();
        }

        /// <summary>
        /// Asks Windows for every possible display path, and tries again if the displays change during the query.
        /// </summary>
        /// <returns>The paths, active ones first. Empty when they could not be read.</returns>
        private static NativeMethods.DISPLAYCONFIG_PATH_INFO[] QueryDisplayPaths()
        {
            int result = NativeMethods.ERROR_INSUFFICIENT_BUFFER;

            for (int attempt = 0; attempt < MaxQueryAttempts && result == NativeMethods.ERROR_INSUFFICIENT_BUFFER; attempt++)
            {
                result = NativeMethods.GetDisplayConfigBufferSizes(
                    NativeMethods.QDC_ALL_PATHS, out uint pathCount, out uint modeCount);
                if (result != NativeMethods.ERROR_SUCCESS) break;

                var paths = new NativeMethods.DISPLAYCONFIG_PATH_INFO[pathCount];
                var modes = new NativeMethods.DISPLAYCONFIG_MODE_INFO[modeCount];

                result = NativeMethods.QueryDisplayConfig(
                    NativeMethods.QDC_ALL_PATHS, ref pathCount, paths, ref modeCount, modes, nint.Zero);
                if (result == NativeMethods.ERROR_SUCCESS) return paths[..(int)pathCount];
            }

            Log.Debug("The display configuration could not be read. Win32 error {ErrorCode}.", result);
            return [];
        }

        /// <summary>
        /// Determines whether a display path is part of the desktop.
        /// </summary>
        /// <param name="path">The display path.</param>
        /// <returns>True when the path is active; otherwise, false.</returns>
        private static bool IsActive(NativeMethods.DISPLAYCONFIG_PATH_INFO path) =>
            (path.flags & NativeMethods.DISPLAYCONFIG_PATH_ACTIVE) != 0;

        /// <summary>
        /// Reads the GDI device name of the desktop surface on a display path.
        /// </summary>
        /// <param name="source">The path's source, which is the desktop surface.</param>
        /// <returns>The device name, such as <c>\\.\DISPLAY1</c>. Empty when it could not be read.</returns>
        private static string ReadGdiDeviceName(NativeMethods.DISPLAYCONFIG_PATH_SOURCE_INFO source)
        {
            var sourceName = new NativeMethods.DISPLAYCONFIG_SOURCE_DEVICE_NAME
            {
                header = new NativeMethods.DISPLAYCONFIG_DEVICE_INFO_HEADER
                {
                    type = NativeMethods.DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME,
                    size = (uint)Marshal.SizeOf(typeof(NativeMethods.DISPLAYCONFIG_SOURCE_DEVICE_NAME)),
                    adapterId = source.adapterId,
                    id = source.id
                }
            };

            return NativeMethods.DisplayConfigGetDeviceInfo(ref sourceName) == NativeMethods.ERROR_SUCCESS
                ? sourceName.viewGdiDeviceName
                : string.Empty;
        }

        /// <summary>
        /// Reads the device interface path of the panel on a display path.
        /// </summary>
        /// <param name="target">The path's target, which is the panel.</param>
        /// <returns>The device interface path. Empty when it could not be read.</returns>
        private static string ReadDevicePath(NativeMethods.DISPLAYCONFIG_PATH_TARGET_INFO target)
        {
            var targetName = new NativeMethods.DISPLAYCONFIG_TARGET_DEVICE_NAME
            {
                header = new NativeMethods.DISPLAYCONFIG_DEVICE_INFO_HEADER
                {
                    type = NativeMethods.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME,
                    size = (uint)Marshal.SizeOf(typeof(NativeMethods.DISPLAYCONFIG_TARGET_DEVICE_NAME)),
                    adapterId = target.adapterId,
                    id = target.id
                }
            };

            return NativeMethods.DisplayConfigGetDeviceInfo(ref targetName) == NativeMethods.ERROR_SUCCESS
                ? targetName.monitorDevicePath
                : string.Empty;
        }

        /// <summary>
        /// Parses the display number from a device name string.
        /// </summary>
        /// <param name="deviceName">The device name string.</param>
        /// <returns>The display number if found, otherwise -1.</returns>
        private static int ParseDisplayNumber(string deviceName)
        {
            var match = Regex.Match(deviceName, @"\d+$");
            if (match.Success && int.TryParse(match.Value, out int number))
            {
                return number;
            }
            return -1;
        }
    }
}
