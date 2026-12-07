using OLED_Sleeper.UI.Resources;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace OLED_Sleeper.UI.Localization
{
    /// <summary>
    /// The binding source for the application's user-facing text and the language it is in.
    /// </summary>
    public class LocalizedText : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// The instance every binding uses.
        /// </summary>
        public static LocalizedText Instance { get; } = new();

        /// <summary>
        /// Gets the current language in the form WPF uses to choose fonts. When an element's language changes,
        /// WPF reads every binding beneath it again, which also updates text that comes from a view model.
        /// </summary>
        public XmlLanguage Language => XmlLanguage.GetLanguage((Strings.Culture ?? CultureInfo.CurrentUICulture).IetfLanguageTag);

        /// <summary>
        /// Gets the text for a key in the current language.
        /// </summary>
        /// <param name="key">The name of the string resource.</param>
        /// <returns>The text, or the key itself when there is no such resource.</returns>
        public string this[string key] => Strings.ResourceManager.GetString(key, Strings.Culture) ?? key;

        /// <summary>
        /// Switches the text to a language and updates everything bound to it.
        /// </summary>
        /// <param name="language">The language to switch to, or null to follow Windows.</param>
        public void SetLanguage(CultureInfo? language)
        {
            Strings.Culture = language;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(Binding.IndexerName));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        }
    }
}
