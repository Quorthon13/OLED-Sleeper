using OLED_Sleeper.UI.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace OLED_Sleeper.UI.Views
{
    /// <summary>
    /// The menu shown when the tray icon is right-clicked.
    /// </summary>
    public partial class TrayMenu : ContextMenu
    {
        public TrayMenu()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Updates the startup item, since the installer changes the same setting, and gives the menu the keyboard.
        /// The menu's window becomes active after this event, so the focus is set once that has happened.
        /// </summary>
        private void TrayMenu_Opened(object sender, RoutedEventArgs e)
        {
            if (DataContext is TrayMenuViewModel viewModel)
            {
                viewModel.RefreshRunAtStartup();
            }

            Dispatcher.BeginInvoke(Focus, DispatcherPriority.Input);
        }
    }
}
