using System.Collections.ObjectModel;
using System.Text.RegularExpressions;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The figures of a game, with filters, a search and a selection for controllers.</summary>
public sealed partial class SkylanderListViewModel : ObservableObject
{
    private readonly IFigureService _figureService;
    private readonly ISkyAssetService _assetService;
    private readonly SkylanderPortalViewModel _portal;
    private IReadOnlyList<SkylanderItemViewModel> _items = [];

    /// <param name="figureService">Provides the figures.</param>
    /// <param name="assetService">Provides the symbols of the filters.</param>
    /// <param name="portal">The portal that figures are put on.</param>
    public SkylanderListViewModel(IFigureService figureService, ISkyAssetService assetService, SkylanderPortalViewModel portal)
    {
        _figureService = figureService;
        _assetService = assetService;
        _portal = portal;
        portal.FiguresChanged += UpdatePlaced;
    }

    /// <summary>The filters by element.</summary>
    [ObservableProperty]
    public partial FilterGroupViewModel Elements { get; private set; } = new([]);

    /// <summary>The filters by type and subtype.</summary>
    [ObservableProperty]
    public partial FilterGroupViewModel Kinds { get; private set; } = new([]);

    /// <summary>The cards that match the filters and the search.</summary>
    public ObservableCollection<SkylanderItemViewModel> VisibleItems { get; } = [];

    /// <summary>The text to search for.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>Whether the filters or the search can hide figures.</summary>
    public bool IsFiltered => Elements.HasSelection || Kinds.HasSelection || SearchText.Trim().Length > 0;

    public bool HasNoMatches => VisibleItems.Count == 0;

    /// <summary>How many cards are visible, as text.</summary>
    public string Summary => IsFiltered ? $"{VisibleItems.Count} of {_items.Count} figures" : $"{_items.Count} figures";

    /// <summary>The card that is selected with a controller, or <see langword="null"/> while none is in use.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNavigating))]
    public partial SkylanderItemViewModel? HighlightedItem { get; private set; }

    /// <summary>Whether a controller is in use.</summary>
    public bool IsNavigating => HighlightedItem is not null;

    /// <summary>How many cards fit next to each other. Set by the view.</summary>
    public int ColumnCount { get; set; } = 1;

    /// <summary>Shows the figures of <paramref name="game"/>.</summary>
    public void Load(SkylanderGame game)
    {
        var isNavigating = IsNavigating;
        _items = [.. _figureService.GetFigures(game).Select(group => new SkylanderItemViewModel(group, _portal))];

        Elements = CreateElementFilters();
        Kinds = CreateKindFilters();
        Elements.Changed += Refresh;
        Kinds.Changed += Refresh;

        HighlightedItem = null;
        Refresh();
        if (isNavigating)
            StartNavigation();
    }

    /// <summary>Selects the first card, so that a controller can take over.</summary>
    /// <returns>Whether there is a card to select.</returns>
    public bool StartNavigation()
    {
        HighlightedItem = VisibleItems.FirstOrDefault();
        return IsNavigating;
    }

    /// <summary>Ends the use of a controller.</summary>
    public void StopNavigation() => HighlightedItem = null;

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
            ControllerAction.MoveUp => -ColumnCount,
            ControllerAction.MoveDown => ColumnCount,
            _ => 0,
        };
        var index = VisibleItems.IndexOf(HighlightedItem) + offset;
        if (index >= 0)
            HighlightedItem = VisibleItems[Math.Min(index, VisibleItems.Count - 1)];
    }

    /// <summary>Places the selected figure on the portal, or removes it if it is already there.</summary>
    public Task ToggleHighlightedAsync()
        => HighlightedItem is { } item ? _portal.ToggleAsync(item.Entry) : Task.CompletedTask;

    /// <summary>Drops all filters and the search.</summary>
    [RelayCommand]
    private void ShowAll()
    {
        SearchText = string.Empty;
        Elements.Clear();
        Kinds.Clear();
    }

    private FilterGroupViewModel CreateElementFilters()
        => new([.. _items.Select(item => item.Entry.Element).OfType<SkylanderElement>().Distinct()
            .OrderBy(element => element.ToString(), StringComparer.Ordinal)
            .Select(element => new FilterTagViewModel(element.ToString(), _assetService.GetElementSymbol(element), entry => entry.Element == element))]);

    // Figures without a subtype are named after their type.
    private FilterGroupViewModel CreateKindFilters()
        => new([.. _items.Select(item => (item.Entry.Type, SubType: item.Entry.SubTypeTag)).Distinct()
            .OrderBy(kind => kind.Type)
            .ThenBy(kind => kind.SubType, StringComparer.Ordinal)
            .Select(kind => new FilterTagViewModel(
                GetKindName(kind.SubType ?? kind.Type.ToString()),
                kind.SubType is null ? _assetService.GetTypeSymbol(kind.Type) : _assetService.GetSubTypeSymbol(kind.SubType),
                entry => entry.Type == kind.Type && entry.SubTypeTag == kind.SubType))]);

    private static string GetKindName(string kind)
        => kind == nameof(SkylanderSubType.Swappable) ? "SWAP Force" : WordBoundary.Replace(kind, " ");

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex WordBoundary { get; }

    private void Refresh()
    {
        var search = SearchText.Trim();
        var matches = _items
            .Where(item => item.Search(search))
            .Where(item => Elements.Matches(item.Entry) && Kinds.Matches(item.Entry))
            .ToList();

        ShowOnly(matches);
        if (HighlightedItem is not null && !matches.Contains(HighlightedItem))
            StartNavigation();
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(HasNoMatches));
        OnPropertyChanged(nameof(Summary));
    }

    // Cards that stay visible are kept, because creating all of them again for every typed letter is slow.
    private void ShowOnly(IReadOnlyList<SkylanderItemViewModel> items)
    {
        foreach (var item in VisibleItems.Except(items).ToList())
            VisibleItems.Remove(item);

        for (var i = 0; i < items.Count; i++)
        {
            if (i == VisibleItems.Count || VisibleItems[i] != items[i])
                VisibleItems.Insert(i, items[i]);
        }
    }

    private void UpdatePlaced()
    {
        foreach (var item in _items)
            item.UpdatePlaced();
    }

    partial void OnSearchTextChanged(string value) => Refresh();

    partial void OnHighlightedItemChanged(SkylanderItemViewModel? oldValue, SkylanderItemViewModel? newValue)
    {
        if (oldValue is not null)
            oldValue.IsHighlighted = false;
        if (newValue is not null)
            newValue.IsHighlighted = true;
    }
}
