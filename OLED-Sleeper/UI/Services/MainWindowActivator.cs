using OLED_Sleeper.UI.Services.Interfaces;
using System.Diagnostics.CodeAnalysis;
using System.Windows;

namespace OLED_Sleeper.UI.Services
{
    /// <summary>
    /// Brings the <see cref="MainWindow"/> to the front.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public class MainWindowActivator(MainWindow mainWindow) : IMainWindowActivator
    {
        /// <inheritdoc />
        public void BringToFront()
        {
            if (!mainWindow.IsVisible) return;

            if (mainWindow.WindowState == WindowState.Minimized)
            {
                mainWindow.WindowState = WindowState.Normal;
            }

            mainWindow.Activate();
        }
    }
}
