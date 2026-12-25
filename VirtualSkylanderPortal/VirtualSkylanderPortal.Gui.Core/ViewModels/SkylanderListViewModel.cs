using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>The figures of a game, with filters, a search and a selection for controllers.</summary>
/// <param name="figureService">Provides the figures.</param>
/// <param name="assetService">Provides the symbols of the filters.</param>
/// <param name="portal">The panel that figures are placed on.</param>
public sealed partial class SkylanderListViewModel(IFigureService figureService, ISkyAssetService assetService, SkylanderPortalViewModel portal) : ObservableObject
{
    private IReadOnlyList<SkylanderItemViewModel> _items = [];

    /// <summary>The filters by element, by type and by subtype.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<FilterGroup> FilterGroups { get; private set; } = [];

    /// <summary>The cards that match the filters and the search.</summary>
    public ObservableCollection<SkylanderItemViewModel> VisibleItems { get; } = [];

    /// <summary>The text to search for.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>How many cards are visible, as text.</summary>
    [ObservableProperty]
    public partial string Summary { get; private set; } = string.Empty;

    /// <summary>The card that is selected with a controller, or <see langword="null"/> while none is in use.</summary>
    [ObservableProperty]
    public partial SkylanderItemViewModel? HighlightedItem { get; private set; }

    /// <summary>How many cards fit next to each other. Set by the view.</summary>
    public int ColumnCount { get; set; } = 1;

    /// <summary>Shows the figures of <paramref name="game"/>.</summary>
    public void Load(SkylanderGame game)
    {
        var isNavigating = HighlightedItem is not null;
        _items = [.. figureService.GetFigures(game).Select(group => new SkylanderItemViewModel(group, portal.AddAsync))];

        FilterGroups = [CreateElementFilters(), CreateTypeFilters(), CreateSubTypeFilters()];
        foreach (var tag in FilterGroups.SelectMany(group => group.Tags))
            tag.PropertyChanged += (_, _) => Refresh();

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
        return HighlightedItem is not null;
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
        => HighlightedItem is { } item ? portal.ToggleAsync(item.Entry) : Task.CompletedTask;

    private FilterGroup CreateElementFilters()
        => new([.. _items.Select(item => item.Entry.Element).OfType<SkylanderElement>().Distinct()
            .OrderBy(element => element.ToString())
            .Select(element => new FilterTagViewModel(element.ToString(), assetService.GetElementIcon(element), true, entry => entry.Element == element))]);

    private FilterGroup CreateTypeFilters()
        => new([.. _items.Select(item => item.Entry.Type).Distinct()
            .OrderBy(type => type)
            .Select(type => new FilterTagViewModel(type.ToString(), assetService.GetTypeIcon(type), false, entry => entry.Type == type))]);

    // Only types with several kinds of figures are split up. Figures without a subtype are named after their type.
    private FilterGroup CreateSubTypeFilters()
        => new([.. _items.Select(item => (item.Entry.Type, SubType: item.Entry.SubTypeTag)).Distinct()
            .GroupBy(kind => kind.Type)
            .Where(kinds => kinds.Count() > 1)
            .SelectMany(kinds => kinds.OrderBy(kind => kind.SubType, StringComparer.OrdinalIgnoreCase))
            .Select(kind => new FilterTagViewModel(
                kind.SubType ?? kind.Type.ToString(),
                kind.SubType is null ? assetService.GetTypeIcon(kind.Type) : assetService.GetSubTypeIcon(kind.SubType),
                false,
                entry => entry.Type == kind.Type && entry.SubTypeTag == kind.SubType))]);

    private void Refresh()
    {
        var search = SearchText.Trim();
        var matches = _items
            .Where(item => item.Search(search))
            .Where(item => !FilterGroups.SelectMany(group => group.Tags).Any(tag => tag.Hides(item.Entry)))
            .ToList();

        ShowOnly(matches);
        if (HighlightedItem is not null && !matches.Contains(HighlightedItem))
            StartNavigation();
        Summary = $"Showing {matches.Count} of {_items.Count} Skylanders";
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

    partial void OnSearchTextChanged(string value) => Refresh();

    partial void OnHighlightedItemChanged(SkylanderItemViewModel? oldValue, SkylanderItemViewModel? newValue)
    {
        if (oldValue is not null)
            oldValue.IsHighlighted = false;
        if (newValue is not null)
            newValue.IsHighlighted = true;
    }
}
