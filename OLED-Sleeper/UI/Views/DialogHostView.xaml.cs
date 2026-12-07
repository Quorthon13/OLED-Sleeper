using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace OLED_Sleeper.UI.Views
{
    /// <summary>
    /// Interaction logic for DialogHostView.
    /// Returns the focus to where it was when the dialog closes. Each dialog takes the focus itself.
    /// </summary>
    public partial class DialogHostView : UserControl
    {
        /// <summary>
        /// The element that had the focus when the dialog opened. Null when nothing had it.
        /// </summary>
        private IInputElement? _previousFocus;

        public DialogHostView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Handles the IsVisibleChanged event of the backdrop.
        /// </summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="e">The visibility changed event arguments.</param>
        private void Backdrop_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (!Backdrop.IsVisible)
            {
                // A button whose command opened the dialog is enabled again by then, so it can take the focus.
                Dispatcher.BeginInvoke(RestoreFocus, DispatcherPriority.ContextIdle);
            }
            else if (Window.GetWindow(this) is { } window)
            {
                _previousFocus ??= FocusManager.GetFocusedElement(window);
            }
        }

        /// <summary>
        /// Returns the focus to the element that had it. Does nothing when another dialog has opened.
        /// </summary>
        private void RestoreFocus()
        {
            if (Backdrop.IsVisible) return;

            _previousFocus?.Focus();
            _previousFocus = null;
        }
    }
}
