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

    /// <summary>Tells what a figure is by the numbers it stores. A variant that the catalog doesn't know counts as the one with the lowest id.</summary>
    /// <param name="characterId">The physical NFC character id.</param>
    /// <param name="variant">The variant id.</param>
    /// <returns>The matching entry, or <see langword="null"/> if the character is unknown.</returns>
    SkyObjectEntry? Identify(ushort characterId, ushort variant);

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
    IReadOnlyList<BattleClassEntry> GetBattleClasses();

    /// <summary>Gets what self-made Imaginators can be put together from.</summary>
    ImaginatorParts GetImaginatorParts();

    /// <summary>Gets the quests that a game gives a Skylander: the shared ones, two of its element and its own one.</summary>
    /// <param name="game">The game.</param>
    /// <param name="entry">The Skylander.</param>
    /// <returns>The quests, or none if the game has none for the Skylander.</returns>
    IReadOnlyList<QuestEntry> GetQuests(SkylanderGame game, SkyObjectEntry entry);

    /// <summary>Finds the upgrades of a Skylander, which are the same in every game.</summary>
    /// <param name="entry">The Skylander.</param>
    /// <returns>The upgrades, or <see langword="null"/> if their names aren't known.</returns>
    SkylanderUpgrades? FindUpgrades(SkylanderEntry entry);

    /// <summary>Finds the Wow Pow of a Skylander.</summary>
    /// <param name="entry">The Skylander.</param>
    /// <returns>The Wow Pow, or <see langword="null"/> if this version of the Skylander has none.</returns>
    WowPowEntry? FindWowPow(SkylanderEntry entry);

    /// <summary>Gets the villains that can be trapped.</summary>
    IReadOnlyList<VillainEntry> GetVillains();
}
