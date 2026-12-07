using Moq;
using OLED_Sleeper.Storage.Interfaces;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Resources;
using OLED_Sleeper.UI.Services;
using System.Globalization;

namespace OLED_Sleeper.Tests.UI.Services
{
    [Collection(TestLanguage.Collection)]
    public class LanguageServiceTests : IDisposable
    {
        private const string LanguageFileName = "language.json";

        private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-Hans");

        private readonly Mock<IAppDataFileStore> _fileStore;
        private readonly LanguageService _service;

        public LanguageServiceTests()
        {
            _fileStore = new Mock<IAppDataFileStore>();
            _service = new LanguageService(_fileStore.Object);

            SetupWrite(true);
        }

        public void Dispose() => TestLanguage.Reset();

        [Fact]
        public void LoadLanguage_WhenALanguageIsSaved_AppliesIt()
        {
            // Arrange
            SetupSavedLanguage("zh-Hans");

            // Act
            _service.LoadLanguage();

            // Assert
            AssertLanguage(Chinese);
        }

        [Fact]
        public void LoadLanguage_WhenTheFileIsMissing_FollowsWindows()
        {
            // Arrange
            _fileStore.Setup(s => s.Read<LanguagePreference>(LanguageFileName)).Returns((LanguagePreference?)null);

            // Act
            _service.LoadLanguage();

            // Assert
            AssertLanguage(null);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("fr")]
        [InlineData("not a language")]
        public void LoadLanguage_WhenTheSavedLanguageIsNullOrUnsupported_FollowsWindows(string? saved)
        {
            // Arrange
            SetupSavedLanguage(saved);

            // Act
            _service.LoadLanguage();

            // Assert
            AssertLanguage(null);
        }

        [Fact]
        public void SelectLanguage_WhenGivenALanguage_SavesAndAppliesIt()
        {
            // Act
            _service.SelectLanguage(Chinese);

            // Assert
            VerifySaved("zh-Hans");
            AssertLanguage(Chinese);
        }

        [Fact]
        public void SelectLanguage_WhenGivenNull_FollowsWindowsAgain()
        {
            // Arrange
            _service.SelectLanguage(Chinese);

            // Act
            _service.SelectLanguage(null);

            // Assert
            VerifySaved(null);
            AssertLanguage(null);
        }

        [Fact]
        public void SelectLanguage_WhenItCannotBeSaved_StillAppliesIt()
        {
            // Arrange
            SetupWrite(false);

            // Act
            _service.SelectLanguage(Chinese);

            // Assert
            AssertLanguage(Chinese);
        }

        private void SetupSavedLanguage(string? language)
        {
            _fileStore.Setup(s => s.Read<LanguagePreference>(LanguageFileName))
                .Returns(new LanguagePreference { Language = language });
        }

        private void SetupWrite(bool succeeds)
        {
            _fileStore.Setup(s => s.TryWrite(LanguageFileName, It.IsAny<LanguagePreference>())).Returns(succeeds);
        }

        private void VerifySaved(string? language)
        {
            _fileStore.Verify(
                s => s.TryWrite(LanguageFileName, It.Is<LanguagePreference>(preference => preference.Language == language)),
                Times.Once);
        }

        /// <summary>
        /// Asserts which language is selected and shown. Null is the language of Windows.
        /// </summary>
        private void AssertLanguage(CultureInfo? expected)
        {
            Assert.Equal(expected, _service.SelectedLanguage);
            Assert.Equal(expected, Strings.Culture);
        }
    }
}
