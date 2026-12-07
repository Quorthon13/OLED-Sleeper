using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// Defines the contract for positioning monitors in the layout view.
    /// </summary>
    public interface IMonitorLayoutService
    {
        /// <summary>
        /// Scales and centers the monitors to fit the container. Only their position and size change.
        /// </summary>
        /// <param name="monitors">The monitors to position.</param>
        /// <param name="containerWidth">The width of the container for layout.</param>
        /// <param name="containerHeight">The height of the container for layout.</param>
        void ArrangeMonitors(IReadOnlyList<MonitorLayoutViewModel> monitors, double containerWidth, double containerHeight);
    }
}