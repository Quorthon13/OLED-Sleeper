using Hardcodet.Wpf.TaskbarNotification;
using OLED_Sleeper.Infrastructure.Helpers;
using OLED_Sleeper.UI.Localization;
using OLED_Sleeper.UI.Resources;
using OLED_Sleeper.UI.Services.Interfaces;
using Serilog;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace OLED_Sleeper.UI.Services
{
    /// <summary>
    /// Manages the tray icon, its context menu, and related events for the application.
    /// </summary>
    public class TrayIconService(ILanguageService languageService) : ITrayIconService
    {
        /// <summary>
        /// The language menu items and the language each one selects. A null language follows Windows.
        /// </summary>
        private readonly List<(MenuItem Item, CultureInfo? Language)> _languageItems = [];

        private TaskbarIcon? _notifyIcon;
        private Action? _showMainWindowAction;
        private Action? _exitApplicationAction;

        /// <summary>
        /// Initializes and displays the tray icon and its context menu.
        /// Also wires up left-click and double-click to show the main window.
        /// </summary>
        /// <param name="showMainWindowAction">Action to show the main window.</param>
        /// <param name="exitApplicationAction">Action to exit the application.</param>
        public void Initialize(Action showMainWindowAction, Action exitApplicationAction)
        {
            _showMainWindowAction = showMainWindowAction ?? throw new ArgumentNullException(nameof(showMainWindowAction));
            _exitApplicationAction = exitApplicationAction ?? throw new ArgumentNullException(nameof(exitApplicationAction));

            _notifyIcon = new TaskbarIcon { ToolTipText = "OLED Sleeper" };

            WireTrayIconEvents();
            SetupContextMenu();
            SetTrayIcon();
        }

        /// <summary>
        /// Wires up tray icon mouse events for left-click and double-click actions.
        /// </summary>
        private void WireTrayIconEvents()
        {
            if (_notifyIcon == null) return;

            _notifyIcon.TrayMouseDoubleClick += (_, _) => _showMainWindowAction?.Invoke();
            _notifyIcon.TrayLeftMouseUp += (_, _) => _showMainWindowAction?.Invoke();
        }

        /// <summary>
        /// Sets up the tray icon's context menu.
        /// </summary>
        private void SetupContextMenu()
        {
            if (_notifyIcon == null) return;

            var contextMenu = new ContextMenu();
            contextMenu.SetBinding(
                FrameworkElement.LanguageProperty,
                new Binding(nameof(LocalizedText.Language)) { Source = LocalizedText.Instance });

            contextMenu.Items.Add(CreateOpenMenuItem());
            contextMenu.Items.Add(CreateSettingsMenuItem());
            contextMenu.Items.Add(new Separator());
            contextMenu.Items.Add(CreateExitMenuItem());

            _notifyIcon.ContextMenu = contextMenu;
        }

        /// <summary>
        /// Creates the menu item used to show the main application window.
        /// </summary>
        /// <returns>A configured MenuItem for showing the main window.</returns>
        private MenuItem CreateOpenMenuItem()
        {
            var item = new MenuItem();
            item.SetBinding(MenuItem.HeaderProperty, new TextExtension(nameof(Strings.Tray_Open)));
            item.Click += (_, _) => _showMainWindowAction?.Invoke();
            return item;
        }

        /// <summary>
        /// Creates the submenu that holds the application's preferences.
        /// </summary>
        /// <returns>A configured MenuItem for the settings submenu.</returns>
        private MenuItem CreateSettingsMenuItem()
        {
            var item = new MenuItem();
            item.SetBinding(MenuItem.HeaderProperty, new TextExtension(nameof(Strings.Tray_Settings)));
            item.Items.Add(CreateLanguageMenuItem());
            item.Items.Add(CreateStartupMenuItem());
            return item;
        }

        /// <summary>
        /// Creates the submenu that lists the languages.
        /// </summary>
        /// <returns>A configured MenuItem for the language submenu.</returns>
        private MenuItem CreateLanguageMenuItem()
        {
            var item = new MenuItem();
            item.SetBinding(MenuItem.HeaderProperty, new TextExtension(nameof(Strings.Tray_Language)));

            var windowsDefaultItem = new MenuItem();
            windowsDefaultItem.SetBinding(MenuItem.HeaderProperty, new TextExtension(nameof(Strings.Tray_WindowsDefault)));
            AddLanguageChoice(item, windowsDefaultItem, null);

            foreach (var language in languageService.SupportedLanguages)
            {
                AddLanguageChoice(item, new MenuItem { Header = language.NativeName }, language);
            }

            UpdateLanguageCheckMarks();
            return item;
        }

        /// <summary>
        /// Adds a choice to the language submenu.
        /// </summary>
        /// <param name="languageMenu">The language submenu.</param>
        /// <param name="item">The menu item for the choice.</param>
        /// <param name="language">The language the item selects, or null to follow Windows.</param>
        private void AddLanguageChoice(MenuItem languageMenu, MenuItem item, CultureInfo? language)
        {
            item.IsCheckable = true;
            item.Click += (_, _) =>
            {
                languageService.SelectLanguage(language);
                UpdateLanguageCheckMarks();
            };

            _languageItems.Add((item, language));
            languageMenu.Items.Add(item);
        }

        /// <summary>
        /// Checks the selected language and unchecks the others.
        /// </summary>
        private void UpdateLanguageCheckMarks()
        {
            foreach (var (item, language) in _languageItems)
            {
                item.IsChecked = Equals(language, languageService.SelectedLanguage);
            }
        }

        /// <summary>
        /// Creates the menu item used to toggle the run-at-startup registry setting.
        /// </summary>
        /// <returns>A configured MenuItem for the startup toggle.</returns>
        private MenuItem CreateStartupMenuItem()
        {
            var item = new MenuItem
            {
                IsCheckable = true,
                IsChecked = StartupHelper.IsRunAtStartupEnabled()
            };

            item.SetBinding(MenuItem.HeaderProperty, new TextExtension(nameof(Strings.Tray_RunAtStartup)));
            item.Click += HandleStartupMenuItemClick;
            return item;
        }

        /// <summary>
        /// Handles the click event for the startup menu item, updating the registry and reverting UI state on failure.
        /// </summary>
        private void HandleStartupMenuItemClick(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuItem item) return;

            try
            {
                StartupHelper.SetRunAtStartup(item.IsChecked);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to toggle startup registry key.");
                item.IsChecked = !item.IsChecked; // Revert UI state on failure
            }
        }

        /// <summary>
        /// Creates the menu item used to exit the application.
        /// </summary>
        /// <returns>A configured MenuItem for exiting.</returns>
        private MenuItem CreateExitMenuItem()
        {
            var item = new MenuItem();
            item.SetBinding(MenuItem.HeaderProperty, new TextExtension(nameof(Strings.Tray_Exit)));
            item.Click += (_, _) => _exitApplicationAction?.Invoke();
            return item;
        }

        /// <summary>
        /// Loads and sets the tray icon from resources.
        /// </summary>
        private void SetTrayIcon()
        {
            if (_notifyIcon == null) return;

            try
            {
                var iconUri = new Uri("pack://application:,,,/Assets/icon.ico", UriKind.RelativeOrAbsolute);
                _notifyIcon.Icon = new System.Drawing.Icon(Application.GetResourceStream(iconUri)!.Stream);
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