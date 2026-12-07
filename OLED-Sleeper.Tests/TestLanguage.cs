using OLED_Sleeper.UI.Resources;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace OLED_Sleeper.Tests
{
    /// <summary>
    /// Keeps the application's text in English while the tests run, whatever the language of Windows.
    /// </summary>
    internal static class TestLanguage
    {
        /// <summary>
        /// The collection for test classes that change the language. It runs on its own, after every other test.
        /// </summary>
        public const string Collection = "Language";

        /// <summary>
        /// Puts the text in English. A class that changes the language calls this when it is disposed.
        /// </summary>
        [ModuleInitializer]
        internal static void Reset() => Strings.Culture = CultureInfo.InvariantCulture;
    }

    [CollectionDefinition(TestLanguage.Collection, DisableParallelization = true)]
    public class LanguageCollection;
}
