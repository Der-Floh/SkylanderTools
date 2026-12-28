using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Core.Repository;

/// <summary>Read-only access to the embedded Skylanders catalog (database.jsonc).</summary>
public interface ISkylanderRepository
{
    /// <summary>Every game's catalog data, in release order.</summary>
    IReadOnlyList<SkyObjectGameData> Games { get; }

    /// <summary>Finds a single catalog entry for a physical character id, picking the lowest variant id
    /// unless <paramref name="variant"/> pins an exact one.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variant">The variant id, or <see langword="null"/> to pick the lowest one. Only its top four bits,
    /// the year the figure was made, may differ, since some figures were made again later.</param>
    /// <returns>The matching entry, or <see langword="null"/> if none is found.</returns>
    SkyObjectEntry? FindEntry(ushort characterId, ushort? variant = null);

    /// <summary>Finds the game in which the character called <paramref name="baseName"/> was released first.</summary>
    /// <param name="baseName">The character's name without variant tags.</param>
    SkylanderGame? FindFirstGame(string baseName);

    /// <summary>Gets every wearable hat, optionally capped to a release.</summary>
    /// <param name="upToGame">If set, only hats from this game and earlier are returned.</param>
    IReadOnlyList<SkyHatEntry> GetHats(SkylanderGame? upToGame = null);

    /// <summary>Gets every Heroic Challenge, in the order of their completion bits.</summary>
    IReadOnlyList<HeroicChallengeEntry> GetHeroicChallenges();

    /// <summary>Gets the selectable SuperChargers vehicle cosmetics.</summary>
    VehicleCosmetics GetVehicleCosmetics();

    /// <summary>Gets the selectable trinkets.</summary>
    IReadOnlyList<NamedCatalogEntry> GetTrinkets();

    /// <summary>Gets the selectable Imaginator battle classes.</summary>
    IReadOnlyList<NamedCatalogEntry> GetBattleClasses();

    /// <summary>Gets the villains that can be trapped.</summary>
    IReadOnlyList<VillainEntry> GetVillains();
}
