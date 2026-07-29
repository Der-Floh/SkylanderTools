using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class TrapVillainTests
{
    [Fact]
    public void RoundTrip_PreservesActiveVillainAndHeaderFields()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankTrapFile(serializer);
        file.UniqueVillainsCaptured = 3;
        file.VariantVillainId = 0x11; // makes HasPreTrappedVillain derive to true
        file.ActiveVillain.VillainId = 0x2A;
        file.ActiveVillain.Evolved = true;
        file.ActiveVillain.Hat = 12;
        file.ActiveVillain.Trinket = 4;
        file.ActiveVillain.Nickname = "Kaos";

        // Act
        var roundTripped = (TrapFile)SkyFileTestHelper.RoundTripFile(serializer, file);

        // Assert
        Assert.True(roundTripped.HasPreTrappedVillain);
        Assert.Equal(3, roundTripped.UniqueVillainsCaptured);
        Assert.Equal(0x11, roundTripped.VariantVillainId);
        Assert.Equal(0x2A, roundTripped.ActiveVillain.VillainId);
        Assert.True(roundTripped.ActiveVillain.Evolved);
        Assert.Equal(12, roundTripped.ActiveVillain.Hat);
        Assert.Equal(4, roundTripped.ActiveVillain.Trinket);
        Assert.Equal("Kaos", roundTripped.ActiveVillain.Nickname);
    }

    [Fact]
    public void RoundTrip_PreservesCachedVillainSlots()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankTrapFile(serializer);
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
        {
            file.CachedVillains[i].VillainId = (byte)(0x40 + i);
            file.CachedVillains[i].Nickname = $"Cached{i}";
            file.CachedVillains[i].Hat = (byte)(i + 1);
        }

        // Act
        var roundTripped = (TrapFile)SkyFileTestHelper.RoundTripFile(serializer, file);

        // Assert
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
        {
            Assert.Equal((byte)(0x40 + i), roundTripped.CachedVillains[i].VillainId);
            Assert.Equal($"Cached{i}", roundTripped.CachedVillains[i].Nickname);
            Assert.Equal((byte)(i + 1), roundTripped.CachedVillains[i].Hat);
        }
    }

    [Fact]
    public void WrittenTrap_HasValidChecksums()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankTrapFile(serializer);
        file.ActiveVillain.VillainId = 0x2A;
        file.ActiveVillain.Nickname = "Chompy";

        // Act
        var serialized = serializer.Serialize(file, SkyFileFormat.NFC);
        var reloaded = serializer.Deserialize(serialized);

        // Assert
        Assert.True(reloaded.IsChecksumValid);
    }
}
