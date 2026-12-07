using OLED_Sleeper.Infrastructure.Hosting.Interfaces;
using OLED_Sleeper.Infrastructure.Runtime.Interfaces;
using OLED_Sleeper.UI.Commands;
using OLED_Sleeper.UI.Services.Interfaces;
using System.Globalization;
using System.Windows.Input;

namespace OLED_Sleeper.UI.ViewModels
{
    /// <summary>
    /// View model for the tray menu.
    /// </summary>
    public class TrayMenuViewModel : ViewModelBase
    {
        private readonly ILanguageService _languageService;
        private readonly IStartupRegistration _startupRegistration;

        public TrayMenuViewModel(
            ILanguageService languageService,
            IStartupRegistration startupRegistration,
            IMainWindowService mainWindowService,
            IApplicationExit applicationExit)
        {
            _languageService = languageService;
            _startupRegistration = startupRegistration;

            OpenCommand = new RelayCommand(mainWindowService.ShowMainWindow);
            ExitCommand = new RelayCommand(applicationExit.RequestExit);
            ToggleRunAtStartupCommand = new RelayCommand(ToggleRunAtStartup);

            LanguageItems =
            [
                CreateLanguageOption(null),
                new MenuSeparatorViewModel(),
                .. languageService.SupportedLanguages.Select(CreateLanguageOption)
            ];
            RefreshSelectedLanguage();
        }

        /// <summary>
        /// Gets the command that shows the main window.
        /// </summary>
        public ICommand OpenCommand { get; }

        /// <summary>
        /// Gets the command that exits the application.
        /// </summary>
        public ICommand ExitCommand { get; }

        /// <summary>
        /// Gets the command that turns running at startup on or off.
        /// </summary>
        public ICommand ToggleRunAtStartupCommand { get; }

        /// <summary>
        /// Gets the items of the language submenu: the option that follows Windows, a separator, then one option
        /// per supported language.
        /// </summary>
        public IReadOnlyList<ViewModelBase> LanguageItems { get; }

        /// <summary>
        /// Gets whether the application runs at startup.
        /// </summary>
        public bool IsRunAtStartupEnabled => _startupRegistration.IsEnabled;

        /// <summary>
        /// Tells the view to read <see cref="IsRunAtStartupEnabled"/> again.
        /// </summary>
        public void RefreshRunAtStartup() => OnPropertyChanged(nameof(IsRunAtStartupEnabled));

        /// <summary>
        /// Turns running at startup on or off. The view is refreshed even when that fails.
        /// </summary>
        private void ToggleRunAtStartup()
        {
            _startupRegistration.TrySetEnabled(!_startupRegistration.IsEnabled);
            RefreshRunAtStartup();
        }

        /// <summary>
        /// Creates the option for a language.
        /// </summary>
        /// <param name="language">The language, or null to follow Windows.</param>
        /// <returns>The option.</returns>
        private LanguageOptionViewModel CreateLanguageOption(CultureInfo? language) =>
            new(language, new RelayCommand(() => SelectLanguage(language)));

        /// <summary>
        /// Switches to a language.
        /// </summary>
        /// <param name="language">The language, or null to follow Windows.</param>
        private void SelectLanguage(CultureInfo? language)
        {
            _languageService.SelectLanguage(language);
            RefreshSelectedLanguage();
        }

        /// <summary>
        /// Marks the option for the chosen language as selected and the others as not.
        /// </summary>
        private void RefreshSelectedLanguage()
        {
            foreach (var option in LanguageItems.OfType<LanguageOptionViewModel>())
            {
                option.IsSelected = Equals(option.Language, _languageService.SelectedLanguage);
            }
        }
    }
}
