using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class HeroicChallengesTests
{
    [Fact]
    public void RoundTrip_PreservesLowThirtyTwoBits()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HeroicChallenges = 0xDEADBEEFu;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(0xDEADBEEFu, roundTripped.HeroicChallenges);
    }

    [Fact]
    public void RoundTrip_PreservesBitsAboveThirtyOne()
    {
        // Arrange: bit 45 lives in the previously-unread type4Base+0x12..+0x14 range.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HeroicChallenges = 1UL << 45;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(1UL << 45, roundTripped.HeroicChallenges);
    }

    [Fact]
    public void RoundTrip_PreservesAllFiftySixBits_HighestBitFiftyFive()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HeroicChallenges = (1UL << 56) - 1; // all 56 valid bits (0-55) set

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((1UL << 56) - 1, roundTripped.HeroicChallenges);
    }

    [Fact]
    public void RoundTrip_PreservesFullGiantsTopByte()
    {
        // Arrange: the Giants heroics uint24 top byte (type4Base+0x14 => bits 48-55) is fully owned by
        // HeroicChallenges - every bit must round-trip, not just the low two.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HeroicChallenges = 0xFFUL << 48;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(0xFFUL << 48, roundTripped.HeroicChallenges);
    }
}
