using System.Collections.ObjectModel;
using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

public sealed partial class SkylanderListViewModel : ViewModelBase
{
    private readonly ISkylanderRepository _repository;
    private readonly SkylanderPortalViewModel _portalViewModel;
    private IReadOnlyList<SkyObject> _currentGameEntries = [];

    /// <summary>The element filter chips.</summary>
    public ObservableCollection<FilterTag> ElementTags { get; } = [];

    /// <summary>The figure-type filter chips.</summary>
    public ObservableCollection<TypeFilterTag> TypeTags { get; } = [];

    /// <summary>The subtype filter chips (only for types with 2+ subtypes).</summary>
    public ObservableCollection<SubTypeFilterTag> SubTypeTags { get; } = [];

    /// <summary>The figures currently shown after applying all filters and search.</summary>
    public ObservableCollection<SkyObject> FilteredSkylanders { get; } = [];

    /// <summary>The current search text.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>The "showing N of M" summary text.</summary>
    [ObservableProperty]
    public partial string ShowingText { get; set; } = string.Empty;

    /// <summary>Whether the grid is currently being driven by a controller.</summary>
    [ObservableProperty]
    public partial bool IsControllerNavigating { get; set; }

    /// <summary>The controller-highlighted index into <see cref="FilteredSkylanders"/>.</summary>
    [ObservableProperty]
    public partial int ControllerSelectedIndex { get; set; }

    /// <summary>How many figures fit per row - set by the view so controller up/down moves a full row.</summary>
    public int ColumnCount { get; set; } = 4;

    /// <summary>The figure the controller currently highlights, if any.</summary>
    public SkyObject? ControllerSelectedSkylander =>
        IsControllerNavigating && ControllerSelectedIndex >= 0 && ControllerSelectedIndex < FilteredSkylanders.Count
            ? FilteredSkylanders[ControllerSelectedIndex]
            : null;

    /// <summary>Creates the figure-list view model over the catalog and portal view model.</summary>
    public SkylanderListViewModel(ISkylanderRepository repository, SkylanderPortalViewModel portalViewModel, INotificationService notificationService)
        : base(notificationService)
    {
        _repository = repository;
        _portalViewModel = portalViewModel;
    }

    /// <summary>Loads and groups all figure types for <paramref name="game"/>, rebuilding the filter chips.</summary>
    public void LoadForGame(SkyObjectGameData game)
    {
        ClearFilterTags();
        LoadAndGroupEntries(game);
        BuildElementTags();
        BuildTypeTags();
        BuildSubTypeTags();
        RefreshFilter();
    }

    private void ClearFilterTags()
    {
        ClearTags(ElementTags);
        ClearTags(TypeTags);
        ClearTags(SubTypeTags);
    }

    private void LoadAndGroupEntries(SkyObjectGameData game)
    {
        var allEntries = ((SkyObjectType[])Enum.GetValues(typeof(SkyObjectType)))
            .SelectMany(type => _repository.GetSkyFile(type, game.Game))
            .ToList();

        _currentGameEntries = [.. allEntries
            .Where(e => e.Id is not null && e.VariantId is not null)
            .GroupBy(e => e.Id!.Value)
            .Select(CreateGroup)
            .OrderBy(o => o.CurrentVariant.Type)
            .ThenBy(o => o.CurrentVariant.Element?.ToString(), StringComparer.OrdinalIgnoreCase)
            .ThenBy(o => o.CurrentVariant.Id)];
    }

    private void BuildElementTags()
    {
        foreach (var element in _currentGameEntries
            .Select(s => s.CurrentVariant.Element)
            .OfType<SkylanderElement>()
            .Distinct()
            .OrderBy(e => e.ToString()))
        {
            AddTag(ElementTags, new FilterTag(element));
        }
    }

    private void BuildTypeTags()
    {
        foreach (var type in _currentGameEntries
            .Select(s => s.CurrentVariant.Type)
            .Distinct()
            .OrderBy(t => t))
        {
            AddTag(TypeTags, new TypeFilterTag(type));
        }
    }

    private void BuildSubTypeTags()
    {
        foreach (var group in _currentGameEntries.GroupBy(s => s.CurrentVariant.Type))
        {
            var subTypeTags = group
                .Select(s => s.CurrentVariant.SubTypeTag)
                .OfType<string>()
                .Distinct()
                .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var hasOrdinary = group.Any(s => s.CurrentVariant.SubTypeTag is null);
            var categoryCount = subTypeTags.Count + (hasOrdinary ? 1 : 0);
            if (categoryCount < 2)
                continue;

            // The ordinary figures get their own chip (labelled by their type) so they can be
            // filtered out independently of the named subtypes.
            if (hasOrdinary)
                AddTag(SubTypeTags, new SubTypeFilterTag(group.Key));

            foreach (var subTypeTag in subTypeTags)
                AddTag(SubTypeTags, new SubTypeFilterTag(group.Key, subTypeTag));
        }
    }

    private void AddTag<T>(ObservableCollection<T> tags, T tag) where T : INotifyPropertyChanged
    {
        tag.PropertyChanged += OnTagPropertyChanged;
        tags.Add(tag);
    }

    private void ClearTags<T>(ObservableCollection<T> tags) where T : INotifyPropertyChanged
    {
        foreach (var tag in tags)
            tag.PropertyChanged -= OnTagPropertyChanged;
        tags.Clear();
    }

    // Groups a character's variants and picks the default one to display up front.
    private static SkyObject CreateGroup(IEnumerable<SkyObjectEntry> variants)
    {
        var ordered = variants.OrderBy(e => e.VariantId, StringComparer.OrdinalIgnoreCase).ToList();
        var group = new SkyObject(ordered);
        group.SelectVariant(PickDefaultVariant(ordered));
        return group;
    }

    // Prefer a "Series N" reissue (e.g. Series 2 Prism Break) - its variant id is higher than special
    // variants like LightCore, so plain id ordering would otherwise default to the wrong figure.
    private static SkyObjectEntry PickDefaultVariant(IReadOnlyList<SkyObjectEntry> ordered)
    {
        var series = ordered
            .Select(v => (variant: v, series: SeriesNumber(v)))
            .Where(x => x.series > 0)
            .OrderByDescending(x => x.series)
            .Select(x => x.variant)
            .FirstOrDefault();

        return series ?? ordered[0];
    }

    private static int SeriesNumber(SkyObjectEntry entry)
    {
        const string prefix = "Series ";
        foreach (var tag in entry.Variants)
        {
            if (tag.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && int.TryParse(tag.Substring(prefix.Length), out var number))
            {
                return number;
            }
        }
        return 0;
    }

    partial void OnSearchTextChanged(string value) => RefreshFilter();

    private void OnTagPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FilterTag.IsEnabled))
            RefreshFilter();
    }

    private void RefreshFilter()
    {
        var enabledElements = new HashSet<SkylanderElement>(
            ElementTags.Where(t => t.IsEnabled).Select(t => t.Element));

        var enabledTypes = new HashSet<SkyObjectType>(
            TypeTags.Where(t => t.IsEnabled).Select(t => t.Type));

        var trackedSubTypeTypes = new HashSet<SkyObjectType>(SubTypeTags.Select(t => t.Type));
        var enabledSubTypes = new HashSet<(SkyObjectType Type, string? SubTypeTag)>(
            SubTypeTags.Where(t => t.IsEnabled).Select(t => (t.Type, t.SubTypeTag)));

        var search = SearchText.Trim();

        var filtered = _currentGameEntries
            .Where(s => s.CurrentVariant.Element is null || enabledElements.Contains(s.CurrentVariant.Element.Value))
            .Where(s => enabledTypes.Contains(s.CurrentVariant.Type))
            .Where(s =>
            {
                var variant = s.CurrentVariant;
                return !trackedSubTypeTypes.Contains(variant.Type)
                    || enabledSubTypes.Contains((variant.Type, variant.SubTypeTag));
            })
            .Where(s => string.IsNullOrEmpty(search) ||
                        (s.CurrentVariant.DisplayName?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();

        FilteredSkylanders.Clear();
        foreach (var skylander in filtered)
            FilteredSkylanders.Add(skylander);

        // The highlight indexes into the filtered list, so keep it in range as the filter narrows.
        if (FilteredSkylanders.Count == 0)
            IsControllerNavigating = false;
        else if (ControllerSelectedIndex >= FilteredSkylanders.Count)
            ControllerSelectedIndex = FilteredSkylanders.Count - 1;

        ShowingText = $"Showing {filtered.Count} of {_currentGameEntries.Count} Skylanders";
    }

    [RelayCommand]
    private void AddToPortal(SkyObject? skylander)
    {
        if (skylander is null || !_portalViewModel.CanAddSkylander(skylander))
            return;
        _portalViewModel.PlaceInSlot(skylander);
    }

    /// <summary>Starts controller navigation on the first figure. Returns whether there was anything
    /// to select.</summary>
    public bool EnterControllerMode()
    {
        if (FilteredSkylanders.Count == 0)
            return false;

        ControllerSelectedIndex = 0;
        IsControllerNavigating = true;
        return true;
    }

    /// <summary>Ends controller navigation.</summary>
    public void ExitControllerMode() => IsControllerNavigating = false;

    /// <summary>Moves the controller highlight in the given direction, clamped to the grid.</summary>
    public void MoveControllerSelection(ControllerNavDirection direction)
    {
        if (!IsControllerNavigating || FilteredSkylanders.Count == 0)
            return;

        var columns = Math.Max(1, ColumnCount);
        var next = direction switch
        {
            ControllerNavDirection.Left => ControllerSelectedIndex - 1,
            ControllerNavDirection.Right => ControllerSelectedIndex + 1,
            ControllerNavDirection.Up => ControllerSelectedIndex - columns,
            ControllerNavDirection.Down => ControllerSelectedIndex + columns,
            _ => ControllerSelectedIndex,
        };

        ControllerSelectedIndex = Math.Max(0, Math.Min(next, FilteredSkylanders.Count - 1));
    }

    /// <summary>Cycles the highlighted figure to its next variant.</summary>
    public void CycleControllerSelectionVariant()
    {
        if (ControllerSelectedSkylander is not { } group || group.Variants.Count <= 1)
            return;

        var currentIndex = group.Variants.IndexOf(group.CurrentVariant);
        group.SelectVariant(group.Variants[(currentIndex + 1) % group.Variants.Count]);
    }

    /// <summary>Places the highlighted figure on the portal, or removes it if it's already there.</summary>
    public void ConfirmControllerSelection()
    {
        if (ControllerSelectedSkylander is not { } group)
            return;

        var occupiedSlot = _portalViewModel.PortalSlots.FirstOrDefault(s => s.SkyObject == group);
        if (occupiedSlot is not null)
            _portalViewModel.RemoveSkylanderCommand.Execute(occupiedSlot);
        else if (_portalViewModel.CanAddSkylander(group))
            _portalViewModel.PlaceInSlot(group);
    }
}
