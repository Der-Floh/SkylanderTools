using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class HatTests
{
    [Fact]
    public void RoundTrip_SingleHatSlot_PreservesId_BelowFirstBucketBoundary()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HatEquipId = 10;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((ushort)10, roundTripped.HatEquipId);
    }

    [Fact]
    public void RoundTrip_SingleHatSlot_PreservesId_AboveHighestBucketBoundary()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HatEquipId = 300;

        // Act
        var roundTripped = SkyFileTestHelper.RoundTrip(serializer, file);

        // Assert
        Assert.Equal((ushort)300, roundTripped.HatEquipId);
    }

    [Fact]
    public void ReadHat_WithMultipleSimultaneousSlots_PrefersHighestPrioritySlot()
    {
        // Arrange: simulates stale multi-slot data - highest priority (type4Base+12, "SC") must win.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HatEquipId = 5; // writes into the SSA slot (sectionBase+20) via the normal path

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            data[SkyFileTestHelper.HatSlotSsaOffset] = 5;   // lowest priority
            data[SkyFileTestHelper.HatSlotSgOffset] = 50;   // next
            data[SkyFileTestHelper.HatSlotSfOffset] = 100;  // next
            data[SkyFileTestHelper.HatSlotScOffset] = 7;    // highest priority; read as 7+256=263
        });
        var roundTripped = (SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal((ushort)263, roundTripped.HatEquipId);
    }

    [Fact]
    public void ReadHat_WithOnlyLowerPrioritySlotsSet_FallsThroughCorrectly()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HatEquipId = 5;

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutatePlaintext(serializer, file, data =>
        {
            data[SkyFileTestHelper.HatSlotSsaOffset] = 5;
            data[SkyFileTestHelper.HatSlotSgOffset] = 60;
            // SF and SC slots left at 0
        });
        var roundTripped = (SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal((ushort)60, roundTripped.HatEquipId);
    }
}
