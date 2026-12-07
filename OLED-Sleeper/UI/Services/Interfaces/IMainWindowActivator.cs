namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// Defines the contract for bringing the main window to the user's attention.
    /// </summary>
    public interface IMainWindowActivator
    {
        /// <summary>
        /// Brings the main window to the front, restoring it if minimized, and gives it the focus. Does nothing
        /// while the window is hidden. Must be called on the UI thread.
        /// </summary>
        void BringToFront();
    }
}
