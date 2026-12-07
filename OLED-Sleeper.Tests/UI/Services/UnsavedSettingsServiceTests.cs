using Moq;
using OLED_Sleeper.UI.Services;
using OLED_Sleeper.UI.Services.Interfaces;
using System.Windows;

namespace OLED_Sleeper.Tests.UI.Services
{
    public class UnsavedSettingsServiceTests
    {
        private readonly Mock<IUnsavedSettings> _unsavedSettingsMock;
        private readonly Mock<IDialogService> _dialogServiceMock;
        private readonly UnsavedSettingsService _service;

        public UnsavedSettingsServiceTests()
        {
            _unsavedSettingsMock = new Mock<IUnsavedSettings>();
            _dialogServiceMock = new Mock<IDialogService>();

            _unsavedSettingsMock.Setup(x => x.IsDirty).Returns(true);
            _unsavedSettingsMock.Setup(x => x.TrySaveChanges()).Returns(true);

            _service = new UnsavedSettingsService(_unsavedSettingsMock.Object, _dialogServiceMock.Object);
        }

        [Fact]
        public void ConfirmExit_WhenNothingIsDirty_GoesAheadWithoutAsking()
        {
            // Arrange
            _unsavedSettingsMock.Setup(x => x.IsDirty).Returns(false);

            // Act
            var proceed = _service.ConfirmExit();

            // Assert
            Assert.True(proceed);
            _dialogServiceMock.Verify(x => x.AskYesNoCancel(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            _unsavedSettingsMock.Verify(x => x.TrySaveChanges(), Times.Never);
            _unsavedSettingsMock.Verify(x => x.DiscardChanges(), Times.Never);
        }

        [Fact]
        public void ConfirmExit_WhenUserCancels_StopsWithoutSavingOrDiscarding()
        {
            // Arrange
            SetupAnswer(MessageBoxResult.Cancel);

            // Act
            var proceed = _service.ConfirmExit();

            // Assert
            Assert.False(proceed);
            _unsavedSettingsMock.Verify(x => x.TrySaveChanges(), Times.Never);
            _unsavedSettingsMock.Verify(x => x.DiscardChanges(), Times.Never);
        }

        [Fact]
        public void ConfirmExit_WhenUserSaves_GoesAheadAndKeepsTheChanges()
        {
            // Arrange
            SetupAnswer(MessageBoxResult.Yes);

            // Act
            var proceed = _service.ConfirmExit();

            // Assert
            Assert.True(proceed);
            _unsavedSettingsMock.Verify(x => x.TrySaveChanges(), Times.Once);
            _unsavedSettingsMock.Verify(x => x.DiscardChanges(), Times.Never);
        }

        [Fact]
        public void ConfirmExit_WhenTheSaveIsRejected_Stops()
        {
            // Arrange
            SetupAnswer(MessageBoxResult.Yes);
            _unsavedSettingsMock.Setup(x => x.TrySaveChanges()).Returns(false);

            // Act
            var proceed = _service.ConfirmExit();

            // Assert
            Assert.False(proceed);
            _unsavedSettingsMock.Verify(x => x.DiscardChanges(), Times.Never);
        }

        [Fact]
        public void ConfirmExit_WhenUserDeclinesToSave_DiscardsAndGoesAhead()
        {
            // Arrange
            SetupAnswer(MessageBoxResult.No);

            // Act
            var proceed = _service.ConfirmExit();

            // Assert
            Assert.True(proceed);
            _unsavedSettingsMock.Verify(x => x.DiscardChanges(), Times.Once);
            _unsavedSettingsMock.Verify(x => x.TrySaveChanges(), Times.Never);
        }

        [Fact]
        public void ConfirmHide_WhenUserDeclinesToSave_DiscardsAndGoesAhead()
        {
            // Arrange
            SetupAnswer(MessageBoxResult.No);

            // Act
            var proceed = _service.ConfirmHide();

            // Assert
            Assert.True(proceed);
            _unsavedSettingsMock.Verify(x => x.DiscardChanges(), Times.Once);
        }

        [Fact]
        public void ConfirmHide_WhenUserCancels_Stops()
        {
            // Arrange
            SetupAnswer(MessageBoxResult.Cancel);

            // Act
            var proceed = _service.ConfirmHide();

            // Assert
            Assert.False(proceed);
            _unsavedSettingsMock.Verify(x => x.DiscardChanges(), Times.Never);
        }

        [Fact]
        public void EachCaller_AsksAboutItsOwnAction()
        {
            // Arrange
            SetupAnswer(MessageBoxResult.No);

            // Act
            _service.ConfirmHide();
            _service.ConfirmExit();

            // Assert
            _dialogServiceMock.Verify(x => x.AskYesNoCancel(It.Is<string>(m => m.Contains("hiding the window")), "Unsaved Changes"), Times.Once);
            _dialogServiceMock.Verify(x => x.AskYesNoCancel(It.Is<string>(m => m.Contains("exiting")), "Unsaved Changes"), Times.Once);
        }

        [Theory]
        [InlineData(MessageBoxResult.Cancel, false)]
        [InlineData(MessageBoxResult.Yes, true)]
        [InlineData(MessageBoxResult.No, true)]
        public void ConfirmExit_WhenRequestedAgainDuringThePrompt_FocusesItInsteadOfAskingAgain(MessageBoxResult answer, bool expected)
        {
            // Arrange
            var nested = new List<bool>();
            SetupAnswer(answer, RequestExitOnce(nested));

            // Act
            var proceed = _service.ConfirmExit();

            // Assert
            Assert.Equal(expected, proceed);
            Assert.Equal([false], nested);
            VerifyAsked(Times.Once());
            _dialogServiceMock.Verify(x => x.FocusOpenDialog(), Times.Once);
        }

        [Fact]
        public void ConfirmExit_WhenAlreadyAskingAboutHiding_FocusesThatPrompt()
        {
            // Arrange
            var nested = new List<bool>();
            SetupAnswer(MessageBoxResult.Cancel, RequestExitOnce(nested));

            // Act
            _service.ConfirmHide();

            // Assert
            Assert.Equal([false], nested);
            VerifyAsked(Times.Once());
            _dialogServiceMock.Verify(x => x.FocusOpenDialog(), Times.Once);
        }

        [Fact]
        public void ConfirmExit_WhenRequestedWhileTheSaveIsBeingRejected_FocusesTheOpenDialog()
        {
            // Arrange
            var nested = new List<bool>();
            SetupAnswer(MessageBoxResult.Yes);
            _unsavedSettingsMock
                .Setup(x => x.TrySaveChanges())
                .Callback(RequestExitOnce(nested))
                .Returns(false);

            // Act
            _service.ConfirmExit();

            // Assert
            Assert.Equal([false], nested);
            VerifyAsked(Times.Once());
            _dialogServiceMock.Verify(x => x.FocusOpenDialog(), Times.Once);
        }

        [Fact]
        public void ConfirmExit_WhenRequestedAfterThePromptWasCancelled_AsksAgain()
        {
            // Arrange
            SetupAnswer(MessageBoxResult.Cancel);
            _service.ConfirmExit();

            // Act
            _service.ConfirmExit();

            // Assert
            VerifyAsked(Times.Exactly(2));
            _dialogServiceMock.Verify(x => x.FocusOpenDialog(), Times.Never);
        }

        [Fact]
        public void ConfirmExit_WhenThePromptFailed_AsksAgain()
        {
            // Arrange
            _dialogServiceMock
                .Setup(x => x.AskYesNoCancel(It.IsAny<string>(), It.IsAny<string>()))
                .Throws<InvalidOperationException>();
            Assert.Throws<InvalidOperationException>(() => _service.ConfirmExit());
            SetupAnswer(MessageBoxResult.No);

            // Act
            var proceed = _service.ConfirmExit();

            // Assert
            Assert.True(proceed);
        }

        /// <summary>
        /// Makes the unsaved-changes prompt do something while it is open, then return the supplied answer.
        /// </summary>
        /// <param name="answer">The answer the prompt should return.</param>
        /// <param name="whileOpen">What happens while the prompt is open.</param>
        private void SetupAnswer(MessageBoxResult answer, Action whileOpen)
        {
            _dialogServiceMock
                .Setup(x => x.AskYesNoCancel(It.IsAny<string>(), "Unsaved Changes"))
                .Callback(whileOpen)
                .Returns(answer);
        }

        /// <summary>
        /// Creates an action that requests an exit the first time it runs, so that a lost guard cannot recurse forever.
        /// </summary>
        /// <param name="answers">Receives the answer to the request.</param>
        /// <returns>The action.</returns>
        private Action RequestExitOnce(List<bool> answers)
        {
            var requested = false;

            return () =>
            {
                if (requested) return;
                requested = true;
                answers.Add(_service.ConfirmExit());
            };
        }

        /// <summary>
        /// Verifies how many times the user was asked.
        /// </summary>
        /// <param name="times">The expected number of prompts.</param>
        private void VerifyAsked(Times times) =>
            _dialogServiceMock.Verify(x => x.AskYesNoCancel(It.IsAny<string>(), It.IsAny<string>()), times);

        /// <summary>
        /// Makes the unsaved-changes prompt return the supplied answer.
        /// </summary>
        /// <param name="answer">The answer the prompt should return.</param>
        private void SetupAnswer(MessageBoxResult answer)
        {
            _dialogServiceMock
                .Setup(x => x.AskYesNoCancel(It.IsAny<string>(), "Unsaved Changes"))
                .Returns(answer);
        }
    }
}
