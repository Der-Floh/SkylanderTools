using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Format;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SaveDataTests
{
    private const int SecondAreaStart = 0x24 * MifareBlocks.Size;
    private const int GoldOffset = 0x03;
    private const int SequenceOffset = 0x09;
    private const int ExtensionMarkerOffset = 0x16;
    private const int ExtensionSequenceOffset = 0x72;

    private readonly ISkyFileSerializer _serializer = SkyFileTestHelper.CreateSerializer();

    [Theory]
    [InlineData(1, 0, true)]
    [InlineData(0, 1, false)]
    [InlineData(5, 5, false)]
    [InlineData(0, 255, true)]
    [InlineData(255, 0, false)]
    [InlineData(9, 1, true)]
    [InlineData(1, 9, false)]
    public void IsNewer_FollowsTheCountUp_AlsoAcrossTheWrap(byte sequence, byte other, bool expected)
        => Assert.Equal(expected, SaveData.IsNewer(sequence, other));

    [Fact]
    public void FirstSave_SetsUpBothRegions_AndLeavesTheOtherBlocksBlank()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 1234;

        // Act
        var dump = _serializer.Serialize(file);
        var area = SkyFileTestHelper.FirstArea(SkyFileTestHelper.Decrypt(dump));

        // Assert: games look for a sequence of 1, the marker, and blocks that were never written.
        Assert.Equal(1, area[SequenceOffset]);
        Assert.Equal(1, area[ExtensionMarkerOffset]);
        Assert.Equal(1, area[ExtensionSequenceOffset]);
        int[] usedBlocks = [0x08, 0x09, 0x0A, 0x0C, 0x0D, 0x0E, 0x10, 0x11, 0x12, 0x14, 0x15];
        for (var block = 8; block < 64; block++)
        {
            if (block % 4 != 3)
                Assert.Equal(usedBlocks.Contains(block), dump.Skip(block * 16).Take(16).Any(value => value != 0));
        }
    }

    [Fact]
    public void NextSave_GoesToTheOtherCopy_AndLeavesTheCurrentOneAlone()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 100;
        file.MonsterMasherProgress = 5;
        var dump = _serializer.Serialize(file);
        file = (SkylanderFile)_serializer.Deserialize(dump);
        file.Gold = 200;
        file.MonsterMasherProgress = 6;

        // Act
        var saved = _serializer.Serialize(file);
        var second = SaveArea.Second(SkyFileTestHelper.Decrypt(saved));

        // Assert
        Assert.Equal(dump.Take(SecondAreaStart), saved.Take(SecondAreaStart));
        Assert.Equal((2, 2), (second[SequenceOffset], second[ExtensionSequenceOffset]));
        Assert.Equal((ushort)200, second.ReadUInt16(GoldOffset));
        var reloaded = (SkylanderFile)_serializer.Deserialize(saved);
        Assert.Equal((200, 6), (reloaded.Gold, reloaded.MonsterMasherProgress));
        Assert.True(reloaded.IsChecksumValid);
    }

    [Fact]
    public void NextSave_OnlySwitchesTheRegionThatChanged()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 100;
        file = SkyFileTestHelper.RoundTrip(_serializer, file);

        // Act
        file.Gold = 200;
        var afterMainEdit = _serializer.Serialize(file);
        file = (SkylanderFile)_serializer.Deserialize(afterMainEdit);
        file.MonsterMasherProgress = 5;
        var afterExtensionEdit = _serializer.Serialize(file);

        // Assert
        Assert.Equal((1, 2), ReadBothCopies(afterMainEdit, SequenceOffset));
        Assert.Equal((1, 0), ReadBothCopies(afterMainEdit, ExtensionSequenceOffset));
        Assert.Equal((1, 2), ReadBothCopies(afterExtensionEdit, SequenceOffset));
        Assert.Equal((1, 2), ReadBothCopies(afterExtensionEdit, ExtensionSequenceOffset));
    }

    [Fact]
    public void ContinueFrom_MakesTheNextSaveGoToTheOtherCopyAgain()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 100;

        // Act
        _serializer.ContinueFrom(file, _serializer.Serialize(file));
        file.Gold = 200;
        var second = _serializer.Serialize(file);
        _serializer.ContinueFrom(file, second);
        file.Gold = 300;
        var third = _serializer.Serialize(file);

        // Assert
        Assert.Equal(second.Skip(SecondAreaStart), third.Skip(SecondAreaStart));
        Assert.Equal((3, 2), ReadBothCopies(third, SequenceOffset));
        Assert.Equal(third, _serializer.Serialize(_serializer.Deserialize(third)));
    }

    [Theory]
    [InlineData(GoldOffset)]
    [InlineData(0x20)]
    [InlineData(0x6F)]
    public void DamagedLatestCopy_FallsBackToTheOneBefore(int offset)
    {
        // Arrange
        var (dump, damaged) = CreateFigureWithDamagedLatestCopy(offset);

        // Act
        var file = (SkylanderFile)_serializer.Deserialize(damaged);

        // Assert
        Assert.Equal((ushort)100, file.Gold);
        Assert.True(file.IsChecksumValid);
        Assert.Equal(damaged, _serializer.Serialize(file));
        Assert.Equal((ushort)200, ((SkylanderFile)_serializer.Deserialize(dump)).Gold);
    }

    [Fact]
    public void DamagedLatestCopy_IsReplacedByTheNextSave()
    {
        // Arrange
        var (_, damaged) = CreateFigureWithDamagedLatestCopy(0x20);
        var file = (SkylanderFile)_serializer.Deserialize(damaged);
        file.Gold = 300;

        // Act
        var saved = _serializer.Serialize(file);

        // Assert
        Assert.Equal(damaged.Take(SecondAreaStart), saved.Take(SecondAreaStart));
        Assert.Equal((1, 2), ReadBothCopies(saved, SequenceOffset));
        Assert.Equal((ushort)300, ((SkylanderFile)_serializer.Deserialize(saved)).Gold);
    }

    [Fact]
    public void InterruptedSave_LeavesAFigureThatWorks()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 100;
        file.MonsterMasherProgress = 5;
        file.Nickname = "Before";
        var before = _serializer.Serialize(file);
        file = (SkylanderFile)_serializer.Deserialize(before);
        file.Gold = 200;
        file.MonsterMasherProgress = 6;
        file.Nickname = "The new name";
        var after = _serializer.Serialize(file);

        // Act: write one block after the other, and stop after each of them.
        var tag = (byte[])before.Clone();
        var states = new List<SkylanderFile>();
        foreach (var block in MifareBlocks.WriteStages.SelectMany(stage => stage))
        {
            Array.Copy(after, block * MifareBlocks.Size, tag, block * MifareBlocks.Size, MifareBlocks.Size);
            states.Add((SkylanderFile)_serializer.Deserialize(tag));
        }

        // Assert
        Assert.All(states, state => Assert.True(state.IsChecksumValid));
        Assert.All(states, state => Assert.True((state.Gold, state.Nickname) is (100, "Before") or (200, "The new name")));
        Assert.Equal(after, tag);
    }

    [Fact]
    public void UneditedBlankFigure_StaysByteIdentical()
    {
        // Arrange
        var blank = SkyFileHeader.BuildBlankDump(SkyFileTestHelper.TrapCharacterId, 0x3002);

        // Act
        var saved = _serializer.Serialize(_serializer.Deserialize(blank));

        // Assert
        Assert.Equal(blank, saved);
    }

    [Fact]
    public void Deserialize_OnlyTheSecondAreaWasWritten_ReadsTheSecondArea()
    {
        // Arrange: the first save of a real game goes to the second area and leaves the first one blank.
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 777;
        file.Nickname = "Second";
        var dump = MoveToSecondArea(_serializer.Serialize(file));

        // Act
        var reloaded = (SkylanderFile)_serializer.Deserialize(dump);

        // Assert
        Assert.Equal((ushort)777, reloaded.Gold);
        Assert.Equal("Second", reloaded.Nickname);
        Assert.True(reloaded.IsChecksumValid);
        Assert.Equal(dump, _serializer.Serialize(reloaded));
    }

    [Fact]
    public void Deserialize_FigureOfSpyrosAdventure_IgnoresTheExtensionRegion()
    {
        // Arrange: Spyro's Adventure clears the marker but leaves the data of a later game behind.
        var dump = CreateFigureWithStaleExtension();

        // Act
        var file = (SkylanderFile)_serializer.Deserialize(dump);

        // Assert
        Assert.Equal(1000u, file.Experience);
        Assert.Equal((ushort)0, file.HatEquipId);
        Assert.Equal((ushort)0, file.MonsterMasherProgress);
        Assert.True(file.IsChecksumValid);
        Assert.Equal(dump, _serializer.Serialize(file));
    }

    [Fact]
    public void Serialize_FigureOfSpyrosAdventure_KeepsTheExtensionRegion_WhileNothingIsStoredThere()
    {
        // Arrange
        var dump = CreateFigureWithStaleExtension();
        var file = (SkylanderFile)_serializer.Deserialize(dump);
        file.Gold = 500;

        // Act
        var before = SkyFileTestHelper.FirstArea(SkyFileTestHelper.Decrypt(dump));
        var after = SkyFileTestHelper.FirstArea(SkyFileTestHelper.Decrypt(_serializer.Serialize(file)));

        // Assert
        Assert.Equal(0, after[ExtensionMarkerOffset]);
        Assert.Equal(before.ReadBytes(0x70, 0x40), after.ReadBytes(0x70, 0x40));
    }

    [Fact]
    public void Serialize_FigureOfSpyrosAdventure_StartsTheExtensionRegionFromScratch_ForNewData()
    {
        // Arrange
        var file = (SkylanderFile)_serializer.Deserialize(CreateFigureWithStaleExtension());
        file.HatEquipId = 60;

        // Act
        var reloaded = SkyFileTestHelper.RoundTrip(_serializer, file);

        // Assert
        Assert.Equal((ushort)60, reloaded.HatEquipId);
        Assert.Equal(1000u, reloaded.Experience);
        Assert.Equal((ushort)0, reloaded.MonsterMasherProgress);
        Assert.True(reloaded.IsChecksumValid);
    }

    [Fact]
    public void Deserialize_DecryptedDump_IsNotDecryptedAgain_AndIsSavedDecrypted()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 4321;
        var decryptedDump = _serializer.Serialize(file, SkyFileFormat.Plain);

        // Act
        var reloaded = (SkylanderFile)_serializer.Deserialize(decryptedDump);

        // Assert
        Assert.Equal(SkyFileFormat.Plain, reloaded.Format);
        Assert.Equal((ushort)4321, reloaded.Gold);
        Assert.True(reloaded.IsChecksumValid);
        Assert.Equal(decryptedDump, _serializer.Serialize(reloaded));
    }

    private static (byte First, byte Second) ReadBothCopies(byte[] dump, int offset)
    {
        var decrypted = SkyFileTestHelper.Decrypt(dump);
        return (SaveArea.First(decrypted)[offset], SaveArea.Second(decrypted)[offset]);
    }

    private (byte[] Dump, byte[] Damaged) CreateFigureWithDamagedLatestCopy(int offset)
    {
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 100;
        file = SkyFileTestHelper.RoundTrip(_serializer, file);
        file.Gold = 200;
        var dump = _serializer.Serialize(file);

        var decrypted = SkyFileTestHelper.Decrypt(dump);
        SaveArea.Second(decrypted)[offset] ^= 0xFF;
        return (dump, SkyFileTestHelper.Encrypt(decrypted, dump));
    }

    private byte[] CreateFigureWithStaleExtension()
    {
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Experience = 1000;
        var clean = _serializer.Serialize(file);

        file.Experience = 90000;
        file.HatEquipId = 150;
        file.MonsterMasherProgress = 400;
        var leftovers = SkyFileTestHelper.FirstArea(SkyFileTestHelper.Decrypt(_serializer.Serialize(file)));

        var decrypted = SkyFileTestHelper.Decrypt(clean);
        var area = SkyFileTestHelper.FirstArea(decrypted);
        area.WriteBytes(0x70, leftovers.ReadBytes(0x70, 0x40));
        area[ExtensionMarkerOffset] = 0;
        SkyFileTestHelper.UpdateChecksums(area, SaveLayout.Figure);
        return SkyFileTestHelper.Encrypt(decrypted, clean);
    }

    private static byte[] MoveToSecondArea(byte[] dump)
    {
        var decrypted = SkyFileTestHelper.Decrypt(dump);
        var bytes = SaveArea.First(decrypted).ReadBytes(0, 0xB0);
        SaveArea.Second(decrypted).WriteBytes(0, bytes);
        SaveArea.First(decrypted).WriteBytes(0, new byte[0xB0]);
        return SkyFileTestHelper.EncryptArea(decrypted, SaveArea.Second(decrypted), 0xB0);
    }
}
