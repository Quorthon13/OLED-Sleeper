using System.Windows.Data;

namespace OLED_Sleeper.UI.Localization
{
    /// <summary>
    /// Binds a property to localized text: <c>{loc:Text Key}</c> in XAML.
    /// </summary>
    public class TextExtension : Binding
    {
        /// <param name="key">The name of the string resource.</param>
        public TextExtension(string key) : base($"[{key}]")
        {
            Source = LocalizedText.Instance;
            Mode = BindingMode.OneWay;
        }
    }
}
