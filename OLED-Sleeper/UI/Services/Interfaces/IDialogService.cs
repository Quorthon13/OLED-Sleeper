using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// Shows dialogs over the settings window, one at a time. Every member must be called on the UI thread.
    /// </summary>
    public interface IDialogService
    {
        /// <summary>
        /// The dialog that is open. Null when none is.
        /// </summary>
        DialogViewModel? Dialog { get; }

        /// <summary>
        /// Opens a dialog and brings it to the front, without blocking the UI thread. A dialog that is already open
        /// is cancelled.
        /// </summary>
        /// <typeparam name="TResult">The type of the dialog's result.</typeparam>
        /// <param name="dialog">The dialog to open.</param>
        /// <returns>The dialog's result, once it has closed.</returns>
        Task<TResult> ShowAsync<TResult>(DialogViewModel<TResult> dialog);

        /// <summary>
        /// Brings the window that shows the dialogs to the front.
        /// </summary>
        void BringToFront();
    }
}
