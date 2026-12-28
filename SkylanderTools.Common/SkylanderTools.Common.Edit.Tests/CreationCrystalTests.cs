using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class CreationCrystalTests
{
    [Fact]
    public void Deserialize_CreationCrystalId_ProducesCreationCrystalFile()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();

        // Act
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);

        // Assert
        Assert.IsType<CreationCrystalFile>(file);
    }

    [Fact]
    public void RoundTrip_PreservesByteAlignedBasics()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);
        file.Experience = 1434377;
        file.Money = 4321;
        file.CumulativeSeconds = 98765;
        file.Element = 6;
        file.Nickname = "Brawlrus";
        file.LastPlaced = new DateTime(2016, 10, 13, 9, 45, 0);
        file.LastReset = new DateTime(2016, 10, 1, 6, 5, 0);

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(1434377u, roundTripped.Experience);
        Assert.Equal((ushort)4321, roundTripped.Money);
        Assert.Equal(98765u, roundTripped.CumulativeSeconds);
        Assert.Equal(6, roundTripped.Element);
        Assert.Equal("Brawlrus", roundTripped.Nickname);
        Assert.Equal(new DateTime(2016, 10, 13, 9, 45, 0), roundTripped.LastPlaced);
        Assert.Equal(new DateTime(2016, 10, 1, 6, 5, 0), roundTripped.LastReset);
    }

    [Fact]
    public void Nickname_HasOneByteForEachCharacter()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);
        file.Nickname = "SIR HOODINGTON OF THE LONG NAMES";

        // Act
        var decrypted = serializer.Serialize(file, SkyFileFormat.Plain);

        // Assert
        Assert.Equal(CreationCrystalFile.MaxNicknameLength, file.Nickname.Length);
        Assert.Contains(
            new[] { FormatNotes.FirstAreaBlock, FormatNotes.SecondAreaBlock },
            area => FormatNotes.ReadBytes(decrypted, area, 0x20, 0x20).SequenceEqual("SIR HOODINGTON OF THE LONG NAMES"u8.ToArray()));
        Assert.Equal(file.Nickname, SkyFileTestHelper.RoundTrip(serializer, file).Nickname);
    }

    [Fact]
    public void RoundTrip_PreservesEveryPackedAppearanceField()
    {
        // Arrange: set each field to a distinct value that fits its bit width.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
        {
            var max = (1 << CyosAppearance.Schema[i].Bits) - 1;
            file.Appearance.Values[i] = (i * 37 + 11) & max;
        }

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
        {
            var max = (1 << CyosAppearance.Schema[i].Bits) - 1;
            Assert.Equal((i * 37 + 11) & max, roundTripped.Appearance.Values[i]);
        }
    }

    [Fact]
    public void WrittenCreationCrystal_HasValidChecksums()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(serializer);
        file.Money = 100;
        file.Appearance["Battle Class"] = 5;

        // Act
        var serialized = serializer.Serialize(file, SkyFileFormat.NFC);
        var reloaded = serializer.Deserialize(serialized);

        // Assert
        Assert.True(reloaded.IsChecksumValid);
        Assert.Equal(5, ((CreationCrystalFile)reloaded).Appearance.BattleClass);
    }

    [Fact]
    public void Schema_TotalBitsFitWithinTheCyosStruct()
    {
        // Guards the transcribed bit-width table against overrunning the packed region.
        var totalBits = 0;
        foreach (var field in CyosAppearance.Schema)
            totalBits += field.Bits;

        Assert.True(totalBits <= CyosAppearance.ByteLength * 8, $"CYOS schema uses {totalBits} bits");
    }
}
