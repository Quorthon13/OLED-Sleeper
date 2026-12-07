using Moq;
using OLED_Sleeper.UI.Resources;
using OLED_Sleeper.UI.ViewModels;
using System.Globalization;
using System.Windows.Input;

namespace OLED_Sleeper.Tests.UI.ViewModels
{
    public class LanguageOptionViewModelTests
    {
        [Fact]
        public void Name_WhenLanguageIsSet_IsTheLanguagesOwnName()
        {
            // Arrange
            var language = CultureInfo.GetCultureInfo("zh-Hans");
            var option = CreateOption(language);

            // Assert
            Assert.Equal(language.NativeName, option.Name);
        }

        [Fact]
        public void Name_WhenLanguageWritesItsNameInLowercase_IsCapitalized()
        {
            // Arrange
            var option = CreateOption(CultureInfo.GetCultureInfo("pt-BR"));

            // Assert
            Assert.Equal("Português (Brasil)", option.Name);
        }

        [Fact]
        public void Name_WhenLanguageIsNull_IsWindowsDefault()
        {
            // Arrange
            var option = CreateOption(null);

            // Assert
            Assert.Equal(Strings.Tray_WindowsDefault, option.Name);
        }

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(false, false)]
        [InlineData(true, true)]
        public void IsSelected_WhenSet_NotifiesEvenWhenUnchanged(bool before, bool after)
        {
            // Arrange
            var option = CreateOption(null);
            option.IsSelected = before;

            // Act & Assert
            Assert.PropertyChanged(option, nameof(LanguageOptionViewModel.IsSelected), () => option.IsSelected = after);
            Assert.Equal(after, option.IsSelected);
        }

        private static LanguageOptionViewModel CreateOption(CultureInfo? language) =>
            new(language, Mock.Of<ICommand>());
    }
}
