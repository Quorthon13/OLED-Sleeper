namespace OLED_Sleeper.UI.Models
{
    /// <summary>
    /// How an attempt to save the monitor settings ended.
    /// </summary>
    public enum MonitorSettingsSaveOutcome
    {
        /// <summary>
        /// The settings were written.
        /// </summary>
        Saved,

        /// <summary>
        /// At least one monitor is invalid. Nothing was written.
        /// </summary>
        Invalid,

        /// <summary>
        /// The settings are valid, but the file could not be written.
        /// </summary>
        WriteFailed
    }
}
