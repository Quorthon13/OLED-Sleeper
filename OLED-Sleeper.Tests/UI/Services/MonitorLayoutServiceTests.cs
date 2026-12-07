using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.UI.Services;
using OLED_Sleeper.UI.ViewModels;
using System.Windows;

namespace OLED_Sleeper.Tests.UI.Services
{
    public class MonitorLayoutServiceTests
    {
        private readonly MonitorLayoutService _service = new();

        [Fact]
        public void ArrangeMonitors_ScalesAndCentersTheMonitorsInTheContainer()
        {
            // Arrange
            var left = CreateMonitor(new Rect(-1000, 0, 1000, 1000));
            var right = CreateMonitor(new Rect(0, 0, 1000, 1000));

            // Act
            _service.ArrangeMonitors(new[] { left, right }, 1000, 1000);

            // Assert
            AssertPosition(left, 50, 275, 450, 450);
            AssertPosition(right, 500, 275, 450, 450);
        }

        [Fact]
        public void ArrangeMonitors_WhenTheContainerChanges_MovesTheSameMonitorAndNotifies()
        {
            // Arrange
            var monitor = CreateMonitor(new Rect(0, 0, 1000, 1000));
            _service.ArrangeMonitors(new[] { monitor }, 1000, 1000);
            var notified = new List<string?>();
            monitor.PropertyChanged += (_, e) => notified.Add(e.PropertyName);

            // Act
            _service.ArrangeMonitors(new[] { monitor }, 2000, 500);

            // Assert
            AssertPosition(monitor, 775, 25, 450, 450);
            Assert.Contains(nameof(MonitorLayoutViewModel.ScaledWidth), notified);
            Assert.Contains(nameof(MonitorLayoutViewModel.ScaledHeight), notified);
            Assert.Contains(nameof(MonitorLayoutViewModel.ScaledLeft), notified);
            Assert.Contains(nameof(MonitorLayoutViewModel.ScaledTop), notified);
        }

        [Fact]
        public void ArrangeMonitors_WithNoMonitors_DoesNotThrow()
        {
            // Act
            var exception = Record.Exception(
                () => _service.ArrangeMonitors(Array.Empty<MonitorLayoutViewModel>(), 1000, 1000));

            // Assert
            Assert.Null(exception);
        }

        /// <summary>
        /// Asserts where a monitor was placed in the layout view.
        /// </summary>
        /// <param name="monitor">The monitor to check.</param>
        /// <param name="left">The expected left position.</param>
        /// <param name="top">The expected top position.</param>
        /// <param name="width">The expected width.</param>
        /// <param name="height">The expected height.</param>
        private static void AssertPosition(MonitorLayoutViewModel monitor, double left, double top, double width, double height)
        {
            Assert.Equal(left, monitor.ScaledLeft, 6);
            Assert.Equal(top, monitor.ScaledTop, 6);
            Assert.Equal(width, monitor.ScaledWidth, 6);
            Assert.Equal(height, monitor.ScaledHeight, 6);
        }

        /// <summary>
        /// Builds a layout view model over a monitor with the supplied bounds.
        /// </summary>
        /// <param name="bounds">The monitor's bounds on the desktop.</param>
        /// <returns>A layout view model that has not been positioned yet.</returns>
        private static MonitorLayoutViewModel CreateMonitor(Rect bounds)
        {
            return new MonitorLayoutViewModel(new MonitorInfo { HardwareId = "MON", Bounds = bounds });
        }
    }
}
