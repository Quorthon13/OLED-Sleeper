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
        /// <inheritdoc />
        public bool ConfirmHide() => Confirm(Strings.UnsavedChanges_HideQuestion);

        /// <inheritdoc />
        public bool ConfirmExit() => Confirm(Strings.UnsavedChanges_ExitQuestion);

        /// <summary>
        /// Prompts only when there is something to lose. Yes answers with whether the save succeeded;
        /// No discards the changes.
        /// </summary>
        private bool Confirm(string question)
        {
            if (!unsavedSettings.IsDirty) return true;

            var result = dialogService.AskYesNoCancel(question, Strings.UnsavedChanges_Caption);

            if (result == MessageBoxResult.Cancel) return false;

            if (result == MessageBoxResult.Yes) return unsavedSettings.TrySaveChanges();

            unsavedSettings.DiscardChanges();
            return true;
        }
    }
}
