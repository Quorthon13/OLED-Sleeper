using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.UI.Services
{
    /// <summary>
    /// Asks with a dialog over the settings window.
    /// </summary>
    public class UnsavedSettingsService(
        IUnsavedSettings unsavedSettings,
        IDialogService dialogService) : IUnsavedSettingsService
    {
        /// <inheritdoc />
        public async Task<bool> ConfirmAsync(UnsavedChangesReason reason)
        {
            if (dialogService.Dialog is UnsavedChangesPromptViewModel)
            {
                dialogService.BringToFront();
                return false;
            }

            var changedMonitors = unsavedSettings.ChangedMonitors;
            if (changedMonitors.Count == 0) return true;

            switch (await dialogService.ShowAsync(new UnsavedChangesPromptViewModel(changedMonitors, reason)))
            {
                case UnsavedChangesAnswer.Save:
                    return await unsavedSettings.TrySaveChangesAsync();

                case UnsavedChangesAnswer.Discard:
                    unsavedSettings.DiscardChanges();
                    return true;

                default:
                    return false;
            }
        }
    }
}
