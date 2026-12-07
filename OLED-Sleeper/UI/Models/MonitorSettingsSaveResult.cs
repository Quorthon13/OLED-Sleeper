using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.UI.Models
{
    /// <summary>
    /// The result of an attempt to save the monitor settings.
    /// </summary>
    /// <param name="Outcome">How the attempt ended.</param>
    /// <param name="InvalidMonitors">The invalid monitors. Empty unless the outcome is
    /// <see cref="MonitorSettingsSaveOutcome.Invalid"/>.</param>
    public record MonitorSettingsSaveResult(
        MonitorSettingsSaveOutcome Outcome,
        IReadOnlyList<MonitorLayoutViewModel> InvalidMonitors);
}
