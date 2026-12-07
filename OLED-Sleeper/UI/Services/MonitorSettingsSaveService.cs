using OLED_Sleeper.Features.UserSettings.Services.Interfaces;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.UI.Services
{
    /// <summary>
    /// Saves monitor settings through <see cref="IMonitorSettingsFileService"/>.
    /// </summary>
    public class MonitorSettingsSaveService(IMonitorSettingsFileService settingsService) : IMonitorSettingsSaveService
    {
        /// <inheritdoc />
        public MonitorSettingsSaveResult Save(IReadOnlyList<MonitorLayoutViewModel> monitors)
        {
            var invalidMonitors = monitors.Where(m => !m.Configuration.IsValid).ToList();
            if (invalidMonitors.Count > 0)
            {
                return new MonitorSettingsSaveResult(MonitorSettingsSaveOutcome.Invalid, invalidMonitors);
            }

            if (!settingsService.TrySaveSettings(monitors.Select(m => m.Configuration.ToSettings()).ToList()))
            {
                return new MonitorSettingsSaveResult(MonitorSettingsSaveOutcome.WriteFailed, []);
            }

            foreach (var monitor in monitors)
            {
                monitor.Configuration.MarkAsSaved();
            }

            return new MonitorSettingsSaveResult(MonitorSettingsSaveOutcome.Saved, []);
        }
    }
}
