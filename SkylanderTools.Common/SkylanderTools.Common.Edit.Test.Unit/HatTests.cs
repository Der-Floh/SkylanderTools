using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class HatTests
{
    private const int SpyrosAdventureSlot = 0x14;
    private const int GiantsSlot = 0x75;
    private const int SwapForceSlot = 0x7C;
    private const int SuperChargersSlot = 0x7E;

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
        // Arrange: simulates stale multi-slot data - the newest slot must win.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HatEquipId = 5;

        // Act
        var mutated = SkyFileTestHelper.SerializeThenMutate(serializer, file, area =>
        {
            area[SpyrosAdventureSlot] = 5;   // lowest priority
            area[GiantsSlot] = 50;   // next
            area[SwapForceSlot] = 100;  // next
            area[SuperChargersSlot] = 7;    // highest priority; read as 7+256=263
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
        var mutated = SkyFileTestHelper.SerializeThenMutate(serializer, file, area =>
        {
            area[SpyrosAdventureSlot] = 5;
            area[GiantsSlot] = 60;
            // SF and SC slots left at 0
        });
        var roundTripped = (SkylanderFile)serializer.Deserialize(mutated);

        // Assert
        Assert.Equal((ushort)60, roundTripped.HatEquipId);
    }

    [Fact]
    public void Serialize_UnchangedHat_KeepsEverySlotOfTheGame()
    {
        // Arrange: Trap Team stores the hat in the slots of the older games as well.
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HatEquipId = 38;
        var reloaded = (SkylanderFile)serializer.Deserialize(SkyFileTestHelper.SerializeThenMutate(serializer, file, area =>
        {
            area[GiantsSlot] = 38;
            area[SwapForceSlot] = 38;
        }));
        reloaded.Gold = 1;

        // Act
        var resaved = SkyFileTestHelper.FirstArea(SkyFileTestHelper.Decrypt(serializer.Serialize(reloaded)));

        // Assert
        Assert.Equal((38, 38, 38), (resaved[SpyrosAdventureSlot], resaved[GiantsSlot], resaved[SwapForceSlot]));
    }

    [Fact]
    public void Serialize_ChangedHat_ClearsTheSlotsOfTheOldOne()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var file = SkyFileTestHelper.CreateBlankSkylanderFile(serializer);
        file.HatEquipId = 262;
        file = SkyFileTestHelper.RoundTrip(serializer, file);
        file.HatEquipId = 60;

        // Act
        var resaved = SkyFileTestHelper.FirstArea(SkyFileTestHelper.Decrypt(serializer.Serialize(file)));

        // Assert
        Assert.Equal((0, 60, 0, 0), (resaved[SpyrosAdventureSlot], resaved[GiantsSlot], resaved[SwapForceSlot], resaved[SuperChargersSlot]));
    }
}
