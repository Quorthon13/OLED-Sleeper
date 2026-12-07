namespace OLED_Sleeper.Infrastructure.Runtime.Interfaces
{
    /// <summary>
    /// Controls whether the application starts with Windows.
    /// </summary>
    public interface IStartupRegistration
    {
        /// <summary>
        /// Gets whether the application is set to run at startup. Read again on every call, and <c>false</c> when it
        /// cannot be read.
        /// </summary>
        bool IsEnabled { get; }

        /// <summary>
        /// Sets whether the application runs at startup. Failures are logged; nothing is thrown to the caller.
        /// </summary>
        /// <param name="enable"><c>true</c> to run at startup; otherwise, <c>false</c>.</param>
        /// <returns><c>true</c> when the setting was changed; otherwise, <c>false</c>.</returns>
        bool TrySetEnabled(bool enable);
    }
}
