namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// Provides functionality for managing the tray icon and its context menu.
    /// </summary>
    public interface ITrayIconService : IDisposable
    {
        /// <summary>
        /// Initializes and displays the tray icon and its context menu.
        /// </summary>
        void Initialize();
    }
}
