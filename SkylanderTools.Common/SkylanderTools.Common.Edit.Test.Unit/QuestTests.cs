using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Crypto;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class QuestTests
{
    [Fact]
    public void RoundTrip_PreservesAllFourDedicatedCounters_Independently()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.MonsterMasherProgress = 1000; // max /1000, exercises the 9th/10th bits in byte B
        file.BattleChampProgress = 10;      // max /10
        file.ChowHoundProgress = 50;        // max /50
        file.ElementalistProgress = 7500;   // max /7500, exercises byte D fully + top bits of E

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((ushort)1000, roundTripped.MonsterMasherProgress);
        Assert.Equal((byte)10, roundTripped.BattleChampProgress);
        Assert.Equal((byte)50, roundTripped.ChowHoundProgress);
        Assert.Equal((ushort)7500, roundTripped.ElementalistProgress);
    }

    [Fact]
    public void RoundTrip_PreservesBadguyBasherProgress_Independently()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.BadguyBasherProgress = 1000;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((ushort)1000, roundTripped.BadguyBasherProgress);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void RoundTrip_PreservesArenaArtistAndHeroicChallengerCompletion_Independently(bool arenaArtist, bool heroicChallenger)
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.ArenaArtistComplete = arenaArtist;
        file.HeroicChallengerComplete = heroicChallenger;
        file.ChowHoundProgress = 5; // shares byte C's low nibble - must not be clobbered
        file.ElementalistProgress = 100; // shares byte C's top bits - must not be clobbered

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(arenaArtist, roundTripped.ArenaArtistComplete);
        Assert.Equal(heroicChallenger, roundTripped.HeroicChallengerComplete);
        Assert.Equal((byte)5, roundTripped.ChowHoundProgress);
        Assert.Equal((ushort)100, roundTripped.ElementalistProgress);
    }

    [Fact]
    public void WriteQuests_PreservesUnimplementedUniqueQuestSlotBits_InByteE()
    {
        // Arrange: byte E bits 3-7 are the unimplemented per-character quest counter - must not be clobbered.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.ChowHoundProgress = 5;
        file.ElementalistProgress = 100;

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            data[SkyFileTestHelper.QuestByteEOffset] |= 0xF8; // set the five "unique quest" bits
        });
        var roundTripped = (SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal((byte)5, roundTripped.ChowHoundProgress);
        Assert.Equal((ushort)100, roundTripped.ElementalistProgress);

        // Act: re-serializing must preserve those same bits.
        var reserialized = serializer.Serialize(roundTripped, SkyFileFormat.NFC);
        SkyFileCrypto.Decrypt(reserialized);

        // Assert
        Assert.Equal(0xF8, reserialized[SkyFileTestHelper.QuestByteEOffset] & 0xF8);
    }
}
