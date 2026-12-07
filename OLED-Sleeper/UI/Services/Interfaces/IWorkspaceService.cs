using OLED_Sleeper.UI.ViewModels;
using System.Collections.ObjectModel;

namespace OLED_Sleeper.UI.Services.Interfaces
{
    /// <summary>
    /// Provides workspace management functionality, including monitor discovery, settings loading,
    /// and layout ViewModel construction for the main application UI.
    /// </summary>
    public interface IWorkspaceService
    {
        /// <summary>
        /// Builds the workspace by discovering monitors, loading settings, and constructing layout view models.
        /// </summary>
        /// <returns>The layout view models for the monitors that were found, not yet positioned.</returns>
        Task<ObservableCollection<MonitorLayoutViewModel>> BuildWorkspaceAsync();

        /// <summary>
        /// Performs a full refresh of the workspace by re-scanning the monitor list and then rebuilding the workspace.
        /// </summary>
        /// <returns>The layout view models for the monitors that were found, not yet positioned.</returns>
        Task<ObservableCollection<MonitorLayoutViewModel>> RefreshWorkspaceAsync();
    }
}