using OLED_Sleeper.Features.MonitorInformation.Helpers;
using OLED_Sleeper.Features.MonitorInformation.Models;

namespace OLED_Sleeper.Tests.Features.MonitorInformation.Helpers
{
    public class DisplayNumberingTests
    {
        private const long GraphicsCard = 56932;
        private const long VirtualAdapter = 25199170;
        private const long OlderVirtualAdapter = 24611421;

        private const string Panel = @"\\?\DISPLAY#GSM5C7C#5&1f24f7c7&0&UID4353#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
        private const string Virtual256 = @"\\?\DISPLAY#MTT1337#1&15ecd195&4&UID256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
        private const string Virtual257 = @"\\?\DISPLAY#MTT1337#1&15ecd195&4&UID257#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
        private const string Virtual258 = @"\\?\DISPLAY#MTT1337#1&15ecd195&4&UID258#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
        private const string OlderVirtual256 = @"\\?\DISPLAY#MTT1337#1&33320f0&1&UID256#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

        [Fact]
        public void Assign_WhenDeviceNamesAreHighOrOutOfOrder_NumbersByConnector()
        {
            // Act
            var numbers = DisplayNumbering.Assign(
            [
                Active(GraphicsCard, 4353, Panel, 1),
                Active(VirtualAdapter, 256, Virtual256, 50),
                Active(VirtualAdapter, 257, Virtual257, 52),
                Active(VirtualAdapter, 258, Virtual258, 51)
            ]);

            // Assert
            AssertNumbers(numbers, (Panel, 1), (Virtual256, 2), (Virtual257, 3), (Virtual258, 4));
        }

        [Fact]
        public void Assign_WhenPanelIsTurnedOff_KeepsItsNumber()
        {
            // Act
            var numbers = DisplayNumbering.Assign(
            [
                Active(GraphicsCard, 4353, Panel, 1),
                Active(VirtualAdapter, 256, Virtual256, 50),
                Active(VirtualAdapter, 258, Virtual258, 51),
                TurnedOff(VirtualAdapter, 257, Virtual257)
            ]);

            // Assert
            AssertNumbers(numbers, (Panel, 1), (Virtual256, 2), (Virtual257, 3), (Virtual258, 4));
        }

        [Fact]
        public void Assign_WhenDuplicatedPanelHasChangedTargetId_NumbersByConnector()
        {
            // Act
            var numbers = DisplayNumbering.Assign(
            [
                Active(GraphicsCard, 4353, Panel, 1),
                Active(VirtualAdapter, 256, Virtual256, 50),
                Active(VirtualAdapter, 218104065, Virtual257, 50),
                Active(VirtualAdapter, 258, Virtual258, 51)
            ]);

            // Assert
            AssertNumbers(numbers, (Panel, 1), (Virtual256, 2), (Virtual257, 3), (Virtual258, 4));
        }

        [Fact]
        public void Assign_WhenAdaptersAreListedOutOfOrder_NumbersTheLowestAdapterIdFirst()
        {
            // Act
            var numbers = DisplayNumbering.Assign(
            [
                Active(GraphicsCard, 4353, Panel, 1),
                Active(VirtualAdapter, 256, Virtual256, 30),
                Active(VirtualAdapter, 257, Virtual257, 31),
                Active(VirtualAdapter, 258, Virtual258, 32),
                Active(OlderVirtualAdapter, 256, OlderVirtual256, 29)
            ]);

            // Assert
            AssertNumbers(
                numbers, (Panel, 1), (OlderVirtual256, 2), (Virtual256, 3), (Virtual257, 4), (Virtual258, 5));
        }

        [Fact]
        public void Assign_WhenConnectorIdsDifferInLength_ComparesThemAsNumbers()
        {
            // Arrange
            const string first = @"\\?\DISPLAY#ABC0001#1&0&0&UID512#{0}";
            const string second = @"\\?\DISPLAY#ABC0001#1&0&0&UID4352#{0}";

            // Act
            var numbers = DisplayNumbering.Assign(
                [Active(GraphicsCard, 4352, second, 2), Active(GraphicsCard, 512, first, 1)]);

            // Assert
            AssertNumbers(numbers, (first, 1), (second, 2));
        }

        [Fact]
        public void Assign_WhenDevicePathHoldsNoConnectorId_NumbersByTargetId()
        {
            // Act
            var numbers = DisplayNumbering.Assign(
                [Active(GraphicsCard, 2, "second", 2), Active(GraphicsCard, 1, "first", 1)]);

            // Assert
            AssertNumbers(numbers, ("first", 1), ("second", 2));
        }

        [Fact]
        public void Assign_WhenPanelIsListedTwice_NumbersItOnce()
        {
            // Act
            var numbers = DisplayNumbering.Assign(
            [
                Active(GraphicsCard, 4353, Panel, 1),
                TurnedOff(GraphicsCard, 4353, Panel.ToUpperInvariant()),
                Active(VirtualAdapter, 256, Virtual256, 50)
            ]);

            // Assert
            AssertNumbers(numbers, (Panel, 1), (Virtual256, 2));
        }

        [Fact]
        public void Assign_WhenDevicePathIsEmpty_SkipsThePath()
        {
            // Act
            var numbers = DisplayNumbering.Assign(
                [Active(GraphicsCard, 4352, string.Empty, 1), Active(GraphicsCard, 4353, Panel, 2)]);

            // Assert
            AssertNumbers(numbers, (Panel, 1));
        }

        [Fact]
        public void Assign_WhenThereAreNoPaths_ReturnsNoNumbers()
        {
            // Act
            var numbers = DisplayNumbering.Assign([]);

            // Assert
            Assert.Empty(numbers);
        }

        private static DisplayPath Active(long adapterId, uint targetId, string devicePath, int deviceNumber) =>
            new(adapterId, targetId, devicePath, $@"\\.\DISPLAY{deviceNumber}", IsActive: true);

        private static DisplayPath TurnedOff(long adapterId, uint targetId, string devicePath) =>
            new(adapterId, targetId, devicePath, string.Empty, IsActive: false);

        private static void AssertNumbers(
            Dictionary<string, int> numbers, params (string DevicePath, int Number)[] expected)
        {
            Assert.Equal(expected.Length, numbers.Count);
            Assert.All(expected, entry => Assert.Equal(entry.Number, numbers[entry.DevicePath]));
        }
    }
}
