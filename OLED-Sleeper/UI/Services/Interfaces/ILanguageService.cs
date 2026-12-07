using System.Globalization;

namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// Loads, saves and applies the language the application is shown in.
    /// </summary>
    public interface ILanguageService
    {
        /// <summary>
        /// Gets the languages the user can choose from.
        /// </summary>
        IReadOnlyList<CultureInfo> SupportedLanguages { get; }

        /// <summary>
        /// Gets the chosen language, or null when the application follows Windows.
        /// </summary>
        CultureInfo? SelectedLanguage { get; }

        /// <summary>
        /// Loads the saved language and applies it. Follows Windows when none is saved or the saved one is not supported.
        /// </summary>
        void LoadLanguage();

        /// <summary>
        /// Saves a language and applies it. It is applied even when it could not be saved.
        /// </summary>
        /// <param name="language">One of <see cref="SupportedLanguages"/>, or null to follow Windows.</param>
        void SelectLanguage(CultureInfo? language);
    }
}
