using OLED_Sleeper.UI.Services.Interfaces;

namespace OLED_Sleeper.UI.ViewModels
{
    /// <summary>
    /// ViewModel for the part of the settings window that shows the open dialog.
    /// </summary>
    public class DialogHostViewModel(IMainWindowActivator mainWindowActivator) : ViewModelBase, IDialogService
    {
        private DialogViewModel? _dialog;

        /// <inheritdoc />
        public DialogViewModel? Dialog
        {
            get => _dialog;
            private set { _dialog = value; OnPropertyChanged(); }
        }

        /// <inheritdoc />
        public async Task<TResult> ShowAsync<TResult>(DialogViewModel<TResult> dialog)
        {
            Dialog?.Cancel();
            Dialog = dialog;

            // The window can be minimized or behind other windows.
            BringToFront();

            var result = await dialog.Result;

            // A dialog opened in this one's place stays open.
            if (Dialog == dialog) { Dialog = null; }

            return result;
        }

        /// <inheritdoc />
        public void BringToFront() => mainWindowActivator.BringToFront();
    }
}
