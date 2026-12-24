using System.Globalization;
using System.Text.Json;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

namespace SkylanderTools.Common.Core.Repository;

/// <inheritdoc/>
public sealed class SkylanderRepository : ISkylanderRepository
{
    private readonly Lazy<CatalogIndices> _indices = new(LoadIndices);

    /// <inheritdoc/>
    public IReadOnlyList<SkyObjectGameData> Games => _indices.Value.Games;

    /// <inheritdoc/>
    public SkyObjectEntry? FindEntry(ushort characterId, ushort? variantId = null, SkylanderGame? game = null)
    {
        if (!_indices.Value.VariantsByCharacter.TryGetValue(characterId, out var variants))
            return null;

        var candidates = game is null ? variants : variants.Where(e => e.Game == game);

        if (variantId is not null)
            return candidates.FirstOrDefault(e => TryParseVariantId(e.VariantId) == variantId);

        return candidates.OrderBy(e => TryParseVariantId(e.VariantId) ?? ushort.MinValue).FirstOrDefault();
    }

    /// <inheritdoc/>
    public SkyObject? FindGroup(ushort characterId, SkylanderGame? game = null)
    {
        if (game is null)
            return _indices.Value.Groups.TryGetValue(characterId, out var group) ? group : null;

        if (!_indices.Value.VariantsByCharacter.TryGetValue(characterId, out var variants))
            return null;

        var gameVariants = DedupeAndOrderVariants(variants.Where(e => e.Game == game));
        return gameVariants.Count > 0 ? new SkyObject(gameVariants) : null;
    }

    /// <inheritdoc/>
    public IReadOnlyList<T> GetSkyFile<T>(SkylanderGame game) where T : SkyObjectEntry
        => [.. GetSkyFile(ResolveType<T>(), game).Cast<T>()];

    /// <inheritdoc/>
    public IReadOnlyList<SkyObjectEntry> GetSkyFile(SkyObjectType type, SkylanderGame game)
        => _indices.Value.EntriesByType.TryGetValue(type, out var list)
            ? list.Where(e => e.Game == game).ToList()
            : [];

    /// <inheritdoc/>
    public IReadOnlyList<T> GetAllSkyFiles<T>(SkylanderGame? upToGame = null) where T : SkyObjectEntry
        => [.. GetAllSkyFiles(ResolveType<T>(), upToGame).Cast<T>()];

    /// <inheritdoc/>
    public IReadOnlyList<SkyObjectEntry> GetAllSkyFiles(SkyObjectType type, SkylanderGame? upToGame = null)
        => _indices.Value.EntriesByType.TryGetValue(type, out var list)
            ? FilterUpToGame(list, upToGame)
            : [];

    /// <inheritdoc/>
    public IReadOnlyList<SkyHatEntry> GetHatEntries(SkylanderGame game)
        => [.. _indices.Value.AllHats.Where(h => h.Game == game)];

    /// <inheritdoc/>
    public IReadOnlyList<SkyHatEntry> GetAllHatEntries(SkylanderGame? upToGame = null)
        => FilterUpToGame(_indices.Value.AllHats, upToGame);

    /// <inheritdoc/>
    public IReadOnlyList<ISkyCatalogEntry> GetAnySkyFile(SkyObjectType type, SkylanderGame game)
        => GetSkyFile(type, game);

    /// <inheritdoc/>
    public VehicleCosmetics? GetVehicleCosmetics()
        => _indices.Value.Games.FirstOrDefault(g => g.VehicleCosmetics is not null)?.VehicleCosmetics;

    /// <inheritdoc/>
    public IReadOnlyList<NamedCatalogEntry> GetTrinkets()
        => _indices.Value.Games.FirstOrDefault(g => g.Trinkets.Count > 0)?.Trinkets is { } trinkets ? [.. trinkets] : [];

    /// <inheritdoc/>
    public IReadOnlyList<NamedCatalogEntry> GetBattleClasses()
        => _indices.Value.Games.FirstOrDefault(g => g.BattleClasses.Count > 0)?.BattleClasses is { } classes ? [.. classes] : [];

    /// <inheritdoc/>
    public IReadOnlyList<VillainEntry> GetVillains()
        => _indices.Value.Games.FirstOrDefault(g => g.Villains.Count > 0)?.Villains is { } villains ? [.. villains] : [];

    private static List<TEntry> FilterUpToGame<TEntry>(IReadOnlyList<TEntry> indices, SkylanderGame? upToGame) where TEntry : ISkyCatalogEntry
        => upToGame is null
            ? [.. indices]
            : [.. indices.Where(e => e.Game is not null && e.Game <= upToGame)];

    private static SkyObjectType ResolveType<T>() where T : SkyObjectEntry
        => typeof(T) switch
        {
            var t when t == typeof(SkylanderEntry) => SkyObjectType.Skylander,
            var t when t == typeof(ItemEntry) => SkyObjectType.Item,
            var t when t == typeof(VehicleEntry) => SkyObjectType.Vehicle,
            var t when t == typeof(TrapEntry) => SkyObjectType.Trap,
            var t when t == typeof(CreationCrystalEntry) => SkyObjectType.CreationCrystal,
            _ => throw new ArgumentException($"Unsupported entry type '{typeof(T)}'."),
        };

    private static readonly IReadOnlyDictionary<SkyObjectType, Func<SkyObjectGameData, IEnumerable<SkyObjectEntry>>> CategorySelectors =
        new Dictionary<SkyObjectType, Func<SkyObjectGameData, IEnumerable<SkyObjectEntry>>>
        {
            [SkyObjectType.Skylander] = game => game.Skylanders,
            [SkyObjectType.Item] = game => game.Items,
            [SkyObjectType.Vehicle] = game => game.Vehicles,
            [SkyObjectType.Trap] = game => game.Traps,
            [SkyObjectType.CreationCrystal] = game => game.CreationCrystals,
        };

    private static CatalogIndices LoadIndices()
    {
        foreach (SkyObjectType type in Enum.GetValues(typeof(SkyObjectType)))
        {
            if (!CategorySelectors.ContainsKey(type))
                throw new InvalidOperationException($"No catalog selector registered for SkyObjectType.{type}.");
        }

        var variantsByCharacter = new Dictionary<ushort, List<SkyObjectEntry>>();
        var entriesByType = new Dictionary<SkyObjectType, List<SkyObjectEntry>>();
        var allHats = new List<SkyHatEntry>();
        var games = LoadDatabase().Games;

        foreach (var game in games)
        {
            foreach (var pair in CategorySelectors)
            {
                var type = pair.Key;
                if (!entriesByType.TryGetValue(type, out var typeList))
                    entriesByType[type] = typeList = [];

                foreach (var entry in pair.Value(game))
                {
                    entry.Game = game.Game;
                    typeList.Add(entry);

                    if (entry.Id is not int id)
                        continue;

                    var characterId = (ushort)id;
                    if (!variantsByCharacter.TryGetValue(characterId, out var variants))
                        variantsByCharacter[characterId] = variants = [];
                    variants.Add(entry);
                }
            }

            foreach (var hat in game.Hats)
            {
                hat.Game = game.Game;
                allHats.Add(hat);
            }
        }

        foreach (var variants in variantsByCharacter.Values)
            AssignPhysicalIcons(variants);

        // Default group per character merges its variants across all games (deduped by variant id).
        var groups = new Dictionary<ushort, SkyObject>();
        foreach (var pair in variantsByCharacter)
        {
            var merged = DedupeAndOrderVariants(pair.Value);
            if (merged.Count > 0)
                groups[pair.Key] = new SkyObject(merged);
        }

        return new CatalogIndices(variantsByCharacter, groups, entriesByType, allHats, games);
    }

    private static void AssignPhysicalIcons(IReadOnlyList<SkyObjectEntry> variants)
    {
        foreach (var physical in variants.Where(e => e.Existence is SkyExistence.Physical))
        {
            var counterparts = variants.Where(e => e.Existence is SkyExistence.Normal && e.Game == physical.Game).ToList();
            var counterpart = counterparts.FirstOrDefault(e => e.VariantId == physical.VariantId)
                ?? counterparts.FirstOrDefault(e => GetVariantFlags(e) == GetVariantFlags(physical));
            physical.IconVariantId = counterpart?.VariantId;
        }
    }

    private static int? GetVariantFlags(SkyObjectEntry entry) => TryParseVariantId(entry.VariantId) >> 8;

    private static List<SkyObjectEntry> DedupeAndOrderVariants(IEnumerable<SkyObjectEntry> entries)
        => [.. entries
            .GroupBy(e => e.VariantId)
            .Select(g => g.First())
            .OrderBy(e => TryParseVariantId(e.VariantId) ?? ushort.MinValue)];

    private static SkyObjectDatabase LoadDatabase()
    {
        var assembly = typeof(SkylanderRepository).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith("database.jsonc", StringComparison.OrdinalIgnoreCase));

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{resourceName}' not found.");

        return JsonSerializer.Deserialize(stream, SkyObjectDatabaseJsonContext.Default.SkyObjectDatabase)
            ?? throw new InvalidOperationException("Failed to deserialize the Skylander database.");
    }

    private static ushort? TryParseVariantId(string? variantId)
    {
        if (variantId is null)
            return null;

        var hex = variantId.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? variantId[2..] : variantId;
        return ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private sealed class CatalogIndices(
        IReadOnlyDictionary<ushort, List<SkyObjectEntry>> variantsByCharacter,
        IReadOnlyDictionary<ushort, SkyObject> groups,
        IReadOnlyDictionary<SkyObjectType, List<SkyObjectEntry>> entriesByType,
        IReadOnlyList<SkyHatEntry> allHats,
        IReadOnlyList<SkyObjectGameData> games)
    {
        public IReadOnlyDictionary<ushort, List<SkyObjectEntry>> VariantsByCharacter { get; } = variantsByCharacter;
        public IReadOnlyDictionary<ushort, SkyObject> Groups { get; } = groups;
        public IReadOnlyDictionary<SkyObjectType, List<SkyObjectEntry>> EntriesByType { get; } = entriesByType;
        public IReadOnlyList<SkyHatEntry> AllHats { get; } = allHats;
        public IReadOnlyList<SkyObjectGameData> Games { get; } = games;
    }
}
