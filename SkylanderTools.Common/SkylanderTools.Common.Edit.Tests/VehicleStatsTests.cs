using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class VehicleStatsTests
{
    [Fact]
    public void RoundTrip_PreservesAllVehicleStats()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankVehicleFile(serializer);
        file.Experience = 42700;
        file.CumulativeSeconds = 123456;
        file.Gearbits = 33000;
        file.VehicleFlags = 0b11_1111_1111; // shield L1-5 + weapon L1-5
        file.ModFlags = 0x0321;
        file.Decoration = 5;
        file.Topper = 0x28;
        file.Neon = 0x0C;
        file.Shout = 0x43;
        file.PlatformFlags2011 = 0b0000_0011;
        file.PlatformFlags2013 = 0b0100_0010;
        file.LastPlaced = new DateTime(2016, 3, 4, 12, 30, 0);
        file.LastReset = new DateTime(2015, 9, 21, 8, 15, 0);

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal(42700u, roundTripped.Experience);
        Assert.Equal(123456u, roundTripped.CumulativeSeconds);
        Assert.Equal((ushort)33000, roundTripped.Gearbits);
        Assert.Equal(0b11_1111_1111u, roundTripped.VehicleFlags);
        Assert.Equal((ushort)0x0321, roundTripped.ModFlags);
        Assert.Equal(5, roundTripped.Decoration);
        Assert.Equal(0x28, roundTripped.Topper);
        Assert.Equal(0x0C, roundTripped.Neon);
        Assert.Equal(0x43, roundTripped.Shout);
        Assert.Equal(0b0000_0011, roundTripped.PlatformFlags2011);
        Assert.Equal(0b0100_0010, roundTripped.PlatformFlags2013);
        Assert.Equal(new DateTime(2016, 3, 4, 12, 30, 0), roundTripped.LastPlaced);
        Assert.Equal(new DateTime(2015, 9, 21, 8, 15, 0), roundTripped.LastReset);
    }

    [Fact]
    public void VehicleFlags_DecodeShieldAndWeaponLevels()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankVehicleFile(serializer);
        file.VehicleFlags = 0b0_0011_0111; // shield L1-3 (bits 0-2), weapon L1-2 (bits 4-5)... plus bit3

        // Act & Assert: shield = set bits in 0-4, weapon = set bits in 5-9.
        Assert.Equal(4, file.ShieldLevel);   // bits 0,1,2,3 set
        Assert.Equal(1, file.WeaponLevel);   // bit 5 set
    }

    [Fact]
    public void ModFlags_DecodePerformanceSpecialtyHorn()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankVehicleFile(serializer);
        file.ModFlags = 0x0321;

        // Act & Assert
        Assert.Equal(1, file.PerformanceMod);
        Assert.Equal(2, file.SpecialtyMod);
        Assert.Equal(3, file.Horn);
    }

    [Fact]
    public void SettingAMod_KeepsTheOthersAndTheUnknownBits()
    {
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankVehicleFile(serializer);
        file.ModFlags = 0xA321;

        file.PerformanceMod = 3;
        Assert.Equal(0xA323, file.ModFlags);
        file.SpecialtyMod = 0;
        Assert.Equal(0xA303, file.ModFlags);
        file.Horn = 1;
        Assert.Equal(0xA103, file.ModFlags);

        var saved = Assert.IsType<VehicleFile>(serializer.Deserialize(serializer.Serialize(file)));
        Assert.Equal((3, 0, 1), (saved.PerformanceMod, saved.SpecialtyMod, saved.Horn));
    }

    [Fact]
    public void CreatedVehicle_HasValidChecksums()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankVehicleFile(serializer);
        file.Gearbits = 500;

        // Act
        var serialized = serializer.Serialize(file, SkyFileFormat.NFC);
        var reloaded = serializer.Deserialize(serialized);

        // Assert
        Assert.True(reloaded.IsChecksumValid);
    }
}
