using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class QuestTests
{
    [Fact]
    public void RoundTrip_PreservesTheGiantsCounters_Independently()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.MonsterMasherProgress = 1000;
        file.BattleChampProgress = 10;
        file.ChowHoundProgress = 50;
        file.ElementalistProgress = 7500;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((ushort)1000, roundTripped.MonsterMasherProgress);
        Assert.Equal((byte)10, roundTripped.BattleChampProgress);
        Assert.Equal((byte)50, roundTripped.ChowHoundProgress);
        Assert.Equal((ushort)7500, roundTripped.ElementalistProgress);
    }

    [Fact]
    public void RoundTrip_PreservesTheSwapForceQuests_ApartFromTheGiantsOnes()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.BadguyBasherProgress = 952;
        file.FruitFrontiersmanProgress = 15;
        file.FlawlessChallengerComplete = true;
        file.TrueGladiatorProgress = 10;
        file.TotallyMaxedOutComplete = true;
        file.SwapForceElementalistProgress = 7500;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((ushort)952, roundTripped.BadguyBasherProgress);
        Assert.Equal((byte)15, roundTripped.FruitFrontiersmanProgress);
        Assert.True(roundTripped.FlawlessChallengerComplete);
        Assert.Equal((byte)10, roundTripped.TrueGladiatorProgress);
        Assert.True(roundTripped.TotallyMaxedOutComplete);
        Assert.Equal((ushort)7500, roundTripped.SwapForceElementalistProgress);
        Assert.Equal((byte)0, roundTripped.ChowHoundProgress);
        Assert.Equal((ushort)0, roundTripped.ElementalistProgress);
    }

    [Fact]
    public void SwapForceQuests_AreStoredAtTheOffsetsOfTheFormatNotes()
    {
        // Arrange: shifts and masks from the "SWAP Force Quests" table.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.BadguyBasherProgress = 0x3FF;
        file.TrueGladiatorProgress = 0xF;
        file.SwapForceElementalistProgress = 0x1FFF;

        // Act
        var decrypted = SkyFileTestHelper.Decrypt(serializer.Serialize(file));
        var quests = BitConverter.ToUInt64(FormatNotes.ReadBytes(decrypted, FormatNotes.FirstAreaBlock, 0x97, 8));

        // Assert
        Assert.Equal((0x3FFUL << 0x00) | (0xFUL << 0x0F) | (0x1FFFUL << 0x14), quests);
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
        file.ChowHoundProgress = 5;
        file.ElementalistProgress = 100;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(arenaArtist, roundTripped.ArenaArtistComplete);
        Assert.Equal(heroicChallenger, roundTripped.HeroicChallengerComplete);
        Assert.Equal((byte)5, roundTripped.ChowHoundProgress);
        Assert.Equal((ushort)100, roundTripped.ElementalistProgress);
    }

    [Fact]
    public void Write_PreservesTheElementSpecificQuests()
    {
        // Arrange: the bits behind the Elementalist counter belong to quests that aren't modelled.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.ChowHoundProgress = 5;
        file.ElementalistProgress = 100;

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutate(serializer, file, area => area[0x8B] |= 0xF8);
        var roundTripped = (SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal((byte)5, roundTripped.ChowHoundProgress);
        Assert.Equal((ushort)100, roundTripped.ElementalistProgress);

        // Act: saving an edit must preserve those same bits.
        roundTripped.ChowHoundProgress = 6;
        var resaved = SkyFileTestHelper.Decrypt(serializer.Serialize(roundTripped));

        // Assert
        Assert.Equal(0xF8, SkyFileTestHelper.FirstArea(resaved)[0x8B] & 0xF8);
    }
}
