using OLED_Sleeper.Features.MonitorInformation.Helpers;
using OLED_Sleeper.Features.MonitorInformation.Models;

namespace OLED_Sleeper.Tests.Features.MonitorInformation.Helpers
{
    public class MonitorIdentityResolverTests
    {
        private const long GraphicsCard = 100;
        private const long VirtualAdapter = 200;

        private const string Display1 = @"\\.\DISPLAY1";
        private const string Display30 = @"\\.\DISPLAY30";
        private const string Display31 = @"\\.\DISPLAY31";

        private static readonly SurfacePanel Panel = new("MON-PANEL", @"\\?\DISPLAY#GSM5C7C#5&1f24f7c7&0&UID4353#{0}");
        private static readonly SurfacePanel Virtual256 = new("MON-256", @"\\?\DISPLAY#MTT1337#1&15ecd195&4&UID256#{0}");
        private static readonly SurfacePanel Virtual257 = new("MON-257", @"\\?\DISPLAY#MTT1337#1&15ecd195&4&UID257#{0}");

        [Fact]
        public void Resolve_WhenEverySurfaceHasOnePanel_NumbersThemTheWayWindowsDoes()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Panel), Surface(Display30, Virtual257), Surface(Display31, Virtual256)],
                [
                    Active(GraphicsCard, 4353, Panel, Display1),
                    Active(VirtualAdapter, 257, Virtual257, Display30),
                    Active(VirtualAdapter, 256, Virtual256, Display31)
                ]);

            // Assert
            Assert.Equal(3, identities.Count);
            Assert.Equal(new MonitorIdentity("MON-PANEL", 1, string.Empty), identities[Display1]);
            Assert.Equal(new MonitorIdentity("MON-257", 3, string.Empty), identities[Display30]);
            Assert.Equal(new MonitorIdentity("MON-256", 2, string.Empty), identities[Display31]);
        }

        [Fact]
        public void Resolve_WhenAnotherPanelIsTurnedOff_CountsItInTheNumbering()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Panel), Surface(Display30, Virtual257)],
                [
                    Active(GraphicsCard, 4353, Panel, Display1),
                    Active(VirtualAdapter, 257, Virtual257, Display30),
                    TurnedOff(VirtualAdapter, 256, Virtual256)
                ]);

            // Assert
            Assert.Equal(new MonitorIdentity("MON-257", 3, string.Empty), identities[Display30]);
        }

        [Fact]
        public void Resolve_WhenPanelsOnDifferentAdaptersShareASurface_ChoosesThePanelItsOwnPathDrives()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Virtual256, Panel)],
                [
                    Active(GraphicsCard, 4353, Panel, Display1),
                    Active(VirtualAdapter, 256, Virtual256, Display30)
                ]);

            // Assert
            Assert.Equal(new MonitorIdentity("MON-PANEL", 1, "1|2"), identities[Display1]);
        }

        [Fact]
        public void Resolve_WhenSeveralPathsDriveOneSurface_ChoosesTheLowestNumberedPanel()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Panel), Surface(Display30, Virtual257, Virtual256)],
                [
                    Active(GraphicsCard, 4353, Panel, Display1),
                    Active(VirtualAdapter, 257, Virtual257, Display30),
                    Active(VirtualAdapter, 218104065, Virtual256, Display30)
                ]);

            // Assert
            Assert.Equal(new MonitorIdentity("MON-256", 2, "2|3"), identities[Display30]);
        }

        [Fact]
        public void Resolve_WhenASecondPanelIsListedButTurnedOff_DoesNotLabelTheSurfaceAsDuplicated()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display30, Virtual256, Virtual257)],
                [
                    Active(VirtualAdapter, 257, Virtual257, Display30),
                    TurnedOff(VirtualAdapter, 256, Virtual256)
                ]);

            // Assert
            Assert.Equal(new MonitorIdentity("MON-257", 2, string.Empty), identities[Display30]);
        }

        [Fact]
        public void Resolve_WhenNoHardwareIdResolved_StillNumbersTheSurface()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Panel with { HardwareId = string.Empty }), Surface(Display30)],
                [
                    Active(GraphicsCard, 4353, Panel, Display1),
                    Active(VirtualAdapter, 256, Virtual256, Display30)
                ]);

            // Assert
            Assert.Equal(new MonitorIdentity(string.Empty, 1, string.Empty), identities[Display1]);
            Assert.Equal(new MonitorIdentity(string.Empty, 2, string.Empty), identities[Display30]);
        }

        [Fact]
        public void Resolve_WhenTheOwningPanelHasNoHardwareId_FallsBackToTheFirstPanel()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Virtual256, Panel with { HardwareId = string.Empty })],
                [Active(GraphicsCard, 4353, Panel, Display1)]);

            // Assert
            Assert.Equal("MON-256", identities[Display1].HardwareId);
        }

        [Fact]
        public void Resolve_WhenThePanelDevicePathWasNotRead_StillNumbersTheSurface()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Panel with { DevicePath = string.Empty })],
                [Active(GraphicsCard, 4353, Panel, Display1)]);

            // Assert
            Assert.Equal(new MonitorIdentity("MON-PANEL", 1, string.Empty), identities[Display1]);
        }

        [Fact]
        public void Resolve_WhenTheDisplayConfigurationWasNotRead_IdentifiesTheFirstPanelWithoutANumber()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Panel), Surface(Display30, Virtual256, Virtual257)], []);

            // Assert
            Assert.Equal(new MonitorIdentity("MON-PANEL", null, string.Empty), identities[Display1]);
            Assert.Equal(new MonitorIdentity("MON-256", null, string.Empty), identities[Display30]);
        }

        [Fact]
        public void Resolve_WhenAnActivePathHasNoDevicePath_LeavesItsSurfaceWithoutANumber()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [Surface(Display1, Panel)],
                [Active(GraphicsCard, 4353, Panel with { DevicePath = string.Empty }, Display1)]);

            // Assert
            Assert.Equal(new MonitorIdentity("MON-PANEL", null, string.Empty), identities[Display1]);
        }

        [Fact]
        public void Resolve_WhenNamesDifferOnlyInCase_MatchesThem()
        {
            // Act
            var identities = MonitorIdentityResolver.Resolve(
                [
                    Surface(
                        Display1,
                        Virtual256 with { DevicePath = Virtual256.DevicePath.ToUpperInvariant() },
                        Panel with { DevicePath = Panel.DevicePath.ToUpperInvariant() })
                ],
                [
                    Active(GraphicsCard, 4353, Panel, Display1.ToLowerInvariant()),
                    Active(VirtualAdapter, 256, Virtual256, Display30)
                ]);

            // Assert
            Assert.Equal(new MonitorIdentity("MON-PANEL", 1, "1|2"), identities[Display1.ToLowerInvariant()]);
        }

        private static DesktopSurface Surface(string deviceName, params SurfacePanel[] panels) => new(deviceName, panels);

        private static DisplayPath Active(long adapterId, uint targetId, SurfacePanel panel, string deviceName) =>
            new(adapterId, targetId, panel.DevicePath, deviceName, IsActive: true);

        private static DisplayPath TurnedOff(long adapterId, uint targetId, SurfacePanel panel) =>
            new(adapterId, targetId, panel.DevicePath, string.Empty, IsActive: false);
    }
}
