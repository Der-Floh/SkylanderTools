using System.Text.Json;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Core.Repository;

/// <inheritdoc cref="ISkylanderRepository"/>
public sealed class SkylanderRepository : ISkylanderRepository
{
    private const string DatabaseFileName = "database.jsonc";
    private const ushort VersionMask = 0x0FFF;

    private readonly Lazy<SkyObjectDatabase> _database = new(LoadDatabase);
    private readonly Lazy<ILookup<int, SkyObjectEntry>> _entriesById;

    /// <summary>Creates a repository that loads the catalog on first use.</summary>
    public SkylanderRepository()
        => _entriesById = new(() => Entries
            .Where(entry => entry.Id is not null)
            .ToLookup(entry => entry.Id!.Value));

    /// <inheritdoc/>
    public IReadOnlyList<SkyObjectGameData> Games => _database.Value.Games;

    private IEnumerable<SkyObjectEntry> Entries => Games.SelectMany(game => game.Entries);

    /// <inheritdoc/>
    public SkyObjectEntry? FindEntry(ushort characterId, ushort? variant = null)
    {
        var entries = _entriesById.Value[characterId];
        return variant is null
            ? entries.OrderBy(entry => entry.VariantNumber).FirstOrDefault()
            : entries.FirstOrDefault(entry => entry.VariantNumber == variant)
                ?? entries.FirstOrDefault(entry => entry.WasAlsoMadeWith(variant))
                ?? entries.FirstOrDefault(entry => (entry.VariantNumber & VersionMask) == (variant & VersionMask));
    }

    /// <inheritdoc/>
    public SkyObjectEntry? Identify(ushort characterId, ushort variant) => FindEntry(characterId, variant) ?? FindEntry(characterId);

    /// <inheritdoc/>
    public IReadOnlyList<SkyHatEntry> GetHats(SkylanderGame? upToGame = null)
        => [.. Games.SelectMany(game => game.Hats).Where(hat => upToGame is null || hat.Game <= upToGame)];

    /// <inheritdoc/>
    public IReadOnlyList<HeroicChallengeEntry> GetHeroicChallenges()
        => [.. Games.SelectMany(game => game.HeroicChallenges).OrderBy(challenge => challenge.Bit)];

    /// <inheritdoc/>
    public VehicleCosmetics GetVehicleCosmetics()
        => Games.Select(game => game.VehicleCosmetics).OfType<VehicleCosmetics>().FirstOrDefault() ?? new VehicleCosmetics();

    /// <inheritdoc/>
    public IReadOnlyList<NamedCatalogEntry> GetTrinkets()
        => [.. Games.SelectMany(game => game.Trinkets)];

    /// <inheritdoc/>
    public IReadOnlyList<BattleClassEntry> GetBattleClasses()
        => [.. Games.SelectMany(game => game.BattleClasses)];

    /// <inheritdoc/>
    public ImaginatorParts GetImaginatorParts()
        => Games.Select(game => game.ImaginatorParts).OfType<ImaginatorParts>().FirstOrDefault() ?? new ImaginatorParts();

    /// <inheritdoc/>
    public IReadOnlyList<QuestEntry> GetQuests(SkylanderGame game, SkyObjectEntry entry)
    {
        var quests = Games.FirstOrDefault(data => data.Game == game)?.Quests;
        return entry.Id is { } id && quests?.Individual.FirstOrDefault(quest => quest.Ids.Contains(id)) is { } ownQuest
            ? [.. quests.Shared, .. quests.Elemental.Where(quest => quest.Element == entry.Element), ownQuest]
            : [];
    }

    /// <inheritdoc/>
    public SkylanderUpgrades? FindUpgrades(SkylanderEntry entry)
        => entry.Id is { } id ? Games.SelectMany(game => game.Upgrades).FirstOrDefault(upgrades => upgrades.Ids.Contains(id)) : null;

    /// <inheritdoc/>
    public WowPowEntry? FindWowPow(SkylanderEntry entry)
        => entry is { Id: { } id, IsReposed: true }
            ? Games.FirstOrDefault(data => data.Game == entry.Game)?.WowPows
                .FirstOrDefault(wowPow => wowPow.Ids.Contains(id) && (wowPow.VariantId is null || wowPow.VariantId == entry.VariantId))
            : null;

    /// <inheritdoc/>
    public IReadOnlyList<VillainEntry> GetVillains()
        => [.. Games.SelectMany(game => game.Villains)];

    private static SkyObjectDatabase LoadDatabase()
    {
        var assembly = typeof(SkylanderRepository).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith(DatabaseFileName, StringComparison.OrdinalIgnoreCase));

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found.");
        var database = JsonSerializer.Deserialize(stream, SkyObjectDatabaseJsonContext.Default.SkyObjectDatabase)
            ?? throw new InvalidOperationException("Failed to deserialize the Skylander database.");

        foreach (var game in database.Games)
        {
            foreach (var entry in game.Entries)
                entry.Game = game.Game;
            foreach (var hat in game.Hats)
                hat.Game = game.Game;
        }
        return database;
    }
}
