using OLED_Sleeper.UI.Models;
using OLED_Sleeper.UI.Services.Interfaces;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace OLED_Sleeper.UI.ViewModels
{
    /// <summary>
    /// ViewModel for the monitor settings being edited: the loaded monitors, the one selected, and their unsaved changes.
    /// </summary>
    public class SettingsEditorViewModel(
        IMonitorSettingsSaveService saveService,
        IDialogService dialogService) : ViewModelBase, IUnsavedSettings
    {
        private MonitorLayoutViewModel? _selectedMonitor;

        private bool _isDirty;

        /// <summary>
        /// Gets the loaded monitors.
        /// </summary>
        public ObservableCollection<MonitorLayoutViewModel> Monitors { get; } = [];

        /// <summary>
        /// Gets or sets the monitor whose settings are shown. Null when none is.
        /// </summary>
        public MonitorLayoutViewModel? SelectedMonitor
        {
            get => _selectedMonitor;
            set
            {
                if (_selectedMonitor != null) { _selectedMonitor.IsSelected = false; }
                _selectedMonitor = value;
                if (_selectedMonitor != null) { _selectedMonitor.IsSelected = true; }
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Gets a value indicating whether any monitor has unsaved changes.
        /// </summary>
        public bool IsDirty
        {
            get => _isDirty;
            private set
            {
                if (_isDirty == value) return;
                _isDirty = value;
                OnPropertyChanged();
            }
        }

        /// <inheritdoc />
        public IReadOnlyList<MonitorLayoutViewModel> ChangedMonitors => Monitors.Where(m => m.IsDirty).ToList();

        /// <summary>
        /// Replaces the loaded monitors, dropping unsaved changes and the selection. An open dialog is cancelled,
        /// since it is about the monitors being replaced.
        /// </summary>
        /// <param name="monitors">The monitors to load.</param>
        public void ReplaceMonitors(IEnumerable<MonitorLayoutViewModel> monitors)
        {
            dialogService.Dialog?.Cancel();

            foreach (var monitor in Monitors)
            {
                monitor.PropertyChanged -= OnMonitorPropertyChanged;
            }

            Monitors.Clear();
            foreach (var monitor in monitors)
            {
                monitor.PropertyChanged += OnMonitorPropertyChanged;
                Monitors.Add(monitor);
            }

            SelectedMonitor = null;
            UpdateDirtyState();
        }

        /// <inheritdoc />
        public async Task<bool> TrySaveChangesAsync()
        {
            var result = saveService.Save(Monitors);
            if (result.Outcome == MonitorSettingsSaveOutcome.Saved) return true;

            var monitor = await dialogService.ShowAsync(new SaveErrorViewModel(result.InvalidMonitors));
            if (monitor != null) { SelectedMonitor = monitor; }

            return false;
        }

        /// <inheritdoc />
        public void DiscardChanges()
        {
            foreach (var monitor in Monitors)
            {
                monitor.Configuration.Revert();
            }
        }

        /// <summary>
        /// Re-evaluates the overall dirty state whenever one monitor's changes.
        /// </summary>
        private void OnMonitorPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(MonitorLayoutViewModel.IsDirty))
            {
                UpdateDirtyState();
            }
        }

        /// <summary>
        /// Updates <see cref="IsDirty"/> from the loaded monitors.
        /// </summary>
        private void UpdateDirtyState() => IsDirty = Monitors.Any(m => m.IsDirty);
    }
}
