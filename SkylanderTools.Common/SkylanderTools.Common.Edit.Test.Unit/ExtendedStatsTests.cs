using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Crypto;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class ExtendedStatsTests
{
    [Fact]
    public void RoundTrip_PreservesAllExtendedStatFields()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.PlatformFlags2011 = 0b0000_1011;
        file.PlatformFlags2013 = 0b0100_0110;
        file.OwnerId = 0x0123456789ABCDEF;
        file.Trinket = 0x2A;
        file.WowPowPurchased = true;
        file.AlternatePathUpgrades = 0b101;
        file.AccoladeRankGiants = 2;
        file.AccoladeRankSwapForce = 3;
        file.BattlegroundsFlags = 0x0ABCDEF0;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(0b0000_1011, roundTripped.PlatformFlags2011);
        Assert.Equal(0b0100_0110, roundTripped.PlatformFlags2013);
        Assert.Equal(0x0123456789ABCDEFul, roundTripped.OwnerId);
        Assert.Equal(0x2A, roundTripped.Trinket);
        Assert.True(roundTripped.WowPowPurchased);
        Assert.Equal(0b101, roundTripped.AlternatePathUpgrades);
        Assert.Equal(2, roundTripped.AccoladeRankGiants);
        Assert.Equal(3, roundTripped.AccoladeRankSwapForce);
        Assert.Equal(0x0ABCDEF0u, roundTripped.BattlegroundsFlags);
    }

    [Fact]
    public void WriteExtendedStats_PreservesElementCollectionBitsInFlags2()
    {
        // Arrange: Flags2 bits 6-8 (element collection count 2) and 11-12 (count 3) aren't modeled and
        // must survive a write untouched.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.WowPowPurchased = true;

        // Act: stamp the unmodeled element-collection bits into the plaintext, then round-trip through a save.
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
            data[SkyFileTestHelper.Flags2LowByteOffset + 1] |= 0b0001_1001); // Flags2 bits 8,11,12
        var reloaded = (SkylanderFile)serializer.Deserialize(mutated);
        var resaved = serializer.Serialize(reloaded, SkyFileFormat.NFC);
        SkyFileCrypto.Decrypt(resaved);

        // Assert: the high-byte element-collection bits are still present after a full save cycle.
        Assert.Equal(0b0001_1001, resaved[SkyFileTestHelper.Flags2LowByteOffset + 1] & 0b0001_1001);
    }
}
