using OLED_Sleeper.UI.Resources;
using OLED_Sleeper.UI.Services.Interfaces;
using System.Windows;

namespace OLED_Sleeper.UI.Services
{
    /// <summary>
    /// Prompts through <see cref="IDialogService"/>, saving the settings on Yes and discarding them on No.
    /// </summary>
    public class UnsavedSettingsService(
        IUnsavedSettings unsavedSettings,
        IDialogService dialogService) : IUnsavedSettingsService
    {
        /// <summary>
        /// True while a prompt is open. The tray menu still works during that time.
        /// </summary>
        private bool _isAsking;

        /// <inheritdoc />
        public bool ConfirmHide() => Confirm(Strings.UnsavedChanges_HideQuestion);

        /// <inheritdoc />
        public bool ConfirmExit() => Confirm(Strings.UnsavedChanges_ExitQuestion);

        /// <summary>
        /// Prompts only when there is something to lose. While a prompt is open, focuses it and answers false.
        /// </summary>
        private bool Confirm(string question)
        {
            if (_isAsking)
            {
                dialogService.FocusOpenDialog();
                return false;
            }

            if (!unsavedSettings.IsDirty) return true;

            _isAsking = true;
            try
            {
                return Ask(question);
            }
            finally
            {
                _isAsking = false;
            }
        }

        /// <summary>
        /// Shows the prompt. Yes answers with whether the save succeeded; No discards the changes.
        /// </summary>
        private bool Ask(string question)
        {
            var result = dialogService.AskYesNoCancel(question, Strings.UnsavedChanges_Caption);

            if (result == MessageBoxResult.Cancel) return false;

            if (result == MessageBoxResult.Yes) return unsavedSettings.TrySaveChanges();

            unsavedSettings.DiscardChanges();
            return true;
        }
    }
}
