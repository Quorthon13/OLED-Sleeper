using Moq;
using OLED_Sleeper.Storage.Interfaces;
using OLED_Sleeper.UI.Resources;
using OLED_Sleeper.UI.Services;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;

namespace OLED_Sleeper.Tests.UI.Resources
{
    public class StringsTests
    {
        /// <summary>
        /// The culture names of every supported language except English.
        /// </summary>
        public static IEnumerable<object[]> Translations =>
            new LanguageService(Mock.Of<IAppDataFileStore>()).SupportedLanguages
                .Where(language => language.Name != "en")
                .Select(language => new object[] { language.Name });

        [Fact]
        public void Properties_MatchTheKeysInTheResourceFile()
        {
            // Arrange
            var properties = typeof(Strings)
                .GetProperties(BindingFlags.Public | BindingFlags.Static)
                .Where(property => property.PropertyType == typeof(string))
                .Select(property => property.Name);

            // Act
            var keys = LoadEnglish().Keys;

            // Assert
            Assert.Equal(keys.Order(StringComparer.Ordinal), properties.Order(StringComparer.Ordinal));
        }

        [Theory]
        [MemberData(nameof(Translations))]
        public void Translation_HasNoKeyThatEnglishLacks(string language)
        {
            // Arrange
            var english = LoadEnglish();

            // Act
            var translation = LoadTranslation(language);

            // Assert
            Assert.Empty(translation.Keys.Except(english.Keys));
        }

        [Theory]
        [MemberData(nameof(Translations))]
        public void Translation_UsesTheSamePlaceholdersAsEnglish(string language)
        {
            // Arrange
            var english = LoadEnglish();

            // Act
            var translation = LoadTranslation(language);

            // Assert
            var mismatchedKeys = translation.Keys
                .Intersect(english.Keys)
                .Where(key => !FindPlaceholders(translation[key]).SetEquals(FindPlaceholders(english[key])));
            Assert.Empty(mismatchedKeys);
        }

        private static Dictionary<string, string> LoadEnglish() => Load(CultureInfo.InvariantCulture);

        private static Dictionary<string, string> LoadTranslation(string language) =>
            Load(CultureInfo.GetCultureInfo(language));

        /// <summary>
        /// Reads the text that belongs to one culture, without falling back to another.
        /// </summary>
        private static Dictionary<string, string> Load(CultureInfo culture)
        {
            var resources = Strings.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
            Assert.True(resources != null, $"There is no text for the culture '{culture.Name}'.");

            return resources
                .Cast<DictionaryEntry>()
                .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);
        }

        private static HashSet<string> FindPlaceholders(string text) =>
            Regex.Matches(text, @"\{\d+[^}]*\}").Select(match => match.Value).ToHashSet();
    }
}
