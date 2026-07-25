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
    public void RoundTrip_PreservesAllFiftyBits_HighestBitFortyNine()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HeroicChallenges = (1UL << 50) - 1; // all 50 valid bits (0-49) set

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((1UL << 50) - 1, roundTripped.HeroicChallenges);
    }

    [Fact]
    public void WriteHeroicChallenges_PreservesUnrelatedHighBitsOfSharedByte()
    {
        // Arrange: type4Base+0x14 bits 2-7 aren't part of HeroicChallenges - must not be clobbered.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HeroicChallenges = 1UL << 48; // sets type4Base+0x14 bit 0

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            // Simulate a pre-existing, unrelated bit pattern in the unused high bits (2-7).
            data[SkyFileTestHelper.HeroicChallengesHighByteOffset] |= 0b1111_1100;
        });
        var roundTripped = (Core.Data.Figures.SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal(1UL << 48, roundTripped.HeroicChallenges);

        // Act: re-serializing must not lose the unrelated high bits that were present on read.
        var reserialized = serializer.Serialize(roundTripped, Core.Data.Figures.SkyFileFormat.NFC);
        SkylanderTools.Common.Edit.Crypto.SkyFileCrypto.Decrypt(reserialized);

        // Assert
        Assert.Equal(0b1111_1101, reserialized[SkyFileTestHelper.HeroicChallengesHighByteOffset]);
    }
}
