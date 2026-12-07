using OLED_Sleeper.Infrastructure.Runtime.Interfaces;
using OLED_Sleeper.UI.Commands;
using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Resources;
using OLED_Sleeper.UI.Services.Interfaces;
using Serilog;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;

namespace OLED_Sleeper.UI.ViewModels
{
    /// <summary>
    /// The main ViewModel for the application's main window.
    /// It orchestrates the various services and manages the overall state of the UI.
    /// </summary>
    public class MainViewModel : ViewModelBase
    {
        #region Private Fields

        /// <summary>
        /// Loads the monitors and their saved settings.
        /// </summary>
        private readonly IWorkspaceService _workspaceService;

        /// <summary>
        /// Positions the monitors in the layout view.
        /// </summary>
        private readonly IMonitorLayoutService _layoutService;

        /// <summary>
        /// Asks before unsaved changes are lost.
        /// </summary>
        private readonly IUnsavedSettingsService _unsavedSettingsService;

        /// <summary>
        /// Runs actions on the UI thread.
        /// </summary>
        private readonly IDispatcher _dispatcher;

        /// <summary>
        /// The width of the container used for monitor layout calculations.
        /// </summary>
        private double _containerWidth;

        /// <summary>
        /// The height of the container used for monitor layout calculations.
        /// </summary>
        private double _containerHeight;

        /// <summary>
        /// Indicates whether the save button is confirming a save that has just finished.
        /// </summary>
        private bool _isConfirmingSave;

        /// <summary>
        /// Indicates whether the workspace is currently loading.
        /// </summary>
        private bool _isLoading;

        /// <summary>
        /// Incremented for every workspace build. A build whose number is no longer current has been
        /// superseded and its result is discarded.
        /// </summary>
        private int _buildGeneration;

        #endregion Private Fields

        #region Public Properties

        /// <summary>
        /// Gets the monitor settings being edited.
        /// </summary>
        public SettingsEditorViewModel Editor { get; }

        /// <summary>
        /// Gets the host of the dialogs shown over the window.
        /// </summary>
        public DialogHostViewModel DialogHost { get; }

        /// <summary>
        /// Gets the text for the main window's title bar. Includes a '*' when changes are unsaved.
        /// </summary>
        public string WindowTitle => Strings.MainWindow_Title + (Editor.IsDirty ? "*" : "");

        /// <summary>
        /// Gets a value indicating whether the save button is confirming a save that has just finished.
        /// </summary>
        public bool IsConfirmingSave
        {
            get => _isConfirmingSave;
            private set
            {
                if (_isConfirmingSave == value) return;
                _isConfirmingSave = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SaveButtonText));
            }
        }

        /// <summary>
        /// Gets the text for the save button (e.g., "Save Settings" or "Saved!").
        /// </summary>
        public string SaveButtonText => IsConfirmingSave ? Strings.MainWindow_Saved : Strings.MainWindow_SaveSettings;

        /// <summary>
        /// Gets or sets a value indicating whether the workspace is currently loading.
        /// </summary>
        public bool IsLoading
        {
            get => _isLoading;
            set { _isLoading = value; OnPropertyChanged(); }
        }

        #endregion Public Properties

        #region Commands

        /// <summary>
        /// Command to refresh the list of monitors from the system and update the UI. Asks first when that would lose
        /// unsaved changes.
        /// </summary>
        public ICommand ReloadMonitorsCommand { get; }

        /// <summary>
        /// Command to select a specific monitor from the layout view.
        /// </summary>
        public ICommand SelectMonitorCommand { get; }

        /// <summary>
        /// Command to validate and save all current monitor settings.
        /// </summary>
        public ICommand SaveSettingsCommand { get; }

        /// <summary>
        /// Command to return every monitor to its saved settings.
        /// </summary>
        public ICommand DiscardChangesCommand { get; }

        #endregion Commands

        #region Constructor

        public MainViewModel(
            IWorkspaceService workspaceService,
            IMonitorLayoutService layoutService,
            IUnsavedSettingsService unsavedSettingsService,
            IDispatcher dispatcher,
            SettingsEditorViewModel editor,
            DialogHostViewModel dialogHost)
        {
            _workspaceService = workspaceService;
            _layoutService = layoutService;
            _unsavedSettingsService = unsavedSettingsService;
            _dispatcher = dispatcher;
            Editor = editor;
            DialogHost = dialogHost;

            Editor.PropertyChanged += OnEditorPropertyChanged;

            SelectMonitorCommand = new RelayCommand(ExecuteSelectMonitor);
            ReloadMonitorsCommand = new AsyncRelayCommand(ExecuteReloadMonitors);
            SaveSettingsCommand = new AsyncRelayCommand(ExecuteSaveSettings, () => Editor.IsDirty);
            DiscardChangesCommand = new RelayCommand(Editor.DiscardChanges, () => Editor.IsDirty);
        }

        #endregion Constructor

        #region Public Methods (for View Interaction)

        /// <summary>
        /// Loads every monitor from the last scan of the display set, dropping unsaved changes and the selection.
        /// </summary>
        public void LoadMonitors()
        {
            LoadWorkspace(_workspaceService.BuildWorkspaceAsync);
        }

        /// <summary>
        /// Repositions the loaded monitors for a new container size. A size that is not positive is ignored.
        /// </summary>
        /// <param name="width">The new width of the container.</param>
        /// <param name="height">The new height of the container.</param>
        public void RecalculateLayout(double width, double height)
        {
            if (width <= 0 || height <= 0) return;
            _containerWidth = width;
            _containerHeight = height;

            ArrangeMonitors();
        }

        #endregion Public Methods (for View Interaction)

        #region Command Handlers

        /// <summary>
        /// Handles the selection of a monitor from the UI.
        /// </summary>
        /// <param name="parameter">The monitor to select.</param>
        private void ExecuteSelectMonitor(object? parameter)
        {
            if (parameter is MonitorLayoutViewModel monitor) { Editor.SelectedMonitor = monitor; }
        }

        /// <summary>
        /// Re-scans the display set and reloads every monitor, unless the user keeps their unsaved changes.
        /// </summary>
        private async Task ExecuteReloadMonitors()
        {
            if (!await _unsavedSettingsService.ConfirmAsync(UnsavedChangesReason.Reload)) return;

            LoadWorkspace(_workspaceService.RefreshWorkspaceAsync);
        }

        /// <summary>
        /// Saves the monitor settings and confirms it on the save button.
        /// </summary>
        private async Task ExecuteSaveSettings()
        {
            if (!await Editor.TrySaveChangesAsync()) return;

            await ProvideSaveFeedbackAsync();
        }

        #endregion Command Handlers

        #region Private Helper Methods

        /// <summary>
        /// Provides user feedback after saving settings by updating the save button text temporarily.
        /// </summary>
        private async Task ProvideSaveFeedbackAsync()
        {
            IsConfirmingSave = true;
            await Task.Delay(2000);
            IsConfirmingSave = false;
        }

        /// <summary>
        /// Builds the workspace and replaces the monitor list with the result, positioned for the container
        /// size at the time the build finishes. A build superseded by a later one leaves the monitor list
        /// untouched. Failures are logged; nothing is thrown to the caller.
        /// </summary>
        /// <param name="build">Produces the layout view models.</param>
        private async void LoadWorkspace(Func<Task<ObservableCollection<MonitorLayoutViewModel>>> build)
        {
            var generation = ++_buildGeneration;
            IsLoading = true;

            try
            {
                var monitors = await build();
                if (generation != _buildGeneration) return;

                PopulateMonitors(monitors);
                ArrangeMonitors();
                IsLoading = false;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to build the monitor workspace.");
                if (generation == _buildGeneration) { IsLoading = false; }
            }
        }

        /// <summary>
        /// Hands the monitors to the editor on the UI thread.
        /// </summary>
        /// <param name="monitors">The new monitor layout view models.</param>
        private void PopulateMonitors(ObservableCollection<MonitorLayoutViewModel> monitors)
        {
            if (!_dispatcher.IsOnUiThread)
            {
                _dispatcher.Invoke(() => PopulateMonitors(monitors));
                return;
            }

            Editor.ReplaceMonitors(monitors);
        }

        /// <summary>
        /// Positions the loaded monitors for the current container size. Does nothing until a size is known.
        /// </summary>
        private void ArrangeMonitors()
        {
            if (_containerWidth <= 0 || _containerHeight <= 0) return;

            _layoutService.ArrangeMonitors(Editor.Monitors, _containerWidth, _containerHeight);
        }

        /// <summary>
        /// Updates the window title whenever the overall dirty state changes.
        /// </summary>
        private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SettingsEditorViewModel.IsDirty))
            {
                OnPropertyChanged(nameof(WindowTitle));
            }
        }

        #endregion Private Helper Methods
    }
}
