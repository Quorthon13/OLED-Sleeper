using Moq;
using OLED_Sleeper.Features.MonitorInformation.Models;
using OLED_Sleeper.Tests.TestDoubles;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;
using System.Collections.ObjectModel;
using System.Windows;

namespace OLED_Sleeper.Tests.UI.ViewModels
{
    public class MainViewModelTests
    {
        private readonly Mock<IWorkspaceService> _workspaceServiceMock;
        private readonly Mock<IMonitorLayoutService> _layoutServiceMock;
        private readonly Mock<IMonitorSettingsSaveService> _saveServiceMock;
        private readonly Mock<IUnsavedSettingsService> _unsavedSettingsServiceMock;
        private readonly ImmediateDispatcher _dispatcher;
        private readonly SettingsEditorViewModel _editor;
        private readonly MainViewModel _viewModel;

        public MainViewModelTests()
        {
            _workspaceServiceMock = new Mock<IWorkspaceService>();
            _layoutServiceMock = new Mock<IMonitorLayoutService>();
            _saveServiceMock = new Mock<IMonitorSettingsSaveService>();
            _unsavedSettingsServiceMock = new Mock<IUnsavedSettingsService>();
            _dispatcher = new ImmediateDispatcher();

            SetupWorkspace();
            SetupSave(MonitorSettingsSaveOutcome.Saved);
            SetupReloadAnswer(true);

            var dialogHost = new DialogHostViewModel(Mock.Of<IMainWindowActivator>());
            _editor = new SettingsEditorViewModel(_saveServiceMock.Object, dialogHost);

            _viewModel = new MainViewModel(
                _workspaceServiceMock.Object,
                _layoutServiceMock.Object,
                _unsavedSettingsServiceMock.Object,
                _dispatcher,
                _editor,
                dialogHost);
        }

        [Fact]
        public void LoadMonitors_PopulatesMonitors()
        {
            // Arrange
            var first = CreateMonitor("MON-1");
            var second = CreateMonitor("MON-2", 2);

            // Act
            LoadMonitors(first, second);

            // Assert
            Assert.Equal(new[] { first, second }, _editor.Monitors);
        }

        [Fact]
        public void ReloadMonitorsCommand_ReplacesPreviousMonitors()
        {
            // Arrange
            LoadMonitors(CreateMonitor("MON-1"), CreateMonitor("MON-2", 2));
            var replacement = CreateMonitor("MON-3", 3);

            // Act
            ReloadMonitors(replacement);

            // Assert
            Assert.Equal(new[] { replacement }, _editor.Monitors);
        }

        [Fact]
        public void LoadMonitors_WhenNotOnUiThread_MarshalsOnceAndStillPopulates()
        {
            // Arrange
            _dispatcher.IsOnUiThread = false;
            var monitor = CreateMonitor("MON-1");

            // Act
            LoadMonitors(monitor);

            // Assert
            Assert.Equal(new[] { monitor }, _editor.Monitors);
            Assert.Equal(1, _dispatcher.InvokeCount);
        }

        [Fact]
        public void LoadMonitors_WhenOnUiThread_DoesNotUseDispatcher()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");

            // Act
            LoadMonitors(monitor);

            // Assert
            Assert.Equal(new[] { monitor }, _editor.Monitors);
            Assert.Equal(0, _dispatcher.InvokeCount);
        }

        [Fact]
        public async Task LoadMonitors_SetsLoadingWhileBuildingAndClearsItWhenDone()
        {
            // Arrange
            var pendingBuild = SetupPendingBuild();

            // Act
            _viewModel.LoadMonitors();
            var loadingWhileBuilding = _viewModel.IsLoading;
            pendingBuild.SetResult(Collect(CreateMonitor("MON-1")));
            await pendingBuild.Task;

            // Assert
            Assert.True(loadingWhileBuilding);
            Assert.False(_viewModel.IsLoading);
        }

        [Fact]
        public async Task ReloadMonitorsCommand_WhenItSupersedesAPendingBuild_DiscardsTheStaleResult()
        {
            // Arrange
            var stale = CreateMonitor("STALE");
            var current = CreateMonitor("CURRENT");
            var pendingBuild = SetupPendingBuild();
            _viewModel.LoadMonitors();

            // Act
            ReloadMonitors(current);
            pendingBuild.SetResult(Collect(stale));
            await pendingBuild.Task;

            // Assert
            Assert.Equal(new[] { current }, _editor.Monitors);
            Assert.False(_viewModel.IsLoading);
        }

        [Fact]
        public async Task LoadMonitors_WhenResizedWhileBuilding_ArrangesTheResultForTheLatestSize()
        {
            // Arrange
            var pendingBuild = SetupPendingBuild();
            _viewModel.RecalculateLayout(800, 600);
            _viewModel.LoadMonitors();
            _viewModel.RecalculateLayout(1024, 768);
            _layoutServiceMock.Invocations.Clear();

            // Act
            pendingBuild.SetResult(Collect(CreateMonitor("MON-1")));
            await pendingBuild.Task;

            // Assert
            _workspaceServiceMock.Verify(x => x.BuildWorkspaceAsync(), Times.Once);
            _layoutServiceMock.Verify(x => x.ArrangeMonitors(_editor.Monitors, 1024, 768), Times.Once);
            _layoutServiceMock.VerifyNoOtherCalls();
        }

        [Fact]
        public void LoadMonitors_BeforeAContainerSizeIsKnown_LoadsWithoutArranging()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");

            // Act
            LoadMonitors(monitor);

            // Assert
            Assert.Equal(new[] { monitor }, _editor.Monitors);
            _layoutServiceMock.VerifyNoOtherCalls();
        }

        [Fact]
        public void LoadMonitors_WhenMonitorsAreAlreadyLoaded_ReplacesThemAndClearsTheSelection()
        {
            // Arrange
            var original = CreateMonitor("MON-1");
            LoadMonitors(original);
            _viewModel.SelectMonitorCommand.Execute(original);
            var first = CreateMonitor("MON-1");
            var connectedLater = CreateMonitor("MON-2", 2);

            // Act
            LoadMonitors(first, connectedLater);

            // Assert
            Assert.Equal(new[] { first, connectedLater }, _editor.Monitors);
            Assert.Null(_editor.SelectedMonitor);
        }

        [Fact]
        public void RecalculateLayout_WhenMonitorsAreLoaded_ArrangesThemWithoutRebuilding()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);

            // Act
            _viewModel.RecalculateLayout(1024, 768);

            // Assert
            Assert.Same(monitor, Assert.Single(_editor.Monitors));
            _layoutServiceMock.Verify(x => x.ArrangeMonitors(_editor.Monitors, 1024, 768), Times.Once);
            _workspaceServiceMock.Verify(x => x.BuildWorkspaceAsync(), Times.Once);
        }

        [Fact]
        public void RecalculateLayout_WhenAMonitorIsBeingEdited_KeepsTheSelectionAndTheUnsavedChanges()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);
            _viewModel.SelectMonitorCommand.Execute(monitor);
            monitor.Configuration.IsManaged = true;
            SetupWorkspace(CreateMonitor("MON-1"));

            // Act
            _viewModel.RecalculateLayout(1024, 768);

            // Assert
            Assert.Same(monitor, _editor.SelectedMonitor);
            Assert.True(_editor.SelectedMonitor!.Configuration.IsManaged);
            Assert.True(_editor.IsDirty);
        }

        [Fact]
        public void ReloadMonitorsCommand_WhenAMonitorHasUnsavedChanges_DropsThem()
        {
            // Arrange
            var edited = CreateMonitor("MON-1");
            LoadMonitors(edited);
            edited.Configuration.IsManaged = true;

            // Act
            ReloadMonitors(CreateMonitor("MON-1"));

            // Assert
            Assert.False(Assert.Single(_editor.Monitors).Configuration.IsManaged);
            Assert.False(_editor.IsDirty);
        }

        [Fact]
        public void ReloadMonitorsCommand_ClearsSelection()
        {
            // Arrange
            var original = CreateMonitor("MON-1");
            LoadMonitors(original);
            _viewModel.SelectMonitorCommand.Execute(original);

            // Act
            ReloadMonitors(CreateMonitor("MON-1"));

            // Assert
            Assert.Null(_editor.SelectedMonitor);
        }

        [Fact]
        public void LoadMonitors_WhenMonitorConfigurationChanges_MarksViewModelDirty()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);

            // Act
            monitor.Configuration.DimLevel = 50;

            // Assert
            Assert.True(_editor.IsDirty);
            Assert.Equal("OLED Sleeper Settings*", _viewModel.WindowTitle);
        }

        [Fact]
        public void SelectMonitorCommand_SelectsMonitorAndDeselectsPrevious()
        {
            // Arrange
            var first = CreateMonitor("MON-1");
            var second = CreateMonitor("MON-2", 2);
            LoadMonitors(first, second);

            // Act
            _viewModel.SelectMonitorCommand.Execute(first);
            _viewModel.SelectMonitorCommand.Execute(second);

            // Assert
            Assert.Same(second, _editor.SelectedMonitor);
            Assert.False(first.IsSelected);
            Assert.True(second.IsSelected);
        }

        [Fact]
        public void SelectMonitorCommand_WithUnrelatedParameter_KeepsCurrentSelection()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);
            _viewModel.SelectMonitorCommand.Execute(monitor);

            // Act
            _viewModel.SelectMonitorCommand.Execute("not a monitor");

            // Assert
            Assert.Same(monitor, _editor.SelectedMonitor);
        }

        [Fact]
        public void RecalculateLayout_WhenNoMonitorsAreLoaded_RequestsNoBuild()
        {
            // Act
            _viewModel.RecalculateLayout(800, 600);

            // Assert
            Assert.False(_viewModel.IsLoading);
            _workspaceServiceMock.Verify(x => x.BuildWorkspaceAsync(), Times.Never);
        }

        [Theory]
        [InlineData(0, 600)]
        [InlineData(800, 0)]
        public void RecalculateLayout_WithNonPositiveSize_ArrangesNothing(double width, double height)
        {
            // Arrange
            LoadMonitors(CreateMonitor("MON-1"));

            // Act
            _viewModel.RecalculateLayout(width, height);

            // Assert
            _layoutServiceMock.VerifyNoOtherCalls();
        }

        [Fact]
        public void LoadMonitors_WhenWorkspaceTaskFaults_DoesNotThrowAndClearsLoading()
        {
            // Arrange
            SetupFaultedBuild();

            // Act
            var exception = Record.Exception(() => _viewModel.LoadMonitors());

            // Assert
            Assert.Null(exception);
            Assert.False(_viewModel.IsLoading);
        }

        [Fact]
        public void LoadMonitors_WhenThePreviousBuildFailed_BuildsAgain()
        {
            // Arrange
            SetupFaultedBuild();
            _viewModel.LoadMonitors();
            var monitor = CreateMonitor("MON-1");

            // Act
            LoadMonitors(monitor);

            // Assert
            Assert.Equal(new[] { monitor }, _editor.Monitors);
        }

        [Fact]
        public void ReloadMonitorsCommand_ArrangesTheResultForTheCurrentContainerSize()
        {
            // Arrange
            _viewModel.RecalculateLayout(800, 600);
            _layoutServiceMock.Invocations.Clear();

            // Act
            ReloadMonitors(CreateMonitor("MON-1"));

            // Assert
            _workspaceServiceMock.Verify(x => x.RefreshWorkspaceAsync(), Times.Once);
            _layoutServiceMock.Verify(x => x.ArrangeMonitors(_editor.Monitors, 800, 600), Times.Once);
        }

        [Fact]
        public void ReloadMonitorsCommand_WhenTheUserKeepsTheirChanges_ReloadsNothing()
        {
            // Arrange
            var edited = CreateMonitor("MON-1");
            LoadMonitors(edited);
            edited.Configuration.IsManaged = true;
            SetupReloadAnswer(false);

            // Act
            _viewModel.ReloadMonitorsCommand.Execute(null);

            // Assert
            Assert.Same(edited, Assert.Single(_editor.Monitors));
            Assert.True(_editor.IsDirty);
            Assert.False(_viewModel.IsLoading);
            _workspaceServiceMock.Verify(x => x.RefreshWorkspaceAsync(), Times.Never);
        }

        [Fact]
        public void LoadMonitors_DoesNotAskAboutUnsavedChanges()
        {
            // Act
            LoadMonitors(CreateMonitor("MON-1"));

            // Assert
            _unsavedSettingsServiceMock.VerifyNoOtherCalls();
        }

        [Fact]
        public void WindowTitle_WhenTheDirtyStateChanges_Notifies()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);
            var notifications = new List<string?>();
            _viewModel.PropertyChanged += (_, e) => notifications.Add(e.PropertyName);

            // Act
            monitor.Configuration.DimLevel = 50;

            // Assert
            Assert.Equal(nameof(MainViewModel.WindowTitle), Assert.Single(notifications));
        }

        [Fact]
        public void DiscardChangesCommand_RevertsEachMonitorAndKeepsTheSelection()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);
            _viewModel.SelectMonitorCommand.Execute(monitor);
            var savedDimLevel = monitor.Configuration.DimLevel;
            monitor.Configuration.DimLevel = 50;

            // Act
            _viewModel.DiscardChangesCommand.Execute(null);

            // Assert
            Assert.Equal(savedDimLevel, monitor.Configuration.DimLevel);
            Assert.False(_editor.IsDirty);
            Assert.Same(monitor, _editor.SelectedMonitor);
            _workspaceServiceMock.Verify(x => x.RefreshWorkspaceAsync(), Times.Never);
        }

        [Fact]
        public void SaveSettingsCommand_WhenSaveSucceeds_ClearsDirtyStateAndConfirmsOnTheButton()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);
            monitor.Configuration.DimLevel = 50;
            Assert.True(_editor.IsDirty);

            // Act
            _viewModel.SaveSettingsCommand.Execute(null);

            // Assert
            _saveServiceMock.Verify(x => x.Save(_editor.Monitors), Times.Once);
            Assert.False(_editor.IsDirty);
            Assert.Equal("Saved!", _viewModel.SaveButtonText);
        }

        [Fact]
        public void SaveSettingsCommand_WhenSaveIsRejected_KeepsDirtyStateAndLeavesTheButtonAlone()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);
            monitor.Configuration.DimLevel = 50;
            SetupSave(MonitorSettingsSaveOutcome.Invalid);

            // Act
            _viewModel.SaveSettingsCommand.Execute(null);

            // Assert
            Assert.Equal("Save Settings", _viewModel.SaveButtonText);
            Assert.True(_editor.IsDirty);

            // The test run does not end while the command is waiting for the save error.
            Assert.IsType<SaveErrorViewModel>(_viewModel.DialogHost.Dialog).Cancel();
        }

        [Fact]
        public void SaveAndDiscardCommands_WhenNothingIsDirty_CannotExecute()
        {
            // Arrange
            LoadMonitors(CreateMonitor("MON-1"));

            // Act
            var canSave = _viewModel.SaveSettingsCommand.CanExecute(null);
            var canDiscard = _viewModel.DiscardChangesCommand.CanExecute(null);

            // Assert
            Assert.False(canSave);
            Assert.False(canDiscard);
        }

        [Fact]
        public void SaveAndDiscardCommands_WhenAMonitorIsDirty_CanExecute()
        {
            // Arrange
            var monitor = CreateMonitor("MON-1");
            LoadMonitors(monitor);

            // Act
            monitor.Configuration.DimLevel = 50;

            // Assert
            Assert.True(_viewModel.SaveSettingsCommand.CanExecute(null));
            Assert.True(_viewModel.DiscardChangesCommand.CanExecute(null));
        }

        /// <summary>
        /// Makes both workspace builds return the supplied monitors as soon as they are awaited.
        /// </summary>
        /// <param name="monitors">The monitors each build should produce.</param>
        private void SetupWorkspace(params MonitorLayoutViewModel[] monitors)
        {
            _workspaceServiceMock
                .Setup(x => x.BuildWorkspaceAsync())
                .ReturnsAsync(() => Collect(monitors));
            _workspaceServiceMock
                .Setup(x => x.RefreshWorkspaceAsync())
                .ReturnsAsync(() => Collect(monitors));
        }

        /// <summary>
        /// Makes every build fail until the workspace is set up again.
        /// </summary>
        private void SetupFaultedBuild()
        {
            _workspaceServiceMock
                .Setup(x => x.BuildWorkspaceAsync())
                .Returns(Task.FromException<ObservableCollection<MonitorLayoutViewModel>>(
                    new InvalidOperationException("Simulated workspace failure.")));
        }

        /// <summary>
        /// Makes the next build hang until the returned source is completed, so a second build can
        /// be started while the first is still in flight.
        /// </summary>
        /// <returns>The source that completes the pending build.</returns>
        private TaskCompletionSource<ObservableCollection<MonitorLayoutViewModel>> SetupPendingBuild()
        {
            var pending = new TaskCompletionSource<ObservableCollection<MonitorLayoutViewModel>>();
            _workspaceServiceMock
                .Setup(x => x.BuildWorkspaceAsync())
                .Returns(pending.Task);

            return pending;
        }

        /// <summary>
        /// Loads the supplied monitors, as showing the window does.
        /// </summary>
        /// <param name="monitors">The monitors the build should produce.</param>
        private void LoadMonitors(params MonitorLayoutViewModel[] monitors)
        {
            SetupWorkspace(monitors);
            _viewModel.LoadMonitors();
        }

        /// <summary>
        /// Replaces the loaded monitors with the supplied ones, as the reload button does.
        /// </summary>
        /// <param name="monitors">The monitors the refresh should produce.</param>
        private void ReloadMonitors(params MonitorLayoutViewModel[] monitors)
        {
            SetupWorkspace(monitors);
            _viewModel.ReloadMonitorsCommand.Execute(null);
        }

        /// <summary>
        /// Makes saves end in an outcome. A successful save marks each monitor as saved, as the real service does.
        /// </summary>
        /// <param name="outcome">How every save should end.</param>
        private void SetupSave(MonitorSettingsSaveOutcome outcome)
        {
            _saveServiceMock
                .Setup(x => x.Save(It.IsAny<IReadOnlyList<MonitorLayoutViewModel>>()))
                .Returns<IReadOnlyList<MonitorLayoutViewModel>>(monitors =>
                {
                    if (outcome == MonitorSettingsSaveOutcome.Saved)
                    {
                        foreach (var monitor in monitors) { monitor.Configuration.MarkAsSaved(); }
                    }

                    return new MonitorSettingsSaveResult(outcome, []);
                });
        }

        /// <summary>
        /// Makes the question asked before a reload give an answer.
        /// </summary>
        /// <param name="proceed">Whether to go ahead with the reload.</param>
        private void SetupReloadAnswer(bool proceed)
        {
            _unsavedSettingsServiceMock
                .Setup(x => x.ConfirmAsync(UnsavedChangesReason.Reload))
                .ReturnsAsync(proceed);
        }

        /// <summary>
        /// Wraps the supplied monitors in the collection type a workspace build returns.
        /// </summary>
        /// <param name="monitors">The monitors to wrap.</param>
        /// <returns>A new collection holding the supplied monitors.</returns>
        private static ObservableCollection<MonitorLayoutViewModel> Collect(params MonitorLayoutViewModel[] monitors)
        {
            return new ObservableCollection<MonitorLayoutViewModel>(monitors);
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
