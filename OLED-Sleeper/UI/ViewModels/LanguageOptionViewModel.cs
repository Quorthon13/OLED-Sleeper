using OLED_Sleeper.UI.Resources;
using System.Globalization;
using System.Windows.Input;

namespace OLED_Sleeper.UI.ViewModels
{
    /// <summary>
    /// A language the user can choose in the tray menu.
    /// </summary>
    public class LanguageOptionViewModel(CultureInfo? language, ICommand selectCommand) : ViewModelBase
    {
        private bool _isSelected;

        /// <summary>
        /// Gets the language this option selects, or null to follow Windows.
        /// </summary>
        public CultureInfo? Language { get; } = language;

        /// <summary>
        /// Gets the name shown for the language, capitalized.
        /// </summary>
        public string Name => Language?.TextInfo.ToTitleCase(Language.NativeName) ?? Strings.Tray_WindowsDefault;

        /// <summary>
        /// Gets or sets whether this is the chosen option. Setting it notifies the view even when the value is the same.
        /// </summary>
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Gets the command that switches to this language.
        /// </summary>
        public ICommand SelectCommand { get; } = selectCommand;
    }
}
