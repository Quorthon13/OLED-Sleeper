using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.Tests.UI.ViewModels
{
    public class UnsavedChangesPromptViewModelTests
    {
        [Theory]
        [InlineData(1, "Save changes to this monitor?")]
        [InlineData(2, "Save changes to these monitors?")]
        public void Heading_MatchesTheNumberOfMonitors(int count, string expected)
        {
            // Act
            var viewModel = CreateViewModel(count);

            // Assert
            Assert.Equal(expected, viewModel.Heading);
        }

        [Theory]
        [InlineData(UnsavedChangesReason.Hide, "The window is about to hide.")]
        [InlineData(UnsavedChangesReason.Exit, "OLED Sleeper is about to exit.")]
        [InlineData(UnsavedChangesReason.Reload, "The monitors are about to reload.")]
        public void Message_MatchesTheReason(UnsavedChangesReason reason, string expected)
        {
            // Act
            var viewModel = CreateViewModel(reason: reason);

            // Assert
            Assert.Equal(expected, viewModel.Message);
        }

        [Fact]
        public void Result_BeforeAnyCommand_IsPending()
        {
            // Act
            var viewModel = CreateViewModel();

            // Assert
            Assert.False(viewModel.Result.IsCompleted);
        }

        [Fact]
        public async Task SaveCommand_AnswersSave()
        {
            // Arrange
            var viewModel = CreateViewModel();

            // Act
            viewModel.SaveCommand.Execute(null);

            // Assert
            Assert.Equal(UnsavedChangesAnswer.Save, await viewModel.Result);
        }

        [Fact]
        public async Task DiscardCommand_AnswersDiscard()
        {
            // Arrange
            var viewModel = CreateViewModel();

            // Act
            viewModel.DiscardCommand.Execute(null);

            // Assert
            Assert.Equal(UnsavedChangesAnswer.Discard, await viewModel.Result);
        }

        [Fact]
        public async Task CancelCommand_AnswersCancel()
        {
            // Arrange
            var viewModel = CreateViewModel();

            // Act
            viewModel.CancelCommand.Execute(null);

            // Assert
            Assert.Equal(UnsavedChangesAnswer.Cancel, await viewModel.Result);
        }

        [Fact]
        public async Task Result_WhenAnsweredTwice_KeepsTheFirst()
        {
            // Arrange
            var viewModel = CreateViewModel();

            // Act
            viewModel.SaveCommand.Execute(null);
            viewModel.CancelCommand.Execute(null);

            // Assert
            Assert.Equal(UnsavedChangesAnswer.Save, await viewModel.Result);
        }

        /// <summary>
        /// Builds a prompt.
        /// </summary>
        /// <param name="monitorCount">How many monitors have unsaved changes.</param>
        /// <param name="reason">The action that would lose the changes.</param>
        /// <returns>The prompt.</returns>
        private static UnsavedChangesPromptViewModel CreateViewModel(
            int monitorCount = 1, UnsavedChangesReason reason = UnsavedChangesReason.Hide)
        {
            var monitors = Enumerable.Range(1, monitorCount)
                .Select(number => new MonitorLayoutViewModel(new MonitorInfo { HardwareId = $"MON-{number}", DisplayNumber = number }))
                .ToList();

            return new UnsavedChangesPromptViewModel(monitors, reason);
        }
    }
}
