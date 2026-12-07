using OLED_Sleeper.UI.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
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
        /// Repositions the open submenus when the language changes, once the menu has its new width.
        /// </summary>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            if (e.Property == LanguageProperty && IsOpen)
            {
                Dispatcher.BeginInvoke(RepositionSubmenus, DispatcherPriority.Loaded);
            }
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

        /// <summary>
        /// Places each open submenu beside its item again, starting with the outermost.
        /// </summary>
        private void RepositionSubmenus()
        {
            for (var item = FindOpenItem(this); item != null; item = FindOpenItem(item))
            {
                if (item.Template.FindName("PART_Popup", item) is Popup popup)
                {
                    // An open popup only updates its position when one of its placement properties changes.
                    popup.HorizontalOffset += 1;
                    popup.HorizontalOffset -= 1;
                }
            }
        }

        /// <summary>
        /// Finds the item whose submenu is open.
        /// </summary>
        /// <param name="menu">The menu or submenu to look in.</param>
        /// <returns>The item, or null when no submenu is open.</returns>
        private static MenuItem? FindOpenItem(ItemsControl menu) =>
            menu.Items.OfType<MenuItem>().FirstOrDefault(item => item.IsSubmenuOpen);
    }
}
