namespace OLED_Sleeper.Features.MonitorInformation.Models
{
    /// <summary>
    /// The monitor a desktop surface belongs to, and how Windows numbers it.
    /// </summary>
    /// <param name="HardwareId">The hardware ID of the monitor the surface belongs to. Empty when it could not be read.</param>
    /// <param name="DisplayNumber">The monitor's display number. Null when no active display path was found for the surface.</param>
    /// <param name="TopologyLabel">The display numbers of the panels sharing the surface, such as <c>1|2</c>. Empty when it is not duplicated.</param>
    public sealed record MonitorIdentity(string HardwareId, int? DisplayNumber, string TopologyLabel);
}
