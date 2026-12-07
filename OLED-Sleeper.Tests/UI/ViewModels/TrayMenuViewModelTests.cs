using Moq;
using OLED_Sleeper.Infrastructure.Hosting.Interfaces;
using OLED_Sleeper.Infrastructure.Runtime.Interfaces;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;
using System.Globalization;

namespace OLED_Sleeper.Tests.UI.ViewModels
{
    public class TrayMenuViewModelTests
    {
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en");
        private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-Hans");

        private readonly Mock<ILanguageService> _languageServiceMock;
        private readonly Mock<IStartupRegistration> _startupRegistrationMock;
        private readonly Mock<IMainWindowService> _mainWindowServiceMock;
        private readonly Mock<IApplicationExit> _applicationExitMock;
        private readonly TrayMenuViewModel _viewModel;

        private CultureInfo? _selectedLanguage;
        private bool _runsAtStartup;

        public TrayMenuViewModelTests()
        {
            _languageServiceMock = new Mock<ILanguageService>();
            _startupRegistrationMock = new Mock<IStartupRegistration>();
            _mainWindowServiceMock = new Mock<IMainWindowService>();
            _applicationExitMock = new Mock<IApplicationExit>();

            _languageServiceMock.Setup(x => x.SupportedLanguages).Returns([English, Chinese]);
            _languageServiceMock.Setup(x => x.SelectedLanguage).Returns(() => _selectedLanguage);
            _languageServiceMock
                .Setup(x => x.SelectLanguage(It.IsAny<CultureInfo?>()))
                .Callback<CultureInfo?>(language => _selectedLanguage = language);

            _startupRegistrationMock.Setup(x => x.IsEnabled).Returns(() => _runsAtStartup);
            _startupRegistrationMock
                .Setup(x => x.TrySetEnabled(It.IsAny<bool>()))
                .Callback<bool>(enable => _runsAtStartup = enable)
                .Returns(true);

            _viewModel = CreateViewModel();
        }

        [Fact]
        public void OpenCommand_WhenExecuted_ShowsMainWindow()
        {
            // Act
            _viewModel.OpenCommand.Execute(null);

            // Assert
            _mainWindowServiceMock.Verify(x => x.ShowMainWindow(), Times.Once);
            _applicationExitMock.VerifyNoOtherCalls();
        }

        [Fact]
        public void ExitCommand_WhenExecuted_RequestsExit()
        {
            // Act
            _viewModel.ExitCommand.Execute(null);

            // Assert
            _applicationExitMock.Verify(x => x.RequestExit(), Times.Once);
            _mainWindowServiceMock.VerifyNoOtherCalls();
        }

        [Fact]
        public void LanguageItems_ListsWindowsDefaultThenSeparatorThenLanguages()
        {
            // Assert
            Assert.Collection(
                _viewModel.LanguageItems,
                item => Assert.Null(Assert.IsType<LanguageOptionViewModel>(item).Language),
                item => Assert.IsType<MenuSeparatorViewModel>(item),
                item => Assert.Equal(English, Assert.IsType<LanguageOptionViewModel>(item).Language),
                item => Assert.Equal(Chinese, Assert.IsType<LanguageOptionViewModel>(item).Language));
        }

        [Fact]
        public void Constructor_WhenNoLanguageIsChosen_SelectsOnlyWindowsDefault()
        {
            // Assert
            AssertOnlySelected(_viewModel, null);
        }

        [Fact]
        public void Constructor_WhenLanguageIsChosen_SelectsOnlyThatLanguage()
        {
            // Arrange
            _selectedLanguage = Chinese;

            // Act
            var viewModel = CreateViewModel();

            // Assert
            AssertOnlySelected(viewModel, Chinese);
        }

        [Fact]
        public void SelectCommand_WhenExecuted_SwitchesToThatLanguage()
        {
            // Act
            SelectLanguage(English);

            // Assert
            _languageServiceMock.Verify(x => x.SelectLanguage(English), Times.Once);
            AssertOnlySelected(_viewModel, English);
        }

        [Fact]
        public void SelectCommand_WhenWindowsDefaultIsPicked_FollowsWindowsAgain()
        {
            // Arrange
            SelectLanguage(English);

            // Act
            SelectLanguage(null);

            // Assert
            _languageServiceMock.Verify(x => x.SelectLanguage(null), Times.Once);
            AssertOnlySelected(_viewModel, null);
        }

        [Fact]
        public void SelectCommand_WhenLanguageIsAlreadySelected_KeepsItAndNotifiesEveryOption()
        {
            // Arrange
            SelectLanguage(English);
            var notified = new List<CultureInfo?>();
            foreach (var option in GetOptions(_viewModel))
            {
                option.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(LanguageOptionViewModel.IsSelected)) { notified.Add(option.Language); }
                };
            }

            // Act
            SelectLanguage(English);

            // Assert
            Assert.Equal([null, English, Chinese], notified);
            AssertOnlySelected(_viewModel, English);
        }

        [Fact]
        public void IsRunAtStartupEnabled_WhenChangedElsewhere_IsReadAgain()
        {
            // Arrange
            Assert.False(_viewModel.IsRunAtStartupEnabled);

            // Act
            _runsAtStartup = true;

            // Assert
            Assert.True(_viewModel.IsRunAtStartupEnabled);
        }

        [Fact]
        public void RefreshRunAtStartup_NotifiesTheView()
        {
            // Act & Assert
            Assert.PropertyChanged(
                _viewModel, nameof(TrayMenuViewModel.IsRunAtStartupEnabled), _viewModel.RefreshRunAtStartup);
        }

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        public void ToggleRunAtStartupCommand_WhenExecuted_ChangesTheSettingThenNotifies(bool before, bool after)
        {
            // Arrange
            _runsAtStartup = before;
            var seenByTheView = RecordRunAtStartupNotifications();

            // Act
            _viewModel.ToggleRunAtStartupCommand.Execute(null);

            // Assert
            _startupRegistrationMock.Verify(x => x.TrySetEnabled(after), Times.Once);
            Assert.Equal([after], seenByTheView);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ToggleRunAtStartupCommand_WhenTheChangeFails_StillNotifies(bool current)
        {
            // Arrange
            _runsAtStartup = current;
            _startupRegistrationMock.Setup(x => x.TrySetEnabled(It.IsAny<bool>())).Returns(false);
            var seenByTheView = RecordRunAtStartupNotifications();

            // Act
            _viewModel.ToggleRunAtStartupCommand.Execute(null);

            // Assert
            Assert.Equal([current], seenByTheView);
        }

        private TrayMenuViewModel CreateViewModel() => new(
            _languageServiceMock.Object,
            _startupRegistrationMock.Object,
            _mainWindowServiceMock.Object,
            _applicationExitMock.Object);

        private static IEnumerable<LanguageOptionViewModel> GetOptions(TrayMenuViewModel viewModel) =>
            viewModel.LanguageItems.OfType<LanguageOptionViewModel>();

        private void SelectLanguage(CultureInfo? language) =>
            GetOptions(_viewModel).Single(option => Equals(option.Language, language)).SelectCommand.Execute(null);

        private static void AssertOnlySelected(TrayMenuViewModel viewModel, CultureInfo? language) =>
            Assert.Equal(language, Assert.Single(GetOptions(viewModel), option => option.IsSelected).Language);

        /// <summary>
        /// Records the value of <see cref="TrayMenuViewModel.IsRunAtStartupEnabled"/> at each of its notifications.
        /// </summary>
        private List<bool> RecordRunAtStartupNotifications()
        {
            var values = new List<bool>();
            _viewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(TrayMenuViewModel.IsRunAtStartupEnabled))
                {
                    values.Add(_viewModel.IsRunAtStartupEnabled);
                }
            };
            return values;
        }
    }
}
