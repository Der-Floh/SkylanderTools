using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.Service.FigureServ;

/// <inheritdoc cref="IFigureService"/>
/// <summary>Creates the service over the catalog and the shared artwork.</summary>
/// <param name="repository">The catalog.</param>
/// <param name="assetService">Finds the pictures.</param>
public sealed class FigureService(ISkylanderRepository repository, ISkyAssetService assetService) : IFigureService
{
    private const string SeriesTag = "Series ";

    /// <inheritdoc/>
    public IReadOnlyList<GameInfo> Games { get; } = [.. repository.Games.Select(data => CreateInfo(data.Game, assetService))];

    /// <inheritdoc/>
    public IReadOnlyList<FigureGroup> GetFigures(SkylanderGame game)
        => [.. repository.Games.Single(data => data.Game == game).Entries
            .Where(entry => entry.Id is not null && entry.VariantNumber is not null && entry.Existence.IsPlayable)
            .GroupBy(entry => entry.Id)
            .Select(variants => CreateGroup([.. variants.OrderBy(variant => variant.VariantNumber)]))
            .OrderBy(group => group.DefaultVariant.Entry!.Type)
            .ThenBy(group => group.DefaultVariant.Entry!.Element?.ToString(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.DefaultVariant.Entry!.Id)];

    /// <inheritdoc/>
    public FigureItem Describe(LoadedFigure figure)
        => repository.FindEntry(figure.CharacterId, figure.Variant) is { } entry
            ? Describe(entry)
            : new FigureItem(null, $"Unknown (ID {figure.CharacterId})", assetService.GetFigurePicture(null));

    private static GameInfo CreateInfo(SkylanderGame game, ISkyAssetService assetService) => game switch
    {
        SkylanderGame.SpyrosAdventure => new(game, "Spyro’s Adventure", assetService.GetTypeSymbol(SkyObjectType.Skylander)),
        SkylanderGame.Giants => new(game, "Giants", assetService.GetSubTypeSymbol(nameof(SkylanderSubType.Giant))),
        SkylanderGame.SwapForce => new(game, "SWAP Force", assetService.GetSubTypeSymbol(nameof(SkylanderSubType.Swappable))),
        SkylanderGame.TrapTeam => new(game, "Trap Team", assetService.GetTypeSymbol(SkyObjectType.Trap)),
        SkylanderGame.Superchargers => new(game, "SuperChargers", assetService.GetTypeSymbol(SkyObjectType.Vehicle)),
        SkylanderGame.Imaginators => new(game, "Imaginators", assetService.GetSubTypeSymbol(nameof(SkylanderSubType.Sensei))),
        _ => throw new NotSupportedException($"Unsupported game: {game}"),
    };

    private FigureGroup CreateGroup(IReadOnlyList<SkyObjectEntry> variants)
    {
        var items = variants.Select(Describe).ToList();
        var defaultVariant = PickDefaultVariant(variants);
        return new FigureGroup(items, items.Single(item => item.Entry == defaultVariant));
    }

    // In Spyro's Adventure, variants such as "Legendary" are characters of their own, so only the full name
    // tells them apart. Later games keep them as variants of one character.
    private FigureItem Describe(SkyObjectEntry entry)
    {
        var name = entry.Game == SkylanderGame.SpyrosAdventure ? entry.DisplayName : entry.BaseName;
        return new FigureItem(entry, name ?? $"Unknown (ID {entry.Id})", assetService.GetFigurePicture(entry));
    }

    // A returning Skylander is known as its latest series, although plainer variants have lower ids.
    private static SkyObjectEntry PickDefaultVariant(IReadOnlyList<SkyObjectEntry> variants)
        => variants.Where(variant => GetSeries(variant) > 0).OrderByDescending(GetSeries).FirstOrDefault()
            ?? variants.FirstOrDefault(variant => variant.Variants.Count == 0)
            ?? variants[0];

    private static int GetSeries(SkyObjectEntry entry)
        => entry.Variants
            .Where(tag => tag.StartsWith(SeriesTag, StringComparison.OrdinalIgnoreCase))
            .Select(tag => int.TryParse(tag[SeriesTag.Length..], out var series) ? series : 0)
            .FirstOrDefault();
}
