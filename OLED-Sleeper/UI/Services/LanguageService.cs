using OLED_Sleeper.Storage.Interfaces;
using OLED_Sleeper.UI.Localization;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Services.Interfaces;
using Serilog;
using System.Globalization;

namespace OLED_Sleeper.UI.Services
{
    /// <summary>
    /// Keeps the chosen language in <c>language.json</c> and applies it to the application's text.
    /// </summary>
    public class LanguageService(IAppDataFileStore fileStore) : ILanguageService
    {
        /// <summary>The file the chosen language is kept in.</summary>
        private const string LanguageFileName = "language.json";

        /// <inheritdoc />
        public IReadOnlyList<CultureInfo> SupportedLanguages { get; } =
        [
            CultureInfo.GetCultureInfo("en"),
            CultureInfo.GetCultureInfo("es"),
            CultureInfo.GetCultureInfo("pt-BR"),
            CultureInfo.GetCultureInfo("zh-Hans"),
            CultureInfo.GetCultureInfo("zh-Hant")
        ];

        /// <inheritdoc />
        public CultureInfo? SelectedLanguage { get; private set; }

        /// <inheritdoc />
        public void LoadLanguage()
        {
            var name = fileStore.Read<LanguagePreference>(LanguageFileName)?.Language;
            var language = SupportedLanguages.FirstOrDefault(supported => supported.Name == name);

            if (name != null && language == null)
            {
                Log.Warning("The saved language {Language} is not supported. Following the Windows language.", name);
            }

            ApplyLanguage(language);
        }

        /// <inheritdoc />
        public void SelectLanguage(CultureInfo? language)
        {
            fileStore.TryWrite(LanguageFileName, new LanguagePreference { Language = language?.Name });
            ApplyLanguage(language);
        }

        /// <summary>
        /// Records a language as the selected one and shows the application in it.
        /// </summary>
        /// <param name="language">The language to apply, or null to follow Windows.</param>
        private void ApplyLanguage(CultureInfo? language)
        {
            SelectedLanguage = language;
            LocalizedText.Instance.SetLanguage(language);
        }
    }
}
