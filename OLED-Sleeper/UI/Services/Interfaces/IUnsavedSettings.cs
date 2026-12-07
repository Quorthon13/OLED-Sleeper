using OLED_Sleeper.UI.ViewModels;

namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// The monitor settings currently being edited, and what can be done with the edits.
    /// Every member must be called on the UI thread.
    /// </summary>
    public interface IUnsavedSettings
    {
        /// <summary>
        /// The monitors that have changes not written to disk, empty when there are none. A snapshot, not updated
        /// afterwards.
        /// </summary>
        IReadOnlyList<MonitorLayoutViewModel> ChangedMonitors { get; }

        /// <summary>
        /// Validates the current settings and writes them. When that fails, tells the user why in a dialog and waits
        /// for it to close.
        /// </summary>
        /// <returns>Whether the settings were written.</returns>
        Task<bool> TrySaveChangesAsync();

        /// <summary>
        /// Returns every monitor to the values it last had on disk.
        /// </summary>
        void DiscardChanges();
    }
}
