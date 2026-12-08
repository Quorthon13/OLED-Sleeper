namespace OLED_Sleeper.Features.MonitorInformation.Models
{
    /// <summary>
    /// A panel that Windows lists under a desktop surface.
    /// </summary>
    /// <param name="HardwareId">The panel's hardware ID. Empty when Windows reported none.</param>
    /// <param name="DevicePath">The panel's device interface path. Empty when it could not be read.</param>
    public sealed record SurfacePanel(string HardwareId, string DevicePath);
}
