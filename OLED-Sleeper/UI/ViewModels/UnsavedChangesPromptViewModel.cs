using OLED_Sleeper.UI.Commands;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Resources;
using System.Windows.Input;

namespace OLED_Sleeper.UI.ViewModels
{
    /// <summary>
    /// ViewModel for the dialog that asks whether to save unsaved changes.
    /// </summary>
    public class UnsavedChangesPromptViewModel : DialogViewModel<UnsavedChangesAnswer>
    {
        /// <summary>
        /// The action that would lose the changes.
        /// </summary>
        private readonly UnsavedChangesReason _reason;

        /// <summary>
        /// Gets the monitors with unsaved changes.
        /// </summary>
        public IReadOnlyList<MonitorLayoutViewModel> Monitors { get; }

        /// <inheritdoc />
        public override string Heading => Monitors.Count == 1
            ? Strings.UnsavedChanges_QuestionOneMonitor
            : Strings.UnsavedChanges_QuestionManyMonitors;

        /// <inheritdoc />
        public override string Message => _reason switch
        {
            UnsavedChangesReason.Exit => Strings.UnsavedChanges_AboutToExit,
            UnsavedChangesReason.Reload => Strings.UnsavedChanges_AboutToReload,
            _ => Strings.UnsavedChanges_AboutToHide
        };

        /// <summary>
        /// Command to save the changes and go ahead.
        /// </summary>
        public ICommand SaveCommand { get; }

        /// <summary>
        /// Command to discard the changes and go ahead.
        /// </summary>
        public ICommand DiscardCommand { get; }

        /// <param name="monitors">The monitors with unsaved changes.</param>
        /// <param name="reason">The action that would lose the changes.</param>
        public UnsavedChangesPromptViewModel(IReadOnlyList<MonitorLayoutViewModel> monitors, UnsavedChangesReason reason)
            : base(UnsavedChangesAnswer.Cancel)
        {
            Monitors = monitors;
            _reason = reason;

            SaveCommand = new RelayCommand(() => CloseWith(UnsavedChangesAnswer.Save));
            DiscardCommand = new RelayCommand(() => CloseWith(UnsavedChangesAnswer.Discard));
        }
    }
}
