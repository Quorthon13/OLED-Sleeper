using Moq;
using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.Tests.UI.ViewModels
{
    public class SettingsEditorViewModelTests
    {
        private readonly Mock<IMonitorSettingsSaveService> _saveServiceMock;
        private readonly DialogHostViewModel _dialogHost;
        private readonly SettingsEditorViewModel _editor;

        private readonly MonitorLayoutViewModel _first = CreateMonitor(1);
        private readonly MonitorLayoutViewModel _second = CreateMonitor(2);

        public SettingsEditorViewModelTests()
        {
            _saveServiceMock = new Mock<IMonitorSettingsSaveService>();
            _dialogHost = new DialogHostViewModel(Mock.Of<IMainWindowActivator>());
            _editor = new SettingsEditorViewModel(_saveServiceMock.Object, _dialogHost);

            SetupSave(MonitorSettingsSaveOutcome.Saved);
            _editor.ReplaceMonitors([_first, _second]);
        }

        [Fact]
        public void ChangedMonitors_ListsOnlyTheMonitorsWithUnsavedChanges()
        {
            // Act
            _first.Configuration.DimLevel = 50;

            // Assert
            Assert.Equal([_first], _editor.ChangedMonitors);
        }

        [Fact]
        public void IsDirty_WhenAlreadyDirty_RaisesNoFurtherNotification()
        {
            // Arrange
            var notifications = 0;
            _editor.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(SettingsEditorViewModel.IsDirty)) { notifications++; }
            };

            // Act
            _first.Configuration.DimLevel = 50;
            _second.Configuration.DimLevel = 50;

            // Assert
            Assert.True(_editor.IsDirty);
            Assert.Equal(1, notifications);
        }

        [Fact]
        public void ReplaceMonitors_DropsTheUnsavedChangesAndTheSelection()
        {
            // Arrange
            var replacement = CreateMonitor(3);
            _first.Configuration.DimLevel = 50;
            _editor.SelectedMonitor = _first;

            // Act
            _editor.ReplaceMonitors([replacement]);

            // Assert
            Assert.Equal([replacement], _editor.Monitors);
            Assert.Null(_editor.SelectedMonitor);
            Assert.False(_editor.IsDirty);
        }

        [Fact]
        public void ReplaceMonitors_WhenAReplacedMonitorChanges_StaysClean()
        {
            // Arrange
            _editor.ReplaceMonitors([CreateMonitor(3)]);

            // Act
            _first.Configuration.DimLevel = 50;

            // Assert
            Assert.False(_editor.IsDirty);
        }

        [Fact]
        public async Task ReplaceMonitors_WhenASaveErrorIsOpen_ClosesIt()
        {
            // Arrange
            SetupSave(MonitorSettingsSaveOutcome.Invalid, _first);
            var save = _editor.TrySaveChangesAsync();

            // Act
            _editor.ReplaceMonitors([CreateMonitor(3)]);

            // Assert
            Assert.False(await save);
            Assert.Null(_dialogHost.Dialog);
            Assert.Null(_editor.SelectedMonitor);
        }

        [Fact]
        public void DiscardChanges_RevertsEveryMonitor()
        {
            // Arrange
            _first.Configuration.DimLevel = 50;
            _second.Configuration.DimLevel = 50;

            // Act
            _editor.DiscardChanges();

            // Assert
            Assert.Empty(_editor.ChangedMonitors);
            Assert.False(_editor.IsDirty);
        }

        [Fact]
        public async Task TrySaveChangesAsync_WhenSaved_ReturnsTrueWithoutADialog()
        {
            // Arrange
            _first.Configuration.DimLevel = 50;

            // Act
            var saved = await _editor.TrySaveChangesAsync();

            // Assert
            Assert.True(saved);
            Assert.False(_editor.IsDirty);
            Assert.Null(_dialogHost.Dialog);
            _saveServiceMock.Verify(x => x.Save(_editor.Monitors), Times.Once);
        }

        [Fact]
        public async Task TrySaveChangesAsync_WhenMonitorsAreInvalid_ListsThemAndWaits()
        {
            // Arrange
            SetupSave(MonitorSettingsSaveOutcome.Invalid, _second);
            _first.Configuration.DimLevel = 50;

            // Act
            var save = _editor.TrySaveChangesAsync();

            // Assert
            Assert.False(save.IsCompleted);
            Assert.Equal([_second], SaveError.Monitors);
            Assert.True(_editor.IsDirty);

            SaveError.Cancel();
            Assert.False(await save);
        }

        [Fact]
        public async Task TrySaveChangesAsync_WhenTheWriteFails_SaysSoAndKeepsTheChanges()
        {
            // Arrange
            SetupSave(MonitorSettingsSaveOutcome.WriteFailed);
            _first.Configuration.DimLevel = 50;

            // Act
            var save = _editor.TrySaveChangesAsync();

            // Assert
            Assert.Empty(SaveError.Monitors);

            SaveError.Cancel();
            Assert.False(await save);
            Assert.True(_editor.IsDirty);
        }

        [Fact]
        public async Task TrySaveChangesAsync_WhenAMonitorIsPickedFromTheError_SelectsIt()
        {
            // Arrange
            SetupSave(MonitorSettingsSaveOutcome.Invalid, _second);
            _editor.SelectedMonitor = _first;
            var save = _editor.TrySaveChangesAsync();

            // Act
            SaveError.SelectMonitorCommand.Execute(_second);

            // Assert
            Assert.False(await save);
            Assert.Null(_dialogHost.Dialog);
            Assert.Same(_second, _editor.SelectedMonitor);
        }

        [Fact]
        public async Task TrySaveChangesAsync_WhenTheErrorIsClosed_KeepsTheSelection()
        {
            // Arrange
            SetupSave(MonitorSettingsSaveOutcome.Invalid, _second);
            _editor.SelectedMonitor = _first;
            var save = _editor.TrySaveChangesAsync();

            // Act
            SaveError.CancelCommand.Execute(null);

            // Assert
            Assert.False(await save);
            Assert.Null(_dialogHost.Dialog);
            Assert.Same(_first, _editor.SelectedMonitor);
        }

        /// <summary>
        /// The save error that is open.
        /// </summary>
        private SaveErrorViewModel SaveError => Assert.IsType<SaveErrorViewModel>(_dialogHost.Dialog);

        /// <summary>
        /// Makes saves end in an outcome. A successful save marks each monitor as saved, as the real service does.
        /// </summary>
        /// <param name="outcome">How every save should end.</param>
        /// <param name="invalidMonitors">The monitors to report as invalid.</param>
        private void SetupSave(MonitorSettingsSaveOutcome outcome, params MonitorLayoutViewModel[] invalidMonitors)
        {
            _saveServiceMock
                .Setup(x => x.Save(It.IsAny<IReadOnlyList<MonitorLayoutViewModel>>()))
                .Returns<IReadOnlyList<MonitorLayoutViewModel>>(monitors =>
                {
                    if (outcome == MonitorSettingsSaveOutcome.Saved)
                    {
                        foreach (var monitor in monitors) { monitor.Configuration.MarkAsSaved(); }
                    }

                    return new MonitorSettingsSaveResult(outcome, invalidMonitors);
                });
        }

        /// <summary>
        /// Builds a monitor.
        /// </summary>
        /// <param name="number">The monitor's display number.</param>
        /// <returns>The monitor.</returns>
        private static MonitorLayoutViewModel CreateMonitor(int number) =>
            new(new MonitorInfo { HardwareId = $"MON-{number}", DisplayNumber = number });
    }
}
