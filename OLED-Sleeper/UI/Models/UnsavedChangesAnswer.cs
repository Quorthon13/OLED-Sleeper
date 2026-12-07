namespace OLED_Sleeper.UI.Models
{
    /// <summary>
    /// What the user chose to do with unsaved changes.
    /// </summary>
    public enum UnsavedChangesAnswer
    {
        /// <summary>
        /// Save the changes and go ahead.
        /// </summary>
        Save,

        /// <summary>
        /// Discard the changes and go ahead.
        /// </summary>
        Discard,

        /// <summary>
        /// Keep the changes unsaved and do not go ahead.
        /// </summary>
        Cancel
    }
}
