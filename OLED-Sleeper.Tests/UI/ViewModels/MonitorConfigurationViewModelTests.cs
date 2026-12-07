using OLED_Sleeper.Features.MonitorBehavior.Models;
using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.Tests.UI.ViewModels
{
    public class MonitorConfigurationViewModelTests
    {
        private readonly MonitorConfigurationViewModel _viewModel =
            new MonitorLayoutViewModel(new MonitorInfo { HardwareId = "MON-1", DisplayNumber = 1 }).Configuration;

        [Fact]
        public void Errors_WhenManagedAndValid_IsEmpty()
        {
            // Arrange
            _viewModel.IsManaged = true;
            _viewModel.Behavior = MonitorBehaviorType.Blackout;

            // Assert
            Assert.Empty(_viewModel.Errors);
            Assert.Empty(_viewModel.ErrorText);
            Assert.True(_viewModel.IsValid);
        }

        [Fact]
        public void Errors_WhenManagedAndInvalid_ListsEveryProblem()
        {
            // Arrange
            _viewModel.IsManaged = true;
            _viewModel.IdleValue = null;
            _viewModel.IsActiveOnMousePosition = false;

            // Assert
            Assert.Equal(
                [
                    "A monitor behavior must be selected.",
                    "Idle time value must be a number greater than zero.",
                    "At least one 'Consider Active When' option must be selected."
                ],
                _viewModel.Errors);
            Assert.Equal(_viewModel.Errors, _viewModel.ErrorText.Split(Environment.NewLine));
            Assert.False(_viewModel.IsValid);
        }

        [Fact]
        public void Errors_WhenUnmanaged_IsEmpty()
        {
            // Arrange
            _viewModel.IdleValue = 0;

            // Assert
            Assert.Empty(_viewModel.Errors);
            Assert.Empty(_viewModel.ErrorText);
            Assert.True(_viewModel.IsValid);
        }
    }
}
