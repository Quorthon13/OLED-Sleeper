using OLED_Sleeper.UI.Resources;

namespace OLED_Sleeper.UI.Localization
{
    /// <summary>
    /// The binding source for the application's user-facing text.
    /// </summary>
    public class LocalizedText
    {
        /// <summary>
        /// The instance every binding uses.
        /// </summary>
        public static LocalizedText Instance { get; } = new();

        /// <summary>
        /// Gets the text for a key in the current language.
        /// </summary>
        /// <param name="key">The name of the string resource.</param>
        /// <returns>The text, or the key itself when there is no such resource.</returns>
        public string this[string key] => Strings.ResourceManager.GetString(key, Strings.Culture) ?? key;
    }
}
