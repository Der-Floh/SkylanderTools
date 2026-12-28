using System.Numerics;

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
        file.SwapForceElementalQuest2Progress = 0x1FF;
        file.SwapForceOwnQuestProgress = 0xFFFF;

        // Act
        var decrypted = SkyFileTestHelper.Decrypt(serializer.Serialize(file));
        var quests = new BigInteger(FormatNotes.ReadBytes(decrypted, FormatNotes.FirstAreaBlock, 0x97, 9), isUnsigned: true);

        // Assert
        Assert.Equal(((BigInteger)0x3FF << 0x00) | ((BigInteger)0xF << 0x0F) | ((BigInteger)0x1FFF << 0x14) | ((BigInteger)0x1FF << 0x29) | ((BigInteger)0xFFFF << 0x32), quests);
    }

    // The expected bits are those of real figures.
    [Theory]
    [InlineData(101, 14, 500, 100, 0b1100100_111110100_01110)]
    [InlineData(102, 20, 1, 76, 0b1001100_00001_10100)]
    [InlineData(9, 2, 1, 10, 0b1010_1_00010)]
    [InlineData(14, 0, 10, 0, 0b01010_0)]
    [InlineData(26, 250, 50, 1000, 0b1111101000_00110010_11111010)]
    [InlineData(30, 1, 0, 171, 0b10101011_0_01)]
    [InlineData(17, 0, 1, 1, 0b1_1_00000)]
    [InlineData(110, 44, 17, 100, 0b1100100_10001_101100)]
    public void GiantsQuests_BehindTheSharedOnes_TakeAsManyBitsAsTheirGoalsNeed(ushort characterId, int first, int second, int own, ulong expected)
    {
        const int SharedQuestsLength = 35;
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer, SkyFileTestHelper.CreateRepository().FindEntry(characterId)!);
        file.GiantsElementalQuest1Progress = (ushort)first;
        file.GiantsElementalQuest2Progress = (ushort)second;
        file.GiantsOwnQuestProgress = (ushort)own;

        var dump = serializer.Serialize(file);
        var reloaded = (SkylanderFile)serializer.Deserialize(dump);

        Assert.Equal(expected, BitConverter.ToUInt64(SkyFileTestHelper.LatestArea(dump).ReadBytes(0x87, sizeof(ulong))) >> SharedQuestsLength);
        Assert.Equal((first, second, own), (reloaded.GiantsElementalQuest1Progress, reloaded.GiantsElementalQuest2Progress, reloaded.GiantsOwnQuestProgress));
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
    public void Write_PreservesTheElementSpecificQuests_OfAnUnknownFigure()
    {
        // Arrange: without its element, nobody knows how the bits behind the Elementalist counter are divided.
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
        var resaved = SkyFileTestHelper.LatestArea(serializer.Serialize(roundTripped));

        // Assert
        Assert.Equal(0xF8, resaved[0x8B] & 0xF8);
    }
}
