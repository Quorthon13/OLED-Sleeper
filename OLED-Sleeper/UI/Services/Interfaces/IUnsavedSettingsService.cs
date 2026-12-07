using OLED_Sleeper.UI.Models;

namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// Asks the user what to do about unsaved monitor settings before an action that would lose them.
    /// </summary>
    public interface IUnsavedSettingsService
    {
        /// <summary>
        /// Asks before an action, then saves or discards the settings as answered. Does not ask when there is nothing
        /// to lose. Must be called on the UI thread and does not block it. Only one prompt is open at a time: a call
        /// made while the user is being asked brings that prompt to the front and returns false.
        /// </summary>
        /// <param name="reason">The action that would lose the settings.</param>
        /// <returns>True to go ahead with the action, false to abandon it.</returns>
        Task<bool> ConfirmAsync(UnsavedChangesReason reason);
    }
}
