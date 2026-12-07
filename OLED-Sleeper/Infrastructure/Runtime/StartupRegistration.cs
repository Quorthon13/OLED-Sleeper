using Microsoft.Win32;
using OLED_Sleeper.Infrastructure.Runtime.Interfaces;
using Serilog;
using System.Diagnostics.CodeAnalysis;

namespace OLED_Sleeper.Infrastructure.Runtime
{
    /// <summary>
    /// Manages the application's startup behavior through the current user's Run key in the Windows registry.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public class StartupRegistration : IStartupRegistration
    {
        private const string AppName = "OLED Sleeper";
        private const string RunKeyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

        /// <inheritdoc />
        public bool IsEnabled
        {
            get
            {
                try
                {
                    using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false);
                    return key?.GetValue(AppName) != null;
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to read the startup registry key.");
                    return false;
                }
            }
        }

        /// <inheritdoc />
        public bool TrySetEnabled(bool enable)
        {
            try
            {
                using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath);

                if (enable)
                {
                    key.SetValue(AppName, $"\"{GetExecutablePath()}\" -h");
                }
                else
                {
                    key.DeleteValue(AppName, false);
                }

                return true;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to change the startup registry key.");
                return false;
            }
        }

        /// <summary>
        /// Gets the path of the running executable.
        /// </summary>
        /// <returns>The path.</returns>
        /// <exception cref="InvalidOperationException">Windows did not report the path.</exception>
        private static string GetExecutablePath() =>
            Environment.ProcessPath ?? throw new InvalidOperationException("The path of the executable is not known.");
    }
}
