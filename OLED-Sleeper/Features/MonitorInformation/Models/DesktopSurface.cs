namespace OLED_Sleeper.Features.MonitorInformation.Models
{
    /// <summary>
    /// A desktop surface and the panels Windows lists under it.
    /// </summary>
    /// <param name="DeviceName">The surface's GDI device name, such as <c>\\.\DISPLAY1</c>.</param>
    /// <param name="Panels">The panels. Their order has no meaning, and there are several when the surface is duplicated.</param>
    public sealed record DesktopSurface(string DeviceName, IReadOnlyList<SurfacePanel> Panels);
}
