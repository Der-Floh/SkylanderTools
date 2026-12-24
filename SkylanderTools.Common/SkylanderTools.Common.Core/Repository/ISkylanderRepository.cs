using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Core.Repository;

/// <summary>Read-only access to the embedded Skylanders catalog (database.jsonc).</summary>
public interface ISkylanderRepository
{
    /// <summary>Every game's catalog data, in release order.</summary>
    IReadOnlyList<SkyObjectGameData> Games { get; }

    /// <summary>Finds a single catalog entry for a physical character id, picking the lowest variant id
    /// unless <paramref name="variantId"/> pins an exact one.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variantId">The variant id to match exactly, or <see langword="null"/> to pick the lowest variant id.</param>
    /// <param name="game">Restrict candidates to one game, or <see langword="null"/> to consider all games.</param>
    /// <returns>The matching entry, or <see langword="null"/> if none is found.</returns>
    SkyObjectEntry? FindEntry(ushort characterId, ushort? variantId = null, SkylanderGame? game = null);

    /// <summary>Finds the group of catalog variants sharing a physical character id. Variants are merged
    /// across all games, or restricted to <paramref name="game"/> when given.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="game">Restrict variants to one game, or <see langword="null"/> to merge across all games.</param>
    /// <returns>The variant group, or <see langword="null"/> if none is found.</returns>
    SkyObject? FindGroup(ushort characterId, SkylanderGame? game = null);

    /// <summary>Gets every entry of type <typeparamref name="T"/> belonging to one game.</summary>
    /// <typeparam name="T">The catalog entry type to return.</typeparam>
    /// <param name="game">The game to filter by.</param>
    IReadOnlyList<T> GetSkyFile<T>(SkylanderGame game) where T : SkyObjectEntry;

    /// <summary>Gets every entry of a given type belonging to one game.</summary>
    /// <param name="type">The catalog entry type to return.</param>
    /// <param name="game">The game to filter by.</param>
    IReadOnlyList<SkyObjectEntry> GetSkyFile(SkyObjectType type, SkylanderGame game);

    /// <summary>Gets every entry of type <typeparamref name="T"/> across all games, optionally capped to a release.</summary>
    /// <typeparam name="T">The catalog entry type to return.</typeparam>
    /// <param name="upToGame">If set, only entries from this game and earlier are returned.</param>
    IReadOnlyList<T> GetAllSkyFiles<T>(SkylanderGame? upToGame = null) where T : SkyObjectEntry;

    /// <summary>Gets every entry of a given type across all games, optionally capped to a release.</summary>
    /// <param name="type">The catalog entry type to return.</param>
    /// <param name="upToGame">If set, only entries from this game and earlier are returned.</param>
    IReadOnlyList<SkyObjectEntry> GetAllSkyFiles(SkyObjectType type, SkylanderGame? upToGame = null);

    /// <summary>Gets every wearable hat belonging to one game.</summary>
    /// <param name="game">The game to filter by.</param>
    IReadOnlyList<SkyHatEntry> GetHatEntries(SkylanderGame game);

    /// <summary>Gets every wearable hat across all games, optionally capped to a release.</summary>
    /// <param name="upToGame">If set, only hats from this game and earlier are returned.</param>
    IReadOnlyList<SkyHatEntry> GetAllHatEntries(SkylanderGame? upToGame = null);

    /// <summary>Gets every entry of a given type belonging to one game, without requiring a concrete <see cref="SkyObjectEntry"/> type.</summary>
    /// <param name="type">The catalog entry type to return.</param>
    /// <param name="game">The game to filter by.</param>
    IReadOnlyList<ISkyCatalogEntry> GetAnySkyFile(SkyObjectType type, SkylanderGame game);

    /// <summary>Gets the selectable SuperChargers vehicle cosmetics, or <see langword="null"/> if the
    /// catalog has none.</summary>
    VehicleCosmetics? GetVehicleCosmetics();

    /// <summary>Gets the selectable trinkets (id + name).</summary>
    IReadOnlyList<NamedCatalogEntry> GetTrinkets();

    /// <summary>Gets the selectable Imaginator battle classes (id + name).</summary>
    IReadOnlyList<NamedCatalogEntry> GetBattleClasses();

    /// <summary>Gets the catalogued Trap Team villains (some may lack a known on-tag id for now).</summary>
    IReadOnlyList<VillainEntry> GetVillains();
}
