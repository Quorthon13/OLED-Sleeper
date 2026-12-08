namespace OLED_Sleeper.Features.MonitorInformation.Models
{
    /// <summary>
    /// A display path, which connects a panel to the desktop surface it shows.
    /// </summary>
    /// <param name="AdapterId">The locally unique ID of the graphics adapter the panel is connected to.</param>
    /// <param name="TargetId">The adapter's ID for the panel. Windows changes it while the panel is duplicated.</param>
    /// <param name="DevicePath">The panel's device interface path. Empty when it could not be read.</param>
    /// <param name="GdiDeviceName">The surface's GDI device name, such as <c>\\.\DISPLAY1</c>. Empty when the path is not active.</param>
    /// <param name="IsActive">False when the panel is connected but turned off in the Windows display settings.</param>
    public sealed record DisplayPath(
        long AdapterId, uint TargetId, string DevicePath, string GdiDeviceName, bool IsActive);
}
