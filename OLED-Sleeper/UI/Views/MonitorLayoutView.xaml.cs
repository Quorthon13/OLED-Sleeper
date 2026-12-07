using OLED_Sleeper.UI.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace OLED_Sleeper.UI.Views
{
    /// <summary>
    /// Interaction logic for MonitorLayoutView.
    /// This UserControl displays the layout of all monitors. It loads them when it comes on screen
    /// and handles resizing events to keep the monitor layout in sync with the available space.
    /// </summary>
    public partial class MonitorLayoutView : UserControl
    {
        public MonitorLayoutView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Handles the IsVisibleChanged event for the UserControl.
        /// Notifies the MainViewModel to load the monitors each time the hidden window is shown.
        /// Minimizing and restoring the window does not raise the event.
        /// </summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The visibility changed event arguments.</param>
        private void UserControl_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel && IsVisible)
            {
                viewModel.LoadMonitors();
            }
        }

        /// <summary>
        /// Handles the SizeChanged event for the UserControl.
        /// Notifies the MainViewModel to recalculate the monitor layout when the control is resized.
        /// </summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The size changed event arguments.</param>
        private void UserControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (DataContext is MainViewModel viewModel && e.NewSize.Height > 0)
            {
                viewModel.RecalculateLayout(e.NewSize.Width, e.NewSize.Height);
            }
        }
    }
}