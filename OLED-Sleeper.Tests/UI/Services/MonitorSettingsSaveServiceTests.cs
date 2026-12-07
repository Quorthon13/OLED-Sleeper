using Moq;
using OLED_Sleeper.Features.MonitorBehavior.Models;
using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.Features.UserSettings.Models;
using OLED_Sleeper.Features.UserSettings.Services.Interfaces;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Services;
using OLED_Sleeper.UI.ViewModels;
using System.Windows;

namespace OLED_Sleeper.Tests.UI.Services
{
    public class MonitorSettingsSaveServiceTests
    {
        private readonly Mock<IMonitorSettingsFileService> _settingsServiceMock;
        private readonly MonitorSettingsSaveService _service;

        /// <summary>The settings handed to the settings file service, or null when it was never called.</summary>
        private List<MonitorSettings>? _writtenSettings;

        public MonitorSettingsSaveServiceTests()
        {
            _settingsServiceMock = new Mock<IMonitorSettingsFileService>();

            _settingsServiceMock
                .Setup(x => x.TrySaveSettings(It.IsAny<List<MonitorSettings>>()))
                .Callback<List<MonitorSettings>>(settings => _writtenSettings = settings)
                .Returns(true);

            _service = new MonitorSettingsSaveService(_settingsServiceMock.Object);
        }

        [Fact]
        public void Save_WhenSettingsAreValid_WritesThem()
        {
            // Arrange
            var monitor = CreateManagedMonitor("MON-1");
            monitor.Configuration.DimLevel = 50;

            // Act
            var result = _service.Save(new[] { monitor });

            // Assert
            Assert.Equal(MonitorSettingsSaveOutcome.Saved, result.Outcome);
            Assert.Empty(result.InvalidMonitors);
            Assert.NotNull(_writtenSettings);
            var entry = Assert.Single(_writtenSettings!);
            Assert.Equal("MON-1", entry.HardwareId);
            Assert.Equal(50, entry.DimLevel);
        }

        [Fact]
        public void Save_WhenSettingsAreValid_MarksEveryMonitorAsSaved()
        {
            // Arrange
            var first = CreateManagedMonitor("MON-1");
            var second = CreateManagedMonitor("MON-2", 2);
            first.Configuration.DimLevel = 50;
            Assert.True(first.Configuration.IsDirty);

            // Act
            _service.Save(new[] { first, second });

            // Assert
            Assert.False(first.Configuration.IsDirty);
            Assert.False(second.Configuration.IsDirty);
        }

        [Fact]
        public void Save_WhenManagedMonitorsAreInvalid_ReturnsThemAndWritesNothing()
        {
            // Arrange
            var first = CreateManagedMonitor("MON-1");
            var valid = CreateManagedMonitor("MON-2", 2);
            var second = CreateManagedMonitor("MON-3", 3);
            first.Configuration.IdleValue = 0;
            valid.Configuration.DimLevel = 50;
            second.Configuration.Behavior = MonitorBehaviorType.None;

            // Act
            var result = _service.Save(new[] { first, valid, second });

            // Assert
            Assert.Equal(MonitorSettingsSaveOutcome.Invalid, result.Outcome);
            Assert.Equal([first, second], result.InvalidMonitors);
            Assert.True(valid.Configuration.IsDirty);
            _settingsServiceMock.Verify(x => x.TrySaveSettings(It.IsAny<List<MonitorSettings>>()), Times.Never);
        }

        [Fact]
        public void Save_WhenTheWriteFails_KeepsTheChangesUnsaved()
        {
            // Arrange
            var monitor = CreateManagedMonitor("MON-1");
            monitor.Configuration.DimLevel = 50;
            _settingsServiceMock.Setup(x => x.TrySaveSettings(It.IsAny<List<MonitorSettings>>())).Returns(false);

            // Act
            var result = _service.Save(new[] { monitor });

            // Assert
            Assert.Equal(MonitorSettingsSaveOutcome.WriteFailed, result.Outcome);
            Assert.Empty(result.InvalidMonitors);
            Assert.True(monitor.Configuration.IsDirty);
        }

        [Fact]
        public void Save_WhenAMonitorIsInvalidButUnmanaged_SavesAnyway()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            monitor.Configuration.IdleValue = 0;

            // Act
            var result = _service.Save(new[] { monitor });

            // Assert
            Assert.Equal(MonitorSettingsSaveOutcome.Saved, result.Outcome);
            Assert.Empty(result.InvalidMonitors);
            _settingsServiceMock.Verify(x => x.TrySaveSettings(It.IsAny<List<MonitorSettings>>()), Times.Once);
        }

        [Fact]
        public void Save_WithNoMonitors_WritesAnEmptyList()
        {
            // Act
            var result = _service.Save(Array.Empty<MonitorLayoutViewModel>());

            // Assert
            Assert.Equal(MonitorSettingsSaveOutcome.Saved, result.Outcome);
            Assert.Empty(result.InvalidMonitors);
            Assert.NotNull(_writtenSettings);
            Assert.Empty(_writtenSettings!);
        }

        /// <summary>
        /// Builds a managed monitor whose configuration is otherwise valid.
        /// </summary>
        /// <param name="hardwareId">The hardware ID for the monitor.</param>
        /// <param name="displayNumber">The display number for the monitor.</param>
        /// <returns>A layout view model over the described monitor.</returns>
        private static MonitorLayoutViewModel CreateManagedMonitor(string hardwareId, int displayNumber = 1)
        {
            var monitor = CreateMonitor(hardwareId, displayNumber);
            monitor.Configuration.ApplySettings(new MonitorSettings
            {
                HardwareId = hardwareId,
                IsManaged = true,
                Behavior = MonitorBehaviorType.Blackout,
                IdleValue = 5,
                IdleUnit = TimeUnit.Minutes,
                IsActiveOnInput = true
            });
            monitor.Configuration.MarkAsSaved();

            return monitor;
        }

        /// <summary>
        /// Builds a layout view model over a 1920x1080 monitor with the supplied hardware ID.
        /// </summary>
        /// <param name="hardwareId">The hardware ID for the monitor.</param>
        /// <param name="displayNumber">The display number for the monitor.</param>
        /// <returns>A layout view model over the described monitor.</returns>
        private static MonitorLayoutViewModel CreateMonitor(string hardwareId, int displayNumber = 1)
        {
            var monitorInfo = new MonitorInfo
            {
                HardwareId = hardwareId,
                DisplayNumber = displayNumber,
                DeviceName = $@"\\.\DISPLAY{displayNumber}",
                Bounds = new Rect(0, 0, 1920, 1080)
            };

            return new MonitorLayoutViewModel(monitorInfo);
        }
    }
}
