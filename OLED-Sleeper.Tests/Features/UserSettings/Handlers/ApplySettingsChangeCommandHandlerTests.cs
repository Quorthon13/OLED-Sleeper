using Moq;
using OLED_Sleeper.Features.MonitorBehavior.Commands;
using OLED_Sleeper.Features.MonitorIdleDetection.Services.Interfaces;
using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.Features.MonitorInformation.Services.Interfaces;
using OLED_Sleeper.Features.UserSettings.Commands;
using OLED_Sleeper.Features.UserSettings.Handlers;
using OLED_Sleeper.Features.UserSettings.Models;
using OLED_Sleeper.Features.UserSettings.Services.Interfaces;
using OLED_Sleeper.Messaging.Interfaces;

namespace OLED_Sleeper.Tests.Features.UserSettings.Handlers
{
    public class ApplySettingsChangeCommandHandlerTests
    {
        private readonly Mock<IMediator> _mediatorMock;
        private readonly Mock<IMonitorIdleDetectionService> _idleDetectionServiceMock;
        private readonly Mock<IMonitorInfoManager> _monitorInfoManagerMock;
        private readonly Mock<IMonitorSettingsFileService> _settingsFileServiceMock;
        private readonly ApplySettingsChangeCommandHandler _handler;

        public ApplySettingsChangeCommandHandlerTests()
        {
            _mediatorMock = new Mock<IMediator>();
            _idleDetectionServiceMock = new Mock<IMonitorIdleDetectionService>();
            _monitorInfoManagerMock = new Mock<IMonitorInfoManager>();
            _settingsFileServiceMock = new Mock<IMonitorSettingsFileService>();

            _handler = new ApplySettingsChangeCommandHandler(
                _mediatorMock.Object,
                _idleDetectionServiceMock.Object,
                _monitorInfoManagerMock.Object,
                _settingsFileServiceMock.Object);
        }

        [Fact]
        public async Task HandleAsync_WhenAStoredMonitorWasNotSupplied_KeepsItInIdleDetection()
        {
            // Arrange
            var stored = SetupStoredSettings("A", "B");
            var monitors = SetupMonitors("A", "B");

            // Act
            await _handler.HandleAsync(CreateCommand("A"));

            // Assert
            _idleDetectionServiceMock.Verify(x => x.UpdateSettingsAsync(stored, monitors), Times.Once);
        }

        [Fact]
        public async Task HandleAsync_WhenAConnectedMonitorWasNotSupplied_RestoresItToo()
        {
            // Arrange
            SetupStoredSettings("A", "B");
            SetupMonitors("A", "B");

            // Act
            await _handler.HandleAsync(CreateCommand("A"));

            // Assert
            VerifyRestored("A", Times.Once());
            VerifyRestored("B", Times.Once());
        }

        [Fact]
        public async Task HandleAsync_WhenAStoredMonitorIsDisconnected_DoesNotRestoreIt()
        {
            // Arrange
            SetupStoredSettings("A", "B");
            SetupMonitors("A");

            // Act
            await _handler.HandleAsync(CreateCommand("A"));

            // Assert
            VerifyRestored("A", Times.Once());
            VerifyRestored("B", Times.Never());
        }

        [Fact]
        public async Task HandleAsync_WhenASuppliedMonitorIsMissingFromTheScan_StillRestoresIt()
        {
            // Arrange
            SetupStoredSettings("A");
            SetupMonitors();

            // Act
            await _handler.HandleAsync(CreateCommand("A"));

            // Assert
            VerifyRestored("A", Times.Once());
        }

        [Fact]
        public async Task HandleAsync_WhenRestoring_HasAlreadyUpdatedIdleDetection()
        {
            // Arrange
            SetupStoredSettings("A");
            SetupMonitors("A");
            var calls = new List<string>();
            _idleDetectionServiceMock
                .Setup(x => x.UpdateSettingsAsync(It.IsAny<List<MonitorSettings>>(), It.IsAny<IReadOnlyList<MonitorInfo>>()))
                .Callback(() => calls.Add("update"))
                .Returns(Task.CompletedTask);
            _mediatorMock
                .Setup(x => x.SendAsync(It.IsAny<RestoreMonitorStateCommand>()))
                .Callback(() => calls.Add("restore"))
                .Returns(Task.CompletedTask);

            // Act
            await _handler.HandleAsync(CreateCommand("A"));

            // Assert
            Assert.Equal(new[] { "update", "restore" }, calls);
        }

        [Fact]
        public async Task HandleAsync_WhenTheMonitorScanFails_DoesNotThrow()
        {
            // Arrange
            _monitorInfoManagerMock
                .Setup(x => x.GetCurrentMonitorsAsync())
                .ThrowsAsync(new InvalidOperationException("Simulated scan failure."));

            // Act
            var exception = await Record.ExceptionAsync(() => _handler.HandleAsync(CreateCommand("A")));

            // Assert
            Assert.Null(exception);
        }

        /// <summary>
        /// Makes the file service report settings for the given monitors.
        /// </summary>
        /// <param name="hardwareIds">The hardware IDs of the monitors with stored settings.</param>
        /// <returns>The list the file service returns.</returns>
        private List<MonitorSettings> SetupStoredSettings(params string[] hardwareIds)
        {
            var settings = CreateSettings(hardwareIds);
            _settingsFileServiceMock.Setup(x => x.LoadSettings()).Returns(settings);

            return settings;
        }

        /// <summary>
        /// Makes the monitor scan report the given monitors as connected.
        /// </summary>
        /// <param name="hardwareIds">The hardware IDs of the connected monitors.</param>
        /// <returns>The list the scan returns.</returns>
        private List<MonitorInfo> SetupMonitors(params string[] hardwareIds)
        {
            var monitors = hardwareIds.Select(id => new MonitorInfo { HardwareId = id }).ToList();
            _monitorInfoManagerMock.Setup(x => x.GetCurrentMonitorsAsync()).ReturnsAsync(monitors);

            return monitors;
        }

        /// <summary>
        /// Asserts how many times a monitor was restored.
        /// </summary>
        /// <param name="hardwareId">The hardware ID of the monitor.</param>
        /// <param name="times">The expected number of restores.</param>
        private void VerifyRestored(string hardwareId, Times times)
            => _mediatorMock.Verify(x => x.SendAsync(It.Is<RestoreMonitorStateCommand>(c => c.HardwareId == hardwareId)), times);

        /// <summary>
        /// Builds a command carrying changed settings for the given monitors.
        /// </summary>
        private static ApplySettingsChangeCommand CreateCommand(params string[] hardwareIds)
            => new() { Settings = CreateSettings(hardwareIds) };

        /// <summary>
        /// Builds a managed settings entry for each of the given monitors.
        /// </summary>
        private static List<MonitorSettings> CreateSettings(params string[] hardwareIds)
            => hardwareIds.Select(id => new MonitorSettings { HardwareId = id, IsManaged = true }).ToList();
    }
}
