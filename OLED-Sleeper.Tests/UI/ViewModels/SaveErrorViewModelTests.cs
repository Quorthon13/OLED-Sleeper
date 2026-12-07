using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.Tests.UI.ViewModels
{
    public class SaveErrorViewModelTests
    {
        [Theory]
        [InlineData(0, "Your changes couldn't be saved", "OLED Sleeper couldn't write its settings file. Please try again.")]
        [InlineData(1, "This monitor can't be saved yet", "Pick a monitor to go to its settings.")]
        [InlineData(2, "These monitors can't be saved yet", "Pick a monitor to go to its settings.")]
        public void Text_MatchesTheNumberOfMonitors(int count, string expectedHeading, string expectedMessage)
        {
            // Act
            var viewModel = CreateViewModel(count);

            // Assert
            Assert.Equal(expectedHeading, viewModel.Heading);
            Assert.Equal(expectedMessage, viewModel.Message);
        }

        [Fact]
        public async Task SelectMonitorCommand_ClosesWithTheMonitor()
        {
            // Arrange
            var viewModel = CreateViewModel(2);

            // Act
            viewModel.SelectMonitorCommand.Execute(viewModel.Monitors[1]);

            // Assert
            Assert.Same(viewModel.Monitors[1], await viewModel.Result);
        }

        [Fact]
        public void SelectMonitorCommand_WithNoMonitor_StaysOpen()
        {
            // Arrange
            var viewModel = CreateViewModel(1);

            // Act
            viewModel.SelectMonitorCommand.Execute(null);

            // Assert
            Assert.False(viewModel.Result.IsCompleted);
        }

        [Fact]
        public async Task CancelCommand_ClosesWithNoMonitor()
        {
            // Arrange
            var viewModel = CreateViewModel(1);

            // Act
            viewModel.CancelCommand.Execute(null);

            // Assert
            Assert.Null(await viewModel.Result);
        }

        /// <summary>
        /// Builds a save error.
        /// </summary>
        /// <param name="monitorCount">How many monitors are invalid.</param>
        /// <returns>The save error.</returns>
        private static SaveErrorViewModel CreateViewModel(int monitorCount)
        {
            var monitors = Enumerable.Range(1, monitorCount)
                .Select(number => new MonitorLayoutViewModel(new MonitorInfo { HardwareId = $"MON-{number}", DisplayNumber = number }))
                .ToList();

            return new SaveErrorViewModel(monitors);
        }
    }
}
