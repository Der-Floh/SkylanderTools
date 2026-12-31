using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureContentServ;

namespace VirtualSkylanderPortal.Service.FigureServ;

/// <inheritdoc cref="IFigureService"/>
/// <summary>Creates the service over the catalog and the shared artwork.</summary>
/// <param name="repository">The catalog.</param>
/// <param name="assetService">Finds the pictures.</param>
/// <param name="contentService">Tells how far the figures have come, and who is inside of them.</param>
public sealed class FigureService(ISkylanderRepository repository, ISkyAssetService assetService, IFigureContentService contentService) : IFigureService
{
    private const string SeriesTag = "Series ";
    private const string EmptyTrap = "Empty";

    /// <inheritdoc/>
    public IReadOnlyList<GameInfo> Games { get; } = [.. repository.Games.Select(data => new GameInfo(data.Game, data.Game.Title, assetService.GetGameSymbol(data.Game)))];

    /// <inheritdoc/>
    public IReadOnlyList<FigureGroup> GetFigures(SkylanderGame game, bool withOlder = false)
        => CreateGroups(game, Games.Where(info => info.Game == game || (withOlder && info.Game < game)).SelectMany(info => GetPlayableEntries(info.Game))
            .Where(entry => entry is not SkylanderEntry { Half: SwapForceHalf.Bottom })
            .Select(entry => entry is SkylanderEntry { Half: SwapForceHalf.Top } top ? DescribeWhole(top) : DescribeWithProgress(entry, game)));

    /// <inheritdoc/>
    public IReadOnlyList<FigureGroup> GetHalves(SwapForceHalf half, SwapForceFigure figure)
        => CreateGroups(SkylanderGame.SwapForce, GetPlayableEntries(SkylanderGame.SwapForce).OfType<SkylanderEntry>()
            .Where(entry => entry.Half == half)
            .Select(entry => Describe(figure.With(entry), entry) with { Progress = contentService.Get(entry) }));

    /// <inheritdoc/>
    public FigureItem Describe(IReadOnlyList<LoadedFigure> chips, bool isFromApp)
    {
        var entries = chips.Select(chip => repository.FindEntry(chip.CharacterId, chip.Variant)).ToList();
        return entries[0] switch
        {
            null => new FigureItem(null, $"Unknown (ID {chips[0].CharacterId})", assetService.GetFigurePicture(null)),
            SkylanderEntry { Half: not null } half => Describe(entries.OfType<SkylanderEntry>().Aggregate(SwapForceFigure.From(half), (figure, other) => figure.With(other)), half),
            var entry => isFromApp ? DescribeWithProgress(entry, entry.Game) : Describe(entry, entry.Game),
        };
    }

    private IEnumerable<SkyObjectEntry> GetPlayableEntries(SkylanderGame game)
        => repository.Games.Single(data => data.Game == game).Entries.Where(entry => entry.Id is not null && entry.VariantNumber is not null && entry.Existence.IsPlayable);

    private static IReadOnlyList<FigureGroup> CreateGroups(SkylanderGame game, IEnumerable<FigureItem> figures)
        => [.. figures
            .GroupBy(figure => (figure.Entry!.Type, GetCharacterName(figure.Entry, game), Imaginator: IsImaginator(figure) ? figure.Entry : null))
            .Select(variants => CreateGroup([.. variants.OrderBy(variant => variant.Entry!.VariantNumber).ThenBy(variant => variant.Entry!.Id)]))
            .OrderBy(group => group.DefaultVariant.Entry!.Type)
            .ThenBy(group => group.DefaultVariant.Entry!.Element?.ToString(), StringComparer.OrdinalIgnoreCase)
            .ThenByDescending(group => IsImaginator(group.DefaultVariant))
            .ThenBy(group => group.DefaultVariant.Entry!.Id)];

    private static bool IsImaginator(FigureItem figure) => figure is { Entry: CreationCrystalEntry, Content: not null };

    private static FigureGroup CreateGroup(IReadOnlyList<FigureItem> variants)
    {
        var latestGame = variants.Max(variant => variant.Entry!.Game);
        var defaultVariant = PickDefaultVariant([.. variants.Select(variant => variant.Entry!).Where(entry => entry.Game == latestGame)]);
        return new FigureGroup(variants, variants.Single(variant => variant.Entry == defaultVariant));
    }

    private FigureItem Describe(SkyObjectEntry entry, SkylanderGame? game)
    {
        var name = GetCharacterName(entry, game);
        return new FigureItem(entry, name, assetService.GetFigurePicture(entry), GetVersion(entry, name));
    }

    private FigureItem DescribeWithProgress(SkyObjectEntry entry, SkylanderGame? game)
    {
        var figure = Describe(entry, game) with { Progress = contentService.Get(entry) };
        return entry switch
        {
            TrapEntry => figure with { Details = figure.Content?.Name ?? EmptyTrap },
            CreationCrystalEntry when figure.Content is { } content => figure with { Name = content.Name, Version = null, Details = content.Details },
            _ => figure,
        };
    }

    // In Spyro's Adventure, variants such as "Legendary" are characters of their own, so only the full name
    // tells them apart. Later games keep them as variants of one character.
    private static string GetCharacterName(SkyObjectEntry entry, SkylanderGame? game)
        => (game == SkylanderGame.SpyrosAdventure ? entry.DisplayName : entry.BaseName) ?? $"Unknown (ID {entry.Id})";

    // The names of traps, and those in Spyro's Adventure, tell the version already.
    private static string? GetVersion(SkyObjectEntry entry, string name)
        => entry.Variants.Where(tag => !name.Contains(tag, StringComparison.Ordinal)).ToList() is { Count: > 0 } tags ? string.Join(" ", tags) : null;

    private FigureItem DescribeWhole(SkylanderEntry top)
    {
        var name = top.WholeBaseName ?? $"Unknown (ID {top.Id})";
        var bottom = repository.FindEntry((ushort)top.OtherHalfId!, top.VariantNumber!.Value) as SkylanderEntry;
        return new FigureItem(top, name, assetService.GetPortrait(top), GetVersion(top, name), SwapForce: new SwapForceFigure(top, bottom), Progress: contentService.Get(top));
    }

    // Special versions of the halves have no pictures of their own, so here only the full name tells them apart.
    private FigureItem Describe(SwapForceFigure figure, SkylanderEntry half)
        => new(half, figure.Name ?? $"Unknown (ID {half.Id})", assetService.GetSwapForcePicture(figure), Details: GetSwapSkillAndVersion(half), SwapForce: figure);

    private static string? GetSwapSkillAndVersion(SkylanderEntry half)
        => half.SwapSkill is { } skill ? string.Join(" · ", [skill.ToString(), .. half.Variants]) : null;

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
