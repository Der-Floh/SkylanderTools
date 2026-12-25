using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Format;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SaveDataTests
{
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
        SkyFileTestHelper.UpdateMainChecksums(area);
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
