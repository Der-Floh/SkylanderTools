using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Extensions;

namespace SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;

/// <inheritdoc cref="IFigureCatalogService"/>
/// <summary>Creates the service over the catalog and the shared artwork.</summary>
/// <param name="repository">The catalog.</param>
/// <param name="assetService">Finds the pictures.</param>
public sealed class FigureCatalogService(ISkylanderRepository repository, ISkyAssetService assetService) : IFigureCatalogService
{
    private const string NotAvailable = "N/A";
    private const string LightCoreTag = "LightCore";
    private const int PathLength = 3;
    private const int SwapForceHalfPathLength = 2;

    /// <inheritdoc/>
    public FigureInfo GetInfo(SkyFile file)
    {
        var entry = file.Entry;
        return new FigureInfo(
            Name: entry?.DisplayName ?? $"Unknown (ID {file.CharacterId})",
            IconPath: assetService.GetFigureIcon(entry),
            Element: entry?.Element?.ToString() ?? NotAvailable,
            ElementIconPath: entry?.Element is { } element ? assetService.GetElementIcon(element) : null,
            Series: entry?.Game?.DisplayName ?? NotAvailable,
            Variant: entry?.Variants is { Count: > 0 } variants ? string.Join(", ", variants) : "None",
            IsCorrupted: !file.IsChecksumValid);
    }

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetHats(SkylanderGame? upToGame = null)
        => [new FigureOption(0, "No Hat"), .. repository.GetHats(upToGame).Select(hat => CreateOption(hat.Id, hat.DisplayName, assetService.GetHatIcon))];

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetTrinkets()
        => CreateOptions(repository.GetTrinkets(), assetService.GetTrinketIcon);

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetVillains()
        => [new FigureOption(0, "None"), .. repository.GetVillains()
            .Select(villain => CreateOption(villain.Id, villain.DisplayName, assetService.GetVillainIcon))
            .OrderBy(villain => villain.Name, StringComparer.OrdinalIgnoreCase)];

    /// <inheritdoc/>
    public IReadOnlyList<FigureOption> GetBattleClasses() => CreateOptions(repository.GetBattleClasses());

    /// <inheritdoc/>
    public VehicleOptions GetVehicleOptions()
    {
        var cosmetics = repository.GetVehicleCosmetics();
        return new VehicleOptions(
            CreateOptions(cosmetics.Decoration),
            CreateOptions(cosmetics.Topper),
            CreateOptions(cosmetics.Neon),
            CreateOptions(cosmetics.Shout));
    }

    /// <inheritdoc/>
    public IReadOnlyList<HeroicChallengeInfo> GetHeroicChallenges()
        => [.. repository.GetHeroicChallenges().Select(challenge => new HeroicChallengeInfo(
            challenge.ToString(),
            assetService.GetFigureIcon(repository.FindEntry((ushort)challenge.Id)),
            challenge.Bit))];

    /// <inheritdoc/>
    public UpgradeTreeShape GetUpgradeTreeShape(SkyObjectEntry? entry) => entry switch
    {
        SkylanderEntry { SubType: SkylanderSubType.Sensei or SkylanderSubType.Villain }
            => new UpgradeTreeShape(PathLength, ExtraAbility.SkyChi),
        SkylanderEntry { SubType: SkylanderSubType.Swappable }
            => new UpgradeTreeShape(SwapForceHalfPathLength, HasWowPow(entry) ? ExtraAbility.WowPow : null),
        _ => new UpgradeTreeShape(PathLength, HasWowPow(entry) ? ExtraAbility.WowPow : null),
    };

    // Only Skylanders that return in a later game got a Wow Pow, and none of the LightCore figures did.
    private bool HasWowPow(SkyObjectEntry? entry)
        => entry?.BaseName is { } baseName
            && !entry.Variants.Contains(LightCoreTag)
            && repository.Games.Any(game => game.Game == entry.Game && game.SupportsWowPow)
            && repository.FindFirstGame(baseName) < entry.Game;

    private static IReadOnlyList<FigureOption> CreateOptions(IEnumerable<NamedCatalogEntry> entries, Func<int, string?>? findIcon = null)
        => [.. entries.Select(entry => CreateOption(entry.Id, entry.DisplayName, findIcon))];

    private static FigureOption CreateOption(int? id, string? name, Func<int, string?>? findIcon = null)
        => new(id ?? 0, name ?? $"#{id}", findIcon?.Invoke(id ?? 0));
}
