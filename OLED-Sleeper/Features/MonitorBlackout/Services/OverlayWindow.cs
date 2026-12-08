using OLED_Sleeper.Features.MonitorBlackout.Services.Interfaces;
using OLED_Sleeper.Native;
using System.Diagnostics.CodeAnalysis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace OLED_Sleeper.Features.MonitorBlackout.Services
{
    /// <summary>
    /// A blackout overlay backed by a borderless, topmost, maximized window.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public class OverlayWindow : IOverlayWindow
    {
        /// <summary>
        /// How often the overlay returns itself to the top of the topmost band while it is shown.
        /// </summary>
        private static readonly TimeSpan TopmostReassertInterval = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Runs on the UI thread between <see cref="Show"/> and <see cref="Close"/>. Windows orders
        /// topmost windows among themselves, so the taskbar and other topmost windows sit above the
        /// overlay from the moment they are shown or activated until it re-asserts its z-order.
        /// </summary>
        private readonly DispatcherTimer _topmostTimer;

        /// <summary>
        /// The window over the monitor. Null before <see cref="Show"/> and after <see cref="Close"/>.
        /// </summary>
        private HwndSource? _source;

        public OverlayWindow()
        {
            _topmostTimer = new DispatcherTimer { Interval = TopmostReassertInterval };
            _topmostTimer.Tick += (_, _) => ReassertTopmost();
        }

        /// <inheritdoc />
        public nint Handle => _source?.Handle ?? nint.Zero;

        /// <inheritdoc />
        public void Show(Rect bounds)
        {
            _source = CreateSource(bounds);
            NativeMethods.ShowWindow(_source.Handle, NativeMethods.SW_SHOWNA);
            _topmostTimer.Start();
        }

        /// <inheritdoc />
        public void Close()
        {
            // A running DispatcherTimer is held by the dispatcher, which keeps this overlay alive.
            _topmostTimer.Stop();
            _source?.Dispose();
            _source = null;
        }

        #region Private Helpers

        /// <summary>
        /// Creates the black window, hidden, at its final position.
        /// </summary>
        /// <param name="bounds">The monitor bounds in physical screen coordinates.</param>
        /// <returns>The new window.</returns>
        private static HwndSource CreateSource(Rect bounds)
        {
            var parameters = new HwndSourceParameters(string.Empty)
            {
                // Wallpaper Engine can pause the wallpaper behind a maximized window.
                WindowStyle = NativeMethods.WS_POPUP | NativeMethods.WS_MAXIMIZE,
                ExtendedWindowStyle = NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOPMOST,
                PositionX = (int)bounds.Left,
                PositionY = (int)bounds.Top,
                Width = (int)bounds.Width,
                Height = (int)bounds.Height
            };

            return new HwndSource(parameters)
            {
                RootVisual = new Border { Background = Brushes.Black, Cursor = Cursors.None }
            };
        }

        /// <summary>
        /// Returns the overlay to the top of the topmost band, leaving its position, size and the
        /// active window untouched. Does nothing once the overlay has been closed.
        /// </summary>
        private void ReassertTopmost()
        {
            nint hwnd = Handle;
            if (hwnd == nint.Zero) return;

            NativeMethods.SetWindowPos(
                hwnd,
                NativeMethods.HWND_TOPMOST,
                0, 0, 0, 0,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE);
        }

        #endregion Private Helpers
    }
}
