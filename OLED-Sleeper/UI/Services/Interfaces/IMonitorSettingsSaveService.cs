using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// Validates the configured monitors and writes them to the settings file.
    /// </summary>
    public interface IMonitorSettingsSaveService
    {
        /// <summary>
        /// Validates the supplied monitors and saves them. Nothing is written when any of them is invalid. Only
        /// monitors that were written are marked as no longer holding unsaved changes.
        /// </summary>
        /// <param name="monitors">The monitors whose configuration should be saved.</param>
        /// <returns>The result of the save.</returns>
        MonitorSettingsSaveResult Save(IReadOnlyList<MonitorLayoutViewModel> monitors);
    }
}
