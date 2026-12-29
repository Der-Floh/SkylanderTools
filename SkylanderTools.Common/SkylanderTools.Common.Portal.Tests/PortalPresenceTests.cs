using SkylanderTools.Common.Portal.Protocol;

using Xunit;

namespace SkylanderTools.Common.Portal.Tests;

public class PortalPresenceTests
{
    [Theory]
    [InlineData(0x0000_0000, new int[0])]
    [InlineData(0x0000_0001, new[] { 0 })]
    [InlineData(0x0000_0040, new[] { 3 })]
    [InlineData(0x0000_0100, new[] { 4 })]
    [InlineData(0x4000_0000, new[] { 15 })]
    [InlineData(0x0000_0105, new[] { 0, 1, 4 })]
    public void Slots_AreThoseWithAFigure(uint bits, int[] expected)
        => Assert.Equal(expected, new PortalPresence(bits).Slots);

    [Theory]
    [InlineData(0b00, false, false)]
    [InlineData(0b01, true, false)]
    [InlineData(0b10, false, false)] // just removed
    [InlineData(0b11, true, true)]
    public void EverySlot_HasTwoBits(uint bits, bool isPresent, bool isJustAdded)
    {
        const int slot = 5;
        var presence = new PortalPresence(bits << (slot * 2));

        Assert.Equal(isPresent, presence.IsPresent(slot));
        Assert.Equal(isJustAdded, presence.IsJustAdded(slot));
        Assert.False(presence.IsPresent(slot - 1));
        Assert.False(presence.IsPresent(slot + 1));
    }

    [Fact]
    public void WithChangesOf_AddsOnlyTheMarks()
        => Assert.Equal(new PortalPresence(0b01_00_11), new PortalPresence(0b01_00_01).WithChangesOf(new PortalPresence(0b01_01_11)));
}
