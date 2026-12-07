using Hardcodet.Wpf.TaskbarNotification;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;
using OLED_Sleeper.UI.Views;
using Serilog;
using System.Windows;

namespace OLED_Sleeper.UI.Services
{
    /// <summary>
    /// Manages the tray icon, which opens the tray menu when right-clicked and the main window when left-clicked.
    /// </summary>
    public class TrayIconService(TrayMenuViewModel menuViewModel, IMainWindowService mainWindowService) : ITrayIconService
    {
        private TaskbarIcon? _notifyIcon;

        /// <inheritdoc />
        public void Initialize()
        {
            _notifyIcon = new TaskbarIcon
            {
                ToolTipText = "OLED Sleeper",
                ContextMenu = new TrayMenu { DataContext = menuViewModel }
            };

            _notifyIcon.TrayLeftMouseUp += (_, _) => mainWindowService.ShowMainWindow();
            SetImage(_notifyIcon);
        }

        /// <summary>
        /// Loads the tray icon's image from resources. Without it the icon is left blank.
        /// </summary>
        /// <param name="notifyIcon">The tray icon.</param>
        private static void SetImage(TaskbarIcon notifyIcon)
        {
            try
            {
                var iconUri = new Uri("pack://application:,,,/Assets/icon.ico", UriKind.RelativeOrAbsolute);
                notifyIcon.Icon = new System.Drawing.Icon(Application.GetResourceStream(iconUri)!.Stream);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to load tray icon from resources.");
            }
        }

        /// <summary>
        /// Disposes the tray icon and releases resources.
        /// </summary>
        public void Dispose()
        {
            _notifyIcon?.Dispose();
        }
    }
}
