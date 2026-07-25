using SkylanderTools.Common.Portal.Protocol;

using Xunit;

namespace SkylanderTools.Common.Portal.Test.Unit;

public class PortalSlotResolverTests
{
    [Fact]
    public void Resolve_NoPresence_ReturnsNull()
        // Act & Assert
        => Assert.Null(PortalSlotResolver.Resolve(0x00));

    // Per RPCS3's 2-bit-per-slot presence word (low byte = slots 0-3): value 1 = present.
    [Theory]
    [InlineData(0x01, 0)]
    [InlineData(0x04, 1)]
    [InlineData(0x10, 2)]
    [InlineData(0x40, 3)]
    public void Resolve_PresentSlot_ReturnsExpectedSlot(byte presenceMask, int expectedSlot)
        // Act & Assert
        => Assert.Equal(expectedSlot, PortalSlotResolver.Resolve(presenceMask));

    // 3 = "just added" (transient); its low bit is set so it counts as present, same as the steady value.
    [Theory]
    [InlineData(0x03, 0)]
    [InlineData(0x0C, 1)]
    public void Resolve_JustAddedTransient_ResolvesToPresentSlot(byte presenceMask, int expectedSlot)
        // Act & Assert
        => Assert.Equal(expectedSlot, PortalSlotResolver.Resolve(presenceMask));

    // 2 = "just removed" (transient). Low bit clear -> not present.
    [Fact]
    public void Resolve_JustRemovedTransient_ReturnsNull()
        // Act & Assert
        => Assert.Null(PortalSlotResolver.Resolve(0x02));

    [Fact]
    public void Resolve_MultipleSlotsPresent_ReturnsLowest()
    {
        // Arrange
        var combined = (byte)(0x01 | 0x04); // slots 0 and 1 both present

        // Act & Assert
        Assert.Equal(0, PortalSlotResolver.Resolve(combined));
    }
}
