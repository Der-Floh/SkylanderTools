using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.PortalServ;

namespace VirtualSkylanderPortal.Service.FigureServ;

/// <inheritdoc cref="IFigureService"/>
/// <summary>Creates the service over the catalog and the shared artwork.</summary>
/// <param name="repository">The catalog.</param>
/// <param name="assetService">Finds the pictures.</param>
/// <param name="store">Knows the files of the figures.</param>
/// <param name="contentService">Tells how far the figures have come, and who is inside of them.</param>
public sealed class FigureService(ISkylanderRepository repository, ISkyAssetService assetService, IVirtualFigureStore store, IFigureContentService contentService) : IFigureService
{
    private const string SeriesTag = "Series ";
    private const string EmptyTrap = "Empty";

    /// <inheritdoc/>
    public IReadOnlyList<GameInfo> Games { get; } = [.. repository.Games.Select(data => new GameInfo(data.Game, data.Game.Title, assetService.GetGameSymbol(data.Game)))];

    /// <inheritdoc/>
    public IReadOnlyList<FigureGroup> GetFigures(SkylanderGame game, bool withOlder = false)
        => CreateGroups(game, Games.Where(info => info.Game == game || (withOlder && info.Game < game)).SelectMany(info => GetEntries(info.Game))
            .Where(entry => entry is not SkylanderEntry { Half: SwapForceHalf.Bottom })
            .SelectMany(entry => entry is SkylanderEntry { Half: SwapForceHalf.Top } top ? DescribeWhole(top) : DescribeChips(entry, chip => DescribeWithProgress(chip, game))));

    /// <inheritdoc/>
    public IReadOnlyList<FigureGroup> GetHalves(SwapForceHalf half, FigureItem figure)
    {
        var otherHalf = figure.Chips.FirstOrDefault(chip => chip.Entry is SkylanderEntry entry && entry.Half != half);
        return CreateGroups(SkylanderGame.SwapForce, GetEntries(SkylanderGame.SwapForce).OfType<SkylanderEntry>()
            .Where(entry => entry.Half == half)
            .SelectMany(entry => DescribeChips(entry, chip => DescribeHalf(chip, otherHalf) with { Progress = contentService.Get(chip) })));
    }

    /// <inheritdoc/>
    public FigureItem Describe(PlacedFigure figure) => figure.Chips[0] switch
    {
        { Chip: null } unknown => new FigureItem(null, $"Unknown (ID {unknown.Loaded.CharacterId})", assetService.GetFigurePicture(null)),
        { Chip: { Entry: SkylanderEntry { Half: not null } } half } => DescribeHalf(half, figure.Chips.Skip(1).FirstOrDefault()?.Chip),
        { Chip: { } chip } => figure.IsFromApp ? DescribeWithProgress(chip, chip.Entry.Game) : Describe(chip, chip.Entry.Game),
    };

    private IEnumerable<SkyObjectEntry> GetEntries(SkylanderGame game)
        => repository.Games.Single(data => data.Game == game).Entries
            .Where(entry => entry.Id is not null && entry.VariantNumber is not null && (entry.Existence.IsPlayable || store.HasFile(entry)));

    private static IReadOnlyList<FigureGroup> CreateGroups(SkylanderGame game, IEnumerable<FigureItem> figures)
        => [.. figures
            .GroupBy(figure => (figure.Entry!.Type, GetCharacterName(figure.Entry, game), Imaginator: IsImaginator(figure) ? figure.Chip : null))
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
        return new FigureGroup(variants, variants.First(variant => variant.Entry == defaultVariant));
    }

    private IEnumerable<FigureItem> DescribeChips(SkyObjectEntry entry, Func<FigureChip, FigureItem> describe)
    {
        var chips = store.GetChips(entry);
        return chips.Zip(CreateLabels(chips), (chip, label) => describe(chip) is var figure && IsImaginator(figure) ? figure : figure with { Label = label });
    }

    private IEnumerable<FigureItem> DescribeWhole(SkylanderEntry top)
    {
        var name = top.WholeBaseName ?? $"Unknown (ID {top.Id})";
        var bottoms = repository.FindEntry((ushort)top.OtherHalfId!, top.VariantNumber!.Value) is { } bottom ? store.GetChips(bottom) : [];
        return DescribeChips(top, chip => new FigureItem(
            chip,
            name,
            assetService.GetPortrait(top),
            GetVersion(top, name),
            OtherHalf: bottoms.FirstOrDefault(other => other.Suffix == chip.Suffix) ?? bottoms.FirstOrDefault(),
            Progress: contentService.Get(chip)));
    }

    // Special versions of the halves have no pictures of their own. The name of the figure only tells that of its top.
    private FigureItem DescribeHalf(FigureChip chip, FigureChip? otherHalf)
    {
        var half = (SkylanderEntry)chip.Entry;
        var figure = SwapForceFigure.From(new[] { half, otherHalf?.Entry }.OfType<SkylanderEntry>());
        return new FigureItem(
            chip,
            figure.Name ?? $"Unknown (ID {half.Id})",
            assetService.GetSwapForcePicture(figure),
            half.Half is SwapForceHalf.Bottom ? FigureItem.Join(" ", half.Variants) : null,
            Details: half.SwapSkill?.ToString(),
            OtherHalf: otherHalf);
    }

    private FigureItem Describe(FigureChip chip, SkylanderGame? game)
    {
        var name = GetCharacterName(chip.Entry, game);
        return new FigureItem(chip, name, assetService.GetFigurePicture(chip.Entry), GetVersion(chip.Entry, name));
    }

    private FigureItem DescribeWithProgress(FigureChip chip, SkylanderGame? game)
    {
        var figure = Describe(chip, game) with { Progress = contentService.Get(chip) };
        return chip.Entry switch
        {
            TrapEntry => figure with { Details = figure.Content?.Name ?? EmptyTrap },
            CreationCrystalEntry when figure.Content is { } content => figure with { Name = content.Name, Version = null, Details = content.Details },
            _ => figure,
        };
    }

    // The name of a file tells the most, unless it is only a number. Files with the same name are in different folders.
    private IReadOnlyList<string?> CreateLabels(IReadOnlyList<FigureChip> chips)
    {
        if (chips.Count == 1)
            return [null];

        var nicknames = chips.Select(chip => contentService.Get(chip)?.Nickname).ToList();
        var labels = chips.Zip(nicknames, (chip, nickname) => nickname is not null && nicknames.Count(other => other == nickname) == 1 && FigureFileName.IsNumber(chip.Suffix) ? $"({nickname})" : chip.Suffix).ToList();
        return [.. chips.Zip(labels, (chip, label) => labels.Count(other => other == label) == 1 ? label : FigureItem.Join(" ", label, GetSubfolder(chip)))];
    }

    private string? GetSubfolder(FigureChip chip)
        => Path.GetRelativePath(store.Folder, Path.GetDirectoryName(chip.File!)!) is var folder && folder != "." ? $"({folder})" : null;

    // In Spyro's Adventure, variants such as "Legendary" are characters of their own, so only the full name
    // tells them apart. Later games keep them as variants of one character.
    private static string GetCharacterName(SkyObjectEntry entry, SkylanderGame? game)
        => (game == SkylanderGame.SpyrosAdventure ? entry.DisplayName : entry.BaseName) ?? $"Unknown (ID {entry.Id})";

    // The names of traps, and those in Spyro's Adventure, tell the version already.
    private static string? GetVersion(SkyObjectEntry entry, string name)
        => FigureItem.Join(" ", entry.Variants.Where(tag => !name.Contains(tag, StringComparison.Ordinal)));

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
