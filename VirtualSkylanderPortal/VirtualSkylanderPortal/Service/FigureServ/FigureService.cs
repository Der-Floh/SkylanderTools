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
    public IReadOnlyList<GameInfo> Games { get; } = [.. repository.Games.Select(data => new GameInfo(data.Game, data.Game.Title, assetService.GetGameSymbol(data.Game)))];

    /// <inheritdoc/>
    public IReadOnlyList<FigureGroup> GetFigures(SkylanderGame game)
        => CreateGroups(GetPlayableEntries(game).Where(entry => entry is not SkylanderEntry { Half: SwapForceHalf.Bottom }),
            entry => entry is SkylanderEntry { Half: SwapForceHalf.Top } top ? DescribeWhole(top) : Describe(entry));

    /// <inheritdoc/>
    public IReadOnlyList<FigureGroup> GetHalves(SwapForceHalf half, SwapForceFigure figure)
        => CreateGroups(GetPlayableEntries(SkylanderGame.SwapForce).OfType<SkylanderEntry>().Where(entry => entry.Half == half),
            entry => Describe(figure.With(entry), entry));

    /// <inheritdoc/>
    public FigureItem Describe(IReadOnlyList<LoadedFigure> chips)
    {
        var entries = chips.Select(chip => repository.FindEntry(chip.CharacterId, chip.Variant)).ToList();
        return entries[0] switch
        {
            null => new FigureItem(null, $"Unknown (ID {chips[0].CharacterId})", assetService.GetFigurePicture(null)),
            SkylanderEntry { Half: not null } half => Describe(entries.OfType<SkylanderEntry>().Aggregate(SwapForceFigure.From(half), (figure, other) => figure.With(other)), half),
            var entry => Describe(entry),
        };
    }

    private IEnumerable<SkyObjectEntry> GetPlayableEntries(SkylanderGame game)
        => repository.Games.Single(data => data.Game == game).Entries.Where(entry => entry.Id is not null && entry.VariantNumber is not null && entry.Existence.IsPlayable);

    private static IReadOnlyList<FigureGroup> CreateGroups<TEntry>(IEnumerable<TEntry> entries, Func<TEntry, FigureItem> describe) where TEntry : SkyObjectEntry
        => [.. entries
            .GroupBy(entry => (entry.Type, GetCharacterName(entry)))
            .Select(variants => CreateGroup([.. variants.OrderBy(variant => variant.VariantNumber).ThenBy(variant => variant.Id).Select(describe)]))
            .OrderBy(group => group.DefaultVariant.Entry!.Type)
            .ThenBy(group => group.DefaultVariant.Entry!.Element?.ToString(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(group => group.DefaultVariant.Entry!.Id)];

    private static FigureGroup CreateGroup(IReadOnlyList<FigureItem> variants)
    {
        var defaultVariant = PickDefaultVariant([.. variants.Select(variant => variant.Entry!)]);
        return new FigureGroup(variants, variants.Single(variant => variant.Entry == defaultVariant));
    }

    private FigureItem Describe(SkyObjectEntry entry) => new(entry, GetCharacterName(entry), assetService.GetFigurePicture(entry));

    // In Spyro's Adventure, variants such as "Legendary" are characters of their own, so only the full name
    // tells them apart. Later games keep them as variants of one character.
    private static string GetCharacterName(SkyObjectEntry entry)
        => (entry.Game == SkylanderGame.SpyrosAdventure ? entry.DisplayName : entry.BaseName) ?? $"Unknown (ID {entry.Id})";

    private FigureItem DescribeWhole(SkylanderEntry top)
    {
        var bottom = repository.FindEntry((ushort)top.OtherHalfId!, top.VariantNumber!.Value) as SkylanderEntry;
        return new FigureItem(top, top.WholeBaseName ?? $"Unknown (ID {top.Id})", assetService.GetPortrait(top), new SwapForceFigure(top, bottom));
    }

    // Special versions of the halves have no pictures of their own, so here only the full name tells them apart.
    private FigureItem Describe(SwapForceFigure figure, SkylanderEntry half)
        => new(half, figure.Name ?? $"Unknown (ID {half.Id})", assetService.GetSwapForcePicture(figure), figure);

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
