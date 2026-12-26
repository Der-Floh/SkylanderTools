using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>All hats to choose from, with a search and filters for the games they come from.</summary>
public sealed partial class HatsViewModel : ObservableObject
{
    private readonly IReadOnlyList<HatViewModel> _hats;
    private readonly int _hatCount;

    /// <param name="hats">The hats, and the choice to wear none.</param>
    /// <param name="selector">The choice of the figure's hat, which the dropdown shows as well.</param>
    /// <param name="catalog">Provides the symbols of the games.</param>
    public HatsViewModel(IReadOnlyList<FigureOption> hats, OptionSelectorViewModel selector, IFigureCatalogService catalog)
    {
        _hats = [.. hats.Select(hat => new HatViewModel(hat, selector))];
        _hatCount = hats.Count(hat => hat.Game is not null);
        Games = new([.. hats.Select(hat => hat.Game).OfType<SkylanderGame>().Distinct()
            .Select(game => new FilterTagViewModel(game, game.Title, catalog.GetGameSymbol(game)))]);
        VisibleHats = _hats;

        Games.Changed += Refresh;
        selector.PropertyChanged += OnHatChanged;
    }

    /// <summary>The filters by game.</summary>
    public FilterGroupViewModel Games { get; }

    /// <summary>The text to search for.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>The hats that match the filters and the search.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoMatches))]
    public partial IReadOnlyList<HatViewModel> VisibleHats { get; private set; }

    /// <summary>Whether the filters or the search can hide hats.</summary>
    public bool IsFiltered => Games.HasSelection || SearchText.Trim().Length > 0;

    public bool HasNoMatches => VisibleHats.Count == 0;

    /// <summary>How many hats are visible, as text.</summary>
    public string Summary => IsFiltered ? $"{VisibleHats.Count(hat => hat.Hat.Game is not null)} of {_hatCount} hats" : $"{_hatCount} hats";

    /// <summary>Drops all filters and the search.</summary>
    [RelayCommand]
    private void ShowAll()
    {
        SearchText = string.Empty;
        Games.Clear();
    }

    // To wear no hat is a choice in every game.
    private void Refresh()
    {
        var matches = _hats
            .Where(hat => hat.Hat.Name.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(hat => hat.Hat.Game is null || Games.Matches(hat.Hat.Game))
            .ToList();

        // A new list would start at its top again.
        if (!matches.SequenceEqual(VisibleHats))
            VisibleHats = matches;
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(Summary));
    }

    private void OnHatChanged(object? sender, PropertyChangedEventArgs e)
    {
        foreach (var hat in _hats)
            hat.Refresh();
    }

    partial void OnSearchTextChanged(string value) => Refresh();
}
