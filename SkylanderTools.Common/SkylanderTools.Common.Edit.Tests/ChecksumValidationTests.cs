using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class ChecksumValidationTests
{
    private readonly ISkyFileSerializer _serializer = SkyFileTestHelper.CreateSerializer();

    [Fact]
    public void Skylander_ChecksumsCoverTheWholeRanges()
    {
        // Arrange: every byte that is modelled gets a value, up to the last ones of each range.
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Experience = 197500;
        file.Nickname = "SixteenCharsLng!";
        file.HeroicChallenges = ulong.MaxValue >> 8;
        file.SwapForceElementalistProgress = 7500;
        file.LastPlayed = new DateTime(2014, 10, 5, 12, 30, 0);

        // Act
        var decrypted = SkyFileTestHelper.Decrypt(_serializer.Serialize(file));

        // Assert
        Assert.True(FormatNotes.HasValidMainChecksums(decrypted, FormatNotes.FirstAreaBlock, 0x30, 0xE0));
        Assert.True(FormatNotes.HasValidExtensionChecksum(decrypted, FormatNotes.FirstAreaBlock));
    }

    [Fact]
    public void VehicleWithAHorn_HasValidChecksums()
    {
        // Arrange: the horn sits in the very last byte that the details checksum covers.
        var file = SkyFileTestHelper.CreateBlankVehicleFile(_serializer);
        file.ModFlags = 0x0F00;

        // Act
        var decrypted = SkyFileTestHelper.Decrypt(_serializer.Serialize(file));

        // Assert
        Assert.True(FormatNotes.HasValidMainChecksums(decrypted, FormatNotes.FirstAreaBlock, 0x30, 0xE0));
        Assert.True(FormatNotes.HasValidExtensionChecksum(decrypted, FormatNotes.FirstAreaBlock));
    }

    [Fact]
    public void Trap_ContentChecksumCoversEveryCachedVillain()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankTrapFile(_serializer);
        foreach (var villain in file.CachedVillains)
        {
            villain.VillainId = 12;
            villain.Nickname = "SixteenCharsLng!";
        }

        // Act
        var decrypted = SkyFileTestHelper.Decrypt(_serializer.Serialize(file));

        // Assert
        Assert.True(FormatNotes.HasValidMainChecksums(decrypted, FormatNotes.FirstAreaBlock, 0x110, 0));
    }

    [Fact]
    public void CreationCrystal_ContentChecksumCoversTheAppearance()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankCreationCrystalFile(_serializer);
        for (var i = 0; i < CyosAppearance.Schema.Count; i++)
            file.Appearance.Values[i] = (1 << CyosAppearance.Schema[i].Bits) - 1;

        // Act
        var decrypted = SkyFileTestHelper.Decrypt(_serializer.Serialize(file));

        // Assert
        Assert.True(FormatNotes.HasValidMainChecksums(decrypted, FormatNotes.FirstAreaBlock, 0x100, 0));
    }

    [Theory]
    [InlineData(0x20)] // nickname, covered by the details checksum
    [InlineData(0x3F)] // the last byte the details checksum covers
    [InlineData(0x6F)] // the last byte the content checksum covers
    [InlineData(0xAF)] // the last byte the extension checksum covers
    public void ChangingASaveDataByte_InvalidatesTheFile(int offset)
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 1234;

        // Act
        var changed = _serializer.Deserialize(SkyFileTestHelper.SerializeThenMutate(_serializer, file, area => area[offset] ^= 0xFF));

        // Assert
        Assert.True(SkyFileTestHelper.RoundTrip(_serializer, file).IsChecksumValid);
        Assert.False(changed.IsChecksumValid);
    }

    [Fact]
    public void ChangingAHeaderByte_InvalidatesTheFile()
    {
        // Arrange
        var dump = _serializer.Serialize(SkyFileTestHelper.CreateBlankSkylanderFile(_serializer));

        // Act
        dump[0x05] ^= 0xFF;

        // Assert
        Assert.False(_serializer.Deserialize(dump).IsChecksumValid);
    }

    [Fact]
    public void BlankFigure_IsValidAndUnused()
    {
        // Act
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);

        // Assert
        Assert.True(file.IsChecksumValid);
        Assert.True(file.IsUnusedFigure);
    }

    [Fact]
    public void SavedFigure_IsNoLongerUnused()
    {
        // Arrange
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(_serializer);
        file.Gold = 1234;

        // Act
        var reloaded = SkyFileTestHelper.RoundTrip(_serializer, file);

        // Assert
        Assert.True(reloaded.IsChecksumValid);
        Assert.False(reloaded.IsUnusedFigure);
    }
}
