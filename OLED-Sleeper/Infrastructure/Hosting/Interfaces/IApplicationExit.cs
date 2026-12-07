namespace OLED_Sleeper.Infrastructure.Hosting.Interfaces
{
    /// <summary>
    /// Defines the contract for exiting the application at the user's request.
    /// </summary>
    public interface IApplicationExit
    {
        /// <summary>
        /// Asks the application to exit. Returns before it does, and the user can still cancel over unsaved settings.
        /// </summary>
        void RequestExit();
    }
}
