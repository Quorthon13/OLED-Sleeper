using System.Windows;
using System.Windows.Controls;

namespace OLED_Sleeper.UI.Views
{
    /// <summary>
    /// Interaction logic for UnsavedChangesPromptView.
    /// </summary>
    public partial class UnsavedChangesPromptView : UserControl
    {
        public UnsavedChangesPromptView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Handles the Loaded event for the UserControl. Gives the focus to the Save button.
        /// </summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void UserControl_Loaded(object sender, RoutedEventArgs e) => SaveButton.Focus();
    }
}
