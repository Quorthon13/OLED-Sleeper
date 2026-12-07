using Moq;
using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Services;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.Tests.UI.Services
{
    public class UnsavedSettingsServiceTests
    {
        private readonly Mock<IUnsavedSettings> _unsavedSettingsMock;
        private readonly Mock<IMainWindowActivator> _mainWindowActivatorMock;
        private readonly DialogHostViewModel _dialogHost;
        private readonly UnsavedSettingsService _service;

        private readonly IReadOnlyList<MonitorLayoutViewModel> _changedMonitors =
            [new MonitorLayoutViewModel(new MonitorInfo { HardwareId = "MON-1" })];

        public UnsavedSettingsServiceTests()
        {
            _unsavedSettingsMock = new Mock<IUnsavedSettings>();
            _mainWindowActivatorMock = new Mock<IMainWindowActivator>();
            _dialogHost = new DialogHostViewModel(_mainWindowActivatorMock.Object);

            _unsavedSettingsMock.Setup(x => x.ChangedMonitors).Returns(_changedMonitors);
            _unsavedSettingsMock.Setup(x => x.TrySaveChangesAsync()).ReturnsAsync(true);

            _service = new UnsavedSettingsService(_unsavedSettingsMock.Object, _dialogHost);
        }

        [Theory]
        [InlineData(UnsavedChangesReason.Hide)]
        [InlineData(UnsavedChangesReason.Exit)]
        [InlineData(UnsavedChangesReason.Reload)]
        public async Task ConfirmAsync_WhenNothingHasChanged_GoesAheadWithoutAsking(UnsavedChangesReason reason)
        {
            // Arrange
            _unsavedSettingsMock.Setup(x => x.ChangedMonitors).Returns([]);

            // Act
            var proceed = await _service.ConfirmAsync(reason);

            // Assert
            Assert.True(proceed);
            Assert.Null(_dialogHost.Dialog);
            VerifyBroughtToFront(Times.Never());
            VerifySettings(saved: Times.Never(), discarded: Times.Never());
        }

        [Theory]
        [InlineData(UnsavedChangesAnswer.Save, true)]
        [InlineData(UnsavedChangesAnswer.Discard, true)]
        [InlineData(UnsavedChangesAnswer.Cancel, false)]
        public async Task ConfirmAsync_WhenUserAnswers_ClosesThePromptAndDoesAsAnswered(UnsavedChangesAnswer answer, bool expected)
        {
            // Arrange
            var confirmation = _service.ConfirmAsync(UnsavedChangesReason.Hide);

            // Act
            Answer(answer);
            var proceed = await confirmation;

            // Assert
            Assert.Equal(expected, proceed);
            Assert.Null(_dialogHost.Dialog);
            VerifySettings(
                saved: Times.Exactly(answer == UnsavedChangesAnswer.Save ? 1 : 0),
                discarded: Times.Exactly(answer == UnsavedChangesAnswer.Discard ? 1 : 0));
        }

        [Theory]
        [InlineData(UnsavedChangesReason.Hide, "The window is about to hide.")]
        [InlineData(UnsavedChangesReason.Exit, "OLED Sleeper is about to exit.")]
        [InlineData(UnsavedChangesReason.Reload, "The monitors are about to reload.")]
        public async Task ConfirmAsync_WhenAsking_WaitsWithThePromptInFront(UnsavedChangesReason reason, string expectedText)
        {
            // Act
            var confirmation = _service.ConfirmAsync(reason);

            // Assert
            Assert.False(confirmation.IsCompleted);
            Assert.Same(_changedMonitors, Prompt.Monitors);
            Assert.Equal(expectedText, Prompt.Message);
            VerifyBroughtToFront(Times.Once());

            Answer(UnsavedChangesAnswer.Cancel);
            await confirmation;
        }

        [Fact]
        public async Task ConfirmAsync_WhenTheSaveFails_Stops()
        {
            // Arrange
            _unsavedSettingsMock.Setup(x => x.TrySaveChangesAsync()).ReturnsAsync(false);
            var confirmation = _service.ConfirmAsync(UnsavedChangesReason.Exit);

            // Act
            Answer(UnsavedChangesAnswer.Save);
            var proceed = await confirmation;

            // Assert
            Assert.False(proceed);
            VerifySettings(saved: Times.Once(), discarded: Times.Never());
        }

        [Fact]
        public async Task ConfirmAsync_WhenSaving_HasClosedThePrompt()
        {
            // Arrange
            DialogViewModel? openWhileSaving = null;
            _unsavedSettingsMock
                .Setup(x => x.TrySaveChangesAsync())
                .Callback(() => openWhileSaving = _dialogHost.Dialog)
                .ReturnsAsync(true);
            var confirmation = _service.ConfirmAsync(UnsavedChangesReason.Exit);

            // Act
            Answer(UnsavedChangesAnswer.Save);
            await confirmation;

            // Assert
            Assert.Null(openWhileSaving);
        }

        [Fact]
        public async Task ConfirmAsync_WhenASaveErrorIsOpen_AsksInItsPlace()
        {
            // Arrange
            var error = _dialogHost.ShowAsync(new SaveErrorViewModel(_changedMonitors));

            // Act
            var confirmation = _service.ConfirmAsync(UnsavedChangesReason.Exit);

            // Assert
            Assert.Null(await error);
            Assert.IsType<UnsavedChangesPromptViewModel>(_dialogHost.Dialog);

            Answer(UnsavedChangesAnswer.Discard);
            Assert.True(await confirmation);
            Assert.Null(_dialogHost.Dialog);
        }

        [Fact]
        public async Task ConfirmAsync_WhenAnotherDialogTakesThePromptsPlace_Stops()
        {
            // Arrange
            var confirmation = _service.ConfirmAsync(UnsavedChangesReason.Exit);

            // Act
            _ = _dialogHost.ShowAsync(new SaveErrorViewModel(_changedMonitors));

            // Assert
            Assert.False(await confirmation);
            VerifySettings(saved: Times.Never(), discarded: Times.Never());
        }

        [Theory]
        [InlineData(UnsavedChangesReason.Hide, UnsavedChangesReason.Hide)]
        [InlineData(UnsavedChangesReason.Hide, UnsavedChangesReason.Exit)]
        [InlineData(UnsavedChangesReason.Exit, UnsavedChangesReason.Hide)]
        [InlineData(UnsavedChangesReason.Reload, UnsavedChangesReason.Exit)]
        public async Task ConfirmAsync_WhenAPromptIsOpen_FocusesItInsteadOfAskingAgain(UnsavedChangesReason open, UnsavedChangesReason requested)
        {
            // Arrange
            var first = _service.ConfirmAsync(open);
            var prompt = Prompt;

            // Act
            var second = _service.ConfirmAsync(requested);

            // Assert
            Assert.True(second.IsCompleted);
            Assert.False(await second);
            Assert.Same(prompt, _dialogHost.Dialog);
            VerifyBroughtToFront(Times.Exactly(2));

            Answer(UnsavedChangesAnswer.Save);
            Assert.True(await first);
        }

        [Fact]
        public async Task ConfirmAsync_WhenThePromptWasCancelledBefore_AsksAgain()
        {
            // Arrange
            var first = _service.ConfirmAsync(UnsavedChangesReason.Exit);
            Answer(UnsavedChangesAnswer.Cancel);
            await first;

            // Act
            var second = _service.ConfirmAsync(UnsavedChangesReason.Exit);

            // Assert
            Assert.False(second.IsCompleted);
            Answer(UnsavedChangesAnswer.Discard);
            Assert.True(await second);
        }

        [Fact]
        public async Task ConfirmAsync_WhenTheSaveThrows_ClosesThePrompt()
        {
            // Arrange
            _unsavedSettingsMock.Setup(x => x.TrySaveChangesAsync()).ThrowsAsync(new InvalidOperationException());
            var confirmation = _service.ConfirmAsync(UnsavedChangesReason.Exit);

            // Act
            Answer(UnsavedChangesAnswer.Save);

            // Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => confirmation);
            Assert.Null(_dialogHost.Dialog);
        }

        /// <summary>
        /// The prompt that is open.
        /// </summary>
        private UnsavedChangesPromptViewModel Prompt => Assert.IsType<UnsavedChangesPromptViewModel>(_dialogHost.Dialog);

        /// <summary>
        /// Answers the prompt that is open.
        /// </summary>
        /// <param name="answer">The answer to give.</param>
        private void Answer(UnsavedChangesAnswer answer)
        {
            var command = answer switch
            {
                UnsavedChangesAnswer.Save => Prompt.SaveCommand,
                UnsavedChangesAnswer.Discard => Prompt.DiscardCommand,
                _ => Prompt.CancelCommand
            };

            command.Execute(null);
        }

        /// <summary>
        /// Verifies how many times the main window was brought to the front.
        /// </summary>
        /// <param name="times">The expected number of times.</param>
        private void VerifyBroughtToFront(Times times) =>
            _mainWindowActivatorMock.Verify(x => x.BringToFront(), times);

        /// <summary>
        /// Verifies how many times the settings were saved and discarded.
        /// </summary>
        /// <param name="saved">The expected number of saves.</param>
        /// <param name="discarded">The expected number of discards.</param>
        private void VerifySettings(Times saved, Times discarded)
        {
            _unsavedSettingsMock.Verify(x => x.TrySaveChangesAsync(), saved);
            _unsavedSettingsMock.Verify(x => x.DiscardChanges(), discarded);
        }
    }
}
