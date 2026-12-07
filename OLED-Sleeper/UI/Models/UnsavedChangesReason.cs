namespace OLED_Sleeper.UI.Models
{
    /// <summary>
    /// The action that would lose unsaved changes.
    /// </summary>
    public enum UnsavedChangesReason
    {
        /// <summary>
        /// The settings window is about to be hidden.
        /// </summary>
        Hide,

        /// <summary>
        /// The application is about to exit.
        /// </summary>
        Exit,

        /// <summary>
        /// The monitors are about to be reloaded.
        /// </summary>
        Reload
    }
}
