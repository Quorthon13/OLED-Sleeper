using OLED_Sleeper.UI.Resources;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace OLED_Sleeper.Tests.UI.Localization
{
    /// <summary>
    /// Checks the application's XAML files, which are embedded in this assembly under their project paths.
    /// </summary>
    public class XamlLocalizationTests
    {
        private static readonly Assembly TestAssembly = typeof(XamlLocalizationTests).Assembly;

        /// <summary>
        /// The path of every XAML file in the application.
        /// </summary>
        public static IEnumerable<object[]> XamlFiles =>
            TestAssembly.GetManifestResourceNames()
                .Where(path => path.EndsWith(".xaml"))
                .Select(path => new object[] { path });

        [Theory]
        [MemberData(nameof(XamlFiles))]
        public void Text_NamesKeysThatExist(string path)
        {
            // Arrange
            var keys = LoadXaml(path)
                .DescendantsAndSelf()
                .Attributes()
                .SelectMany(attribute => Regex.Matches(attribute.Value, @"\{loc:Text\s+([^\s},]+)"))
                .Select(match => match.Groups[1].Value);

            // Act
            var unknownKeys = keys.Where(key => Strings.ResourceManager.GetString(key, CultureInfo.InvariantCulture) == null);

            // Assert
            Assert.Empty(unknownKeys);
        }

        [Theory]
        [MemberData(nameof(XamlFiles))]
        public void TextBox_WhenTextIsBound_SetsConverterCulture(string path)
        {
            // Arrange
            var textBoxes = LoadXaml(path).DescendantsAndSelf().Where(element => element.Name.LocalName == "TextBox");

            // Act
            var bindings = textBoxes.Select(FindText).Where(text => text.Contains("Binding"));

            // Assert
            Assert.All(bindings, binding => Assert.Contains("ConverterCulture=", binding));
        }

        [Theory]
        [InlineData(@"MainWindow.xaml")]
        [InlineData(@"UI\Views\TrayMenu.xaml")]
        public void Root_BindsLanguage(string path)
        {
            // Act
            var language = LoadXaml(path).Attribute("Language")?.Value;

            // Assert
            Assert.Equal("{Binding Language, Source={x:Static loc:LocalizedText.Instance}}", language);
        }

        private static XElement LoadXaml(string path)
        {
            using var stream = TestAssembly.GetManifestResourceStream(path)!;
            return XDocument.Load(stream).Root!;
        }

        /// <summary>
        /// Gets the XAML a text box's text is set with, whether as an attribute or as a nested element.
        /// </summary>
        private static string FindText(XElement textBox) =>
            textBox.Attribute("Text")?.Value
            ?? textBox.Element(textBox.Name.Namespace + "TextBox.Text")?.ToString()
            ?? string.Empty;
    }
}
