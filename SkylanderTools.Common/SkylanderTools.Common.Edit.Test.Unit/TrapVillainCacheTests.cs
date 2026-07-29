using SkylanderTools.Common.Core.Data.Figures;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

/// <summary>Covers <see cref="TrapFile.ApplyVillainSwap"/> - the game's behaviour when a trap's active villain
/// is replaced: the previous one is pushed onto the cache and the unique-capture count grows.</summary>
public class TrapVillainCacheTests
{
    private static TrapFile NewTrap()
        => SkyFileTestHelper.CreateBlankTrapFile(SkyFileTestHelper.CreateSerializer());

    private static void SetVillain(TrappedVillain v, byte id, string? nickname = null, byte hat = 0, byte trinket = 0, bool evolved = false)
    {
        v.VillainId = id;
        v.Nickname = nickname;
        v.Hat = hat;
        v.Trinket = trinket;
        v.Evolved = evolved;
    }

    [Fact]
    public void ApplyVillainSwap_PushesPreviousActiveToFront_AndShiftsCacheDown()
    {
        // Arrange
        var trap = NewTrap();
        SetVillain(trap.ActiveVillain, 0x10, "Old", hat: 1, trinket: 2, evolved: true);
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
            SetVillain(trap.CachedVillains[i], (byte)(0x20 + i), $"C{i}");

        var previous = trap.ActiveVillain.Clone();
        trap.ActiveVillain.VillainId = 0x30; // trap a new villain

        // Act
        trap.ApplyVillainSwap(previous);

        // Assert - previous active is now slot 0 (with all its fields), old slots shifted down one
        Assert.Equal(0x10, trap.CachedVillains[0].VillainId);
        Assert.Equal("Old", trap.CachedVillains[0].Nickname);
        Assert.Equal(1, trap.CachedVillains[0].Hat);
        Assert.Equal(2, trap.CachedVillains[0].Trinket);
        Assert.True(trap.CachedVillains[0].Evolved);
        Assert.Equal(0x20, trap.CachedVillains[1].VillainId);
        Assert.Equal(0x21, trap.CachedVillains[2].VillainId);
        Assert.Equal(0x22, trap.CachedVillains[3].VillainId);
        Assert.Equal(0x23, trap.CachedVillains[4].VillainId);
        Assert.Equal(0x30, trap.ActiveVillain.VillainId); // new villain stays active
    }

    [Fact]
    public void ApplyVillainSwap_DiscardsOldestCacheEntry()
    {
        // Arrange
        var trap = NewTrap();
        SetVillain(trap.ActiveVillain, 0x10);
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
            SetVillain(trap.CachedVillains[i], (byte)(0x20 + i));
        var previous = trap.ActiveVillain.Clone();
        trap.ActiveVillain.VillainId = 0x30;

        // Act
        trap.ApplyVillainSwap(previous);

        // Assert - the fifth cached villain (0x24) fell off the end
        Assert.DoesNotContain(trap.CachedVillains, v => v.VillainId == 0x24);
    }

    [Fact]
    public void ApplyVillainSwap_ClearingToNone_CachesOldVillain_ButDoesNotIncrementCount()
    {
        // Arrange
        var trap = NewTrap();
        SetVillain(trap.ActiveVillain, 0x10);
        trap.UniqueVillainsCaptured = 5;
        var previous = trap.ActiveVillain.Clone();
        trap.ActiveVillain.VillainId = 0; // released to "None"

        // Act
        trap.ApplyVillainSwap(previous);

        // Assert
        Assert.Equal(0x10, trap.CachedVillains[0].VillainId);
        Assert.Equal(5, trap.UniqueVillainsCaptured);
    }

    [Fact]
    public void ApplyVillainSwap_NewUniqueVillain_IncrementsCount()
    {
        // Arrange
        var trap = NewTrap();
        SetVillain(trap.ActiveVillain, 0x10);
        trap.UniqueVillainsCaptured = 1;
        var previous = trap.ActiveVillain.Clone();
        trap.ActiveVillain.VillainId = 0x30; // never seen in this trap

        // Act
        trap.ApplyVillainSwap(previous);

        // Assert
        Assert.Equal(2, trap.UniqueVillainsCaptured);
    }

    [Fact]
    public void ApplyVillainSwap_ReTrappingCachedVillain_DoesNotIncrementCount()
    {
        // Arrange
        var trap = NewTrap();
        SetVillain(trap.ActiveVillain, 0x10);
        SetVillain(trap.CachedVillains[2], 0x30); // 0x30 already lived in this trap
        trap.UniqueVillainsCaptured = 4;
        var previous = trap.ActiveVillain.Clone();
        trap.ActiveVillain.VillainId = 0x30;

        // Act
        trap.ApplyVillainSwap(previous);

        // Assert
        Assert.Equal(4, trap.UniqueVillainsCaptured);
    }

    [Fact]
    public void ApplyVillainSwap_FromEmptyActiveSlot_DoesNotShiftCache()
    {
        // Arrange
        var trap = NewTrap();
        trap.ActiveVillain.VillainId = 0; // trap started empty
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
            SetVillain(trap.CachedVillains[i], (byte)(0x20 + i));
        var previous = trap.ActiveVillain.Clone();
        trap.ActiveVillain.VillainId = 0x30;

        // Act
        trap.ApplyVillainSwap(previous);

        // Assert - nothing to cache, so the slots are untouched
        for (var i = 0; i < TrapFile.CachedVillainCount; i++)
            Assert.Equal((byte)(0x20 + i), trap.CachedVillains[i].VillainId);
    }

    [Fact]
    public void ApplyVillainSwap_Result_RoundTripsThroughSerializer()
    {
        // Arrange
        var serializer = SkyFileTestHelper.CreateSerializer();
        var trap = (TrapFile)SkyFileTestHelper.CreateBlankTrapFile(serializer);
        SetVillain(trap.ActiveVillain, 0x10, "Old", hat: 7);
        SetVillain(trap.CachedVillains[0], 0x21, "First");
        var previous = trap.ActiveVillain.Clone();
        trap.ActiveVillain.VillainId = 0x30;
        trap.ApplyVillainSwap(previous);

        // Act
        var reloaded = (TrapFile)SkyFileTestHelper.RoundTripFile(serializer, trap);

        // Assert - the pushed cache persists to the spec's cache offsets
        Assert.Equal(0x30, reloaded.ActiveVillain.VillainId);
        Assert.Equal(0x10, reloaded.CachedVillains[0].VillainId);
        Assert.Equal("Old", reloaded.CachedVillains[0].Nickname);
        Assert.Equal(7, reloaded.CachedVillains[0].Hat);
        Assert.Equal(0x21, reloaded.CachedVillains[1].VillainId);
    }
}
