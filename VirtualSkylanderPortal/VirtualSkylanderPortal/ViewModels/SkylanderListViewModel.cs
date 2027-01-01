using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Text.RegularExpressions;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Extensions;
using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The figures of a game or the halves to pick from, with filters, a search and a selection for controllers.</summary>
public sealed partial class SkylanderListViewModel : ObservableObject, IDisposable
{
    private readonly ISkyAssetService _assetService;
    private readonly IFigureTarget _target;
    private readonly FigureSearchViewModel _search;
    private readonly FigureCopiesViewModel? _copies;
    private IReadOnlyList<SkylanderItemViewModel> _items;
    private SkylanderItemViewModel? _lastHighlightedItem;

    /// <param name="figures">The figures to list.</param>
    /// <param name="target">What the cards of the figures are for.</param>
    /// <param name="assetService">Provides the symbols of the filters.</param>
    /// <param name="search">The search that narrows the list down.</param>
    /// <param name="olderFigures">The switch for figures of earlier games, or <see langword="null"/> if there are none.</param>
    /// <param name="copies">Creates and deletes figures of the same kind, or <see langword="null"/> if the list isn't for that.</param>
    public SkylanderListViewModel(
        IReadOnlyList<FigureGroup> figures,
        IFigureTarget target,
        ISkyAssetService assetService,
        FigureSearchViewModel search,
        OlderFiguresViewModel? olderFigures,
        FigureCopiesViewModel? copies)
    {
        _assetService = assetService;
        _target = target;
        _search = search;
        _copies = copies;
        _items = [.. figures.Select(group => new SkylanderItemViewModel(group, target, copies))];
        OlderFigures = olderFigures;
        Elements = new FilterGroupViewModel(CreateElementFilters());
        Kinds = new FilterGroupViewModel(CreateKindFilters());
        Refresh();

        Elements.Changed += Refresh;
        Kinds.Changed += Refresh;
        search.PropertyChanged += OnSearchChanged;
        target.FiguresChanged += UpdatePlaced;
    }

    /// <summary>The swap that the list is for, or <see langword="null"/> if it is that of a game.</summary>
    public HalfSwapViewModel? Swap => _target as HalfSwapViewModel;

    /// <summary>Whether this is the list that is shown.</summary>
    [ObservableProperty]
    public partial bool IsShown { get; private set; } = true;

    /// <summary>The switch for figures of earlier games, or <see langword="null"/> if there are none.</summary>
    public OlderFiguresViewModel? OlderFigures { get; }

    /// <summary>The filters by element.</summary>
    public FilterGroupViewModel Elements { get; }

    /// <summary>The filters by type and subtype.</summary>
    public FilterGroupViewModel Kinds { get; }

    /// <summary>The cards that match the filters and the search.</summary>
    [ObservableProperty]
    public partial ObservableCollection<SkylanderItemViewModel> VisibleItems { get; private set; } = [];

    /// <summary>Whether the filters or the search can hide figures.</summary>
    public bool IsFiltered => Elements.HasSelection || Kinds.HasSelection || SearchText.Length > 0;

    public bool HasNoMatches => VisibleItems.Count == 0;

    /// <summary>How many cards are visible, or how many there are and how many of them were used before, as text.</summary>
    public string Summary => IsFiltered ? $"{VisibleItems.Count} of {_items.Count} {ItemName}" : $"{_items.Count} {ItemName}{UsedSummary}";

    /// <summary>The card that is selected with a controller, or <see langword="null"/> while none is in use.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNavigating))]
    public partial SkylanderItemViewModel? HighlightedItem { get; private set; }

    /// <summary>Whether a controller is in use.</summary>
    public bool IsNavigating => HighlightedItem is not null;

    /// <summary>How many cards fit next to each other. Set by the view.</summary>
    public int ColumnCount { get; set; } = 1;

    private string SearchText => _search.Text.Trim();

    private string? UsedSummary => Swap is null && _items.Count(item => item.IsUsed) is > 0 and var count ? $" · {count} used" : null;

    private string ItemName => Swap?.Half switch
    {
        SwapForceHalf.Top => "top halves",
        SwapForceHalf.Bottom => "bottom halves",
        _ => "figures",
    };

    private IEnumerable<SkyObjectEntry> Entries => _items.SelectMany(item => item.Variants).Select(variant => variant.Figure.Entry!);

    /// <summary>Shows what the files of the figures tell now. The cards keep their figures, the filters and the place in the list.</summary>
    /// <param name="figures">The same kinds of figures as before. Those that became a character of their own get a new card.</param>
    public void Update(IReadOnlyList<FigureGroup> figures)
    {
        _items = [.. figures.Select(FindOrCreateCard)];
        VisibleItems.ChangeTo(FindMatches());
        UpdateSummary();
    }

    /// <summary>Lists more or fewer figures than before. The filters and the cards that are still there stay as they are.</summary>
    /// <param name="figures">The figures to list from now on.</param>
    public void Replace(IReadOnlyList<FigureGroup> figures)
    {
        _items = [.. figures.Select(FindOrCreateCard)];
        Elements.Tags = CreateElementFilters();
        Kinds.Tags = CreateKindFilters();
        if (IsShown)
            Refresh();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _search.PropertyChanged -= OnSearchChanged;
        _target.FiguresChanged -= UpdatePlaced;
    }

    /// <summary>Shows the list as it was left, unless other figures match the search now.</summary>
    public void Show()
    {
        IsShown = true;
        Refresh();
    }

    /// <summary>Hides the list, which also ends the use of a controller.</summary>
    public void Hide()
    {
        StopNavigation();
        IsShown = false;
    }

    /// <summary>Selects the card that was selected last, or the first one, so that a controller can take over.</summary>
    /// <returns>Whether there is a card to select.</returns>
    public bool StartNavigation()
    {
        HighlightedItem = VisibleItems.FirstOrDefault(item => item == _lastHighlightedItem) ?? VisibleItems.FirstOrDefault();
        return IsNavigating;
    }

    /// <summary>Ends the use of a controller.</summary>
    public void StopNavigation()
    {
        _lastHighlightedItem = HighlightedItem ?? _lastHighlightedItem;
        HighlightedItem = null;
    }

    /// <summary>Moves the selection of the controller by whole columns or rows.</summary>
    /// <param name="action">The direction.</param>
    public void MoveHighlight(ControllerAction action)
    {
        if (HighlightedItem is null)
            return;

        var offset = action switch
        {
            ControllerAction.MoveLeft => -1,
            ControllerAction.MoveRight => 1,
            ControllerAction.MoveUp or ControllerAction.ScrollUp => -ColumnCount,
            ControllerAction.MoveDown or ControllerAction.ScrollDown => ColumnCount,
            _ => 0,
        };
        var index = VisibleItems.ToList().IndexOf(HighlightedItem) + offset;
        if (index >= 0)
            HighlightedItem = VisibleItems[Math.Min(index, VisibleItems.Count - 1)];
    }

    /// <summary>Does what a click on the selected card would do.</summary>
    public Task ToggleHighlightedAsync()
        => HighlightedItem is { } item ? _target.ToggleAsync(item.Figure) : Task.CompletedTask;

    /// <summary>Drops all filters and the search.</summary>
    [RelayCommand]
    private void ShowAll()
    {
        _search.Text = string.Empty;
        Elements.Clear();
        Kinds.Clear();
    }

    private IReadOnlyList<FilterTagViewModel> CreateElementFilters()
        => [.. Entries.Select(entry => entry.Element).OfType<SkylanderElement>().Distinct()
            .OrderBy(element => element.ToString(), StringComparer.Ordinal)
            .Select(element => new FilterTagViewModel(element, element.ToString(), _assetService.GetElementSymbol(element)))];

    // Figures without a subtype are named after their type.
    private IReadOnlyList<FilterTagViewModel> CreateKindFilters()
        => [.. Entries.Select(GetKind).Distinct()
            .OrderBy(kind => kind.Type)
            .ThenBy(kind => kind.SubType, StringComparer.Ordinal)
            .Select(kind => new FilterTagViewModel(
                kind,
                GetKindName(kind.SubType ?? kind.Type.ToString()),
                kind.SubType is null ? _assetService.GetTypeSymbol(kind.Type) : _assetService.GetSubTypeSymbol(kind.SubType)))];

    private static (SkyObjectType Type, string? SubType) GetKind(SkyObjectEntry entry) => (entry.Type, entry.SubTypeTag);

    private static string GetKindName(string kind)
        => kind == nameof(SkylanderSubType.Swappable) ? "SWAP Force" : WordBoundary.Replace(kind, " ");

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex WordBoundary { get; }

    private SkylanderItemViewModel FindOrCreateCard(FigureGroup group)
    {
        if (_items.FirstOrDefault(item => group.Variants.Any(variant => variant.Chip == item.Figure.Chip)) is not { } card)
            return new SkylanderItemViewModel(group, _target, _copies);

        card.Update(group);
        return card;
    }

    private void Refresh()
    {
        // A new list would start at its top again.
        var matches = FindMatches();
        if (!matches.SequenceEqual(VisibleItems))
            VisibleItems = [.. matches];
        UpdateSummary();
    }

    private IReadOnlyList<SkylanderItemViewModel> FindMatches() => [.. _items.Where(item => item.ShowMatch(IsWanted))];

    private bool IsWanted(FigureItem figure)
        => Elements.Matches(figure.Entry!.Element)
            && Kinds.Matches(GetKind(figure.Entry))
            && new[] { figure.Entry.DisplayName, figure.Name, figure.Label, figure.Details }.Any(name => name?.Contains(SearchText, StringComparison.OrdinalIgnoreCase) == true);

    private void UpdateSummary()
    {
        if (HighlightedItem is not null && !VisibleItems.Contains(HighlightedItem))
            StartNavigation();
        OnPropertyChanged(nameof(HasNoMatches));
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(Summary));
    }

    // A hidden list can't scroll to its top, so it has to wait until it is shown again.
    private void OnSearchChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (IsShown)
            Refresh();
    }

    private void UpdatePlaced()
    {
        foreach (var item in _items)
            item.UpdatePlaced();
    }

    partial void OnHighlightedItemChanged(SkylanderItemViewModel? oldValue, SkylanderItemViewModel? newValue)
    {
        if (oldValue is not null)
            oldValue.IsHighlighted = false;
        if (newValue is not null)
            newValue.IsHighlighted = true;
    }
}
