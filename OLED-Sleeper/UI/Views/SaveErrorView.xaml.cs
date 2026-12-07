using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OLED_Sleeper.UI.Views
{
    /// <summary>
    /// Interaction logic for SaveErrorView.
    /// </summary>
    public partial class SaveErrorView : UserControl
    {
        public SaveErrorView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Handles the Loaded event for the UserControl. Gives the focus to the first monitor, or to the Close button
        /// when there are none.
        /// </summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The event arguments.</param>
        private void UserControl_Loaded(object sender, RoutedEventArgs e) =>
            MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
    }
}
