using Moq;
using OLED_Sleeper.Infrastructure.Runtime.Interfaces;
using OLED_Sleeper.UI.Localization;
using OLED_Sleeper.UI.Resources;
using OLED_Sleeper.UI.Services.Interfaces;
using OLED_Sleeper.UI.ViewModels;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace OLED_Sleeper.Tests.UI.Localization
{
    [Collection(TestLanguage.Collection)]
    public class LocalizedTextTests : IDisposable
    {
        private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-Hans");

        private readonly LocalizedText _text = new();

        private static string? ChineseTitle => Strings.ResourceManager.GetString(nameof(Strings.MainWindow_Title), Chinese);

        public void Dispose() => TestLanguage.Reset();

        [Fact]
        public void SetLanguage_WhenCalled_NotifiesAfterTheLanguageHasChanged()
        {
            // Arrange
            var notifications = new List<(string? Property, CultureInfo? Language)>();
            _text.PropertyChanged += (_, e) => notifications.Add((e.PropertyName, Strings.Culture));

            // Act
            _text.SetLanguage(Chinese);

            // Assert
            Assert.Equal([(Binding.IndexerName, Chinese), (nameof(LocalizedText.Language), Chinese)], notifications);
        }

        [Fact]
        public void SetLanguage_WhenCalled_ChangesTheTextAndTheLanguage()
        {
            // Act
            _text.SetLanguage(Chinese);

            // Assert
            Assert.Equal(ChineseTitle, _text[nameof(Strings.MainWindow_Title)]);
            Assert.Equal("zh-hans", _text.Language.IetfLanguageTag);
        }

        [Fact]
        public void Indexer_WhenKeyIsUnknown_ReturnsTheKey()
        {
            // Act
            var text = _text["No_SuchKey"];

            // Assert
            Assert.Equal("No_SuchKey", text);
        }

        [StaFact]
        public void SetLanguage_WhenAParentBindsLanguage_UpdatesViewModelText()
        {
            // Arrange
            var title = new TextBlock { DataContext = CreateMainViewModel() };
            title.SetBinding(TextBlock.TextProperty, new Binding(nameof(MainViewModel.WindowTitle)));

            var panel = new StackPanel { Children = { title } };
            panel.SetBinding(FrameworkElement.LanguageProperty, new Binding(nameof(LocalizedText.Language)) { Source = _text });

            var before = title.Text;

            // Act
            _text.SetLanguage(Chinese);

            // Assert
            Assert.Equal("OLED Sleeper Settings", before);
            Assert.Equal(ChineseTitle, title.Text);
        }

        private static MainViewModel CreateMainViewModel()
        {
            var dialogHost = new DialogHostViewModel(Mock.Of<IMainWindowActivator>());

            return new MainViewModel(
                Mock.Of<IWorkspaceService>(),
                Mock.Of<IMonitorLayoutService>(),
                Mock.Of<IUnsavedSettingsService>(),
                Mock.Of<IDispatcher>(),
                new SettingsEditorViewModel(Mock.Of<IMonitorSettingsSaveService>(), dialogHost),
                dialogHost);
        }
    }
}
