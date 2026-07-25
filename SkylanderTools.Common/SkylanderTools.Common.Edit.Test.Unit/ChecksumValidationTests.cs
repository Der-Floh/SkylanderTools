using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class ChecksumValidationTests
{
    [Fact]
    public void RoundTrip_ChecksumIsValid()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 1234;
        file.Nickname = "Spyro";

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.True(roundTripped.IsChecksumValid);
    }

    [Fact]
    public void MutatingHeaderByte_InvalidatesChecksum()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 1234;

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            data[0x05] ^= 0xFF; // inside the 0x00-0x1D header CRC range
        });
        var roundTripped = (SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.False(roundTripped.IsChecksumValid);
    }

    [Fact]
    public void MutatingNicknameByte_InvalidatesChecksum()
    {
        // Arrange: inside ComputeType2's coverage but not a checksum-storage byte itself.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Nickname = "Spyro";

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            data[SkyFileTestHelper.SectionABase + 0x21] ^= 0xFF;
        });
        var roundTripped = (SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.False(roundTripped.IsChecksumValid);
    }

    [Fact]
    public void FactoryCreatedBlankFigure_ChecksumIsValid()
    {
        // Arrange: no NFC stats written (version byte stays 0) - section checksums must be skipped, not checked.
        var repository = SkyFileTestHelper.CreateRepository();
        var factory = new SkyFileFactory(repository);

        // Act
        var file = factory.CreateSkylander(characterId: 1, variant: 0);

        // Assert
        Assert.True(file.IsChecksumValid);
    }

    [Fact]
    public void FreshlyDeserializedNeverRoundTripped_IsUnusedFigure()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();

        // Act
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);

        // Assert
        Assert.True(file.IsUnusedFigure);
    }

    [Fact]
    public void RoundTrip_IsNoLongerUnusedFigure()
    {
        // Arrange: real checksum bytes alias 0x8A-0x8D, so the additive relationship no longer holds - expected.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.Gold = 1234;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.True(roundTripped.IsChecksumValid);
        Assert.False(roundTripped.IsUnusedFigure);
    }
}
