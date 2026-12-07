namespace OLED_Sleeper.UI.Models
{
    /// <summary>
    /// The language choice stored in <c>language.json</c>.
    /// </summary>
    public class LanguagePreference
    {
        /// <summary>
        /// Gets or sets the culture name of the chosen language, such as <c>en</c>. Null follows Windows.
        /// </summary>
        public string? Language { get; set; }
    }
}
