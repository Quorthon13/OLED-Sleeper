using OLED_Sleeper.UI.Commands;
using OLED_Sleeper.UI.Resources;
using System.Windows.Input;

namespace OLED_Sleeper.UI.ViewModels
{
    /// <summary>
    /// ViewModel for the dialog that says the settings could not be saved. Its result is the monitor the user
    /// picked to go to, or null when they picked none.
    /// </summary>
    public class SaveErrorViewModel : DialogViewModel<MonitorLayoutViewModel?>
    {
        /// <summary>
        /// Gets the invalid monitors. Empty when the settings are valid but could not be written.
        /// </summary>
        public IReadOnlyList<MonitorLayoutViewModel> Monitors { get; }

        /// <inheritdoc />
        public override string Heading => Monitors.Count switch
        {
            0 => Strings.SaveError_HeadingWriteFailed,
            1 => Strings.SaveError_HeadingOneMonitor,
            _ => Strings.SaveError_HeadingManyMonitors
        };

        /// <inheritdoc />
        public override string Message => Monitors.Count == 0
            ? Strings.SaveError_HintWriteFailed
            : Strings.SaveError_Hint;

        /// <summary>
        /// Command to pick the monitor passed as the parameter.
        /// </summary>
        public ICommand SelectMonitorCommand { get; }

        /// <param name="monitors">The invalid monitors. Empty when the settings are valid but could not be written.</param>
        public SaveErrorViewModel(IReadOnlyList<MonitorLayoutViewModel> monitors) : base(null)
        {
            Monitors = monitors;
            SelectMonitorCommand = new RelayCommand(parameter =>
            {
                if (parameter is MonitorLayoutViewModel monitor) { CloseWith(monitor); }
            });
        }
    }
}
