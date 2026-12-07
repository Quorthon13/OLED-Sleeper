using Moq;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.Tests.UI.ViewModels
{
    public class DialogHostViewModelTests
    {
        private readonly Mock<IMainWindowActivator> _mainWindowActivatorMock;
        private readonly DialogHostViewModel _viewModel;
        private readonly List<string?> _notifications = [];

        public DialogHostViewModelTests()
        {
            _mainWindowActivatorMock = new Mock<IMainWindowActivator>();
            _viewModel = new DialogHostViewModel(_mainWindowActivatorMock.Object);
            _viewModel.PropertyChanged += (_, e) => _notifications.Add(e.PropertyName);
        }

        [Fact]
        public void Dialog_BeforeAnythingIsShown_IsNull()
        {
            // Assert
            Assert.Null(_viewModel.Dialog);
        }

        [Fact]
        public void ShowAsync_OpensTheDialogInFrontAndWaits()
        {
            // Arrange
            var dialog = new DialogStub();

            // Act
            var result = _viewModel.ShowAsync(dialog);

            // Assert
            Assert.Same(dialog, _viewModel.Dialog);
            Assert.Equal(nameof(DialogHostViewModel.Dialog), Assert.Single(_notifications));
            Assert.False(result.IsCompleted);
            _mainWindowActivatorMock.Verify(x => x.BringToFront(), Times.Once);
        }

        [Fact]
        public async Task ShowAsync_WhenTheDialogGivesAResult_ClosesItAndReturnsTheResult()
        {
            // Arrange
            var dialog = new DialogStub();
            var result = _viewModel.ShowAsync(dialog);
            _notifications.Clear();

            // Act
            dialog.Choose("chosen");

            // Assert
            Assert.Equal("chosen", await result);
            Assert.Null(_viewModel.Dialog);
            Assert.Equal(nameof(DialogHostViewModel.Dialog), Assert.Single(_notifications));
        }

        [Fact]
        public async Task ShowAsync_WhenADialogIsOpen_CancelsItAndTakesItsPlace()
        {
            // Arrange
            var second = new DialogStub();
            var firstResult = _viewModel.ShowAsync(new DialogStub());

            // Act
            var secondResult = _viewModel.ShowAsync(second);

            // Assert
            Assert.Equal(DialogStub.Cancelled, await firstResult);
            Assert.Same(second, _viewModel.Dialog);
            Assert.False(secondResult.IsCompleted);
        }

        [Fact]
        public void BringToFront_BringsTheMainWindowToTheFront()
        {
            // Act
            _viewModel.BringToFront();

            // Assert
            _mainWindowActivatorMock.Verify(x => x.BringToFront(), Times.Once);
        }

        /// <summary>A dialog whose result is a text.</summary>
        private sealed class DialogStub() : DialogViewModel<string>(Cancelled)
        {
            /// <summary>The result of cancelling.</summary>
            public const string Cancelled = "cancelled";

            /// <inheritdoc />
            public override string Heading => "Heading";

            /// <inheritdoc />
            public override string Message => "Message";

            /// <summary>Closes the dialog with a result.</summary>
            public void Choose(string result) => CloseWith(result);
        }
    }
}
