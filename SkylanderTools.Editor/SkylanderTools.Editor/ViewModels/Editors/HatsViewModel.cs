using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels.Editors;

/// <summary>The hats to choose from, with a search and filters for the games they come from.</summary>
/// <param name="selector">The choice of the figure's hat, which the dropdown shows as well.</param>
/// <param name="catalog">Provides the symbols of the games.</param>
public sealed partial class HatsViewModel(OptionSelectorViewModel selector, IFigureCatalogService catalog) : ObservableObject
{
    private readonly Dictionary<int, OptionViewModel> _tiles = [];
    private IReadOnlyList<OptionViewModel> _hats = [];

    /// <summary>The filters by game.</summary>
    [ObservableProperty]
    public partial FilterGroupViewModel Games { get; private set; } = new([]);

    /// <summary>Whether Advanced mode has more hats.</summary>
    [ObservableProperty]
    public partial bool IsLimited { get; private set; }

    /// <summary>The text to search for.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>The hats that match the filters and the search.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoMatches))]
    public partial IReadOnlyList<OptionViewModel> VisibleHats { get; private set; } = [];

    /// <summary>Whether the filters or the search can hide hats.</summary>
    public bool IsFiltered => Games.HasSelection || SearchText.Trim().Length > 0;

    public bool HasNoMatches => VisibleHats.Count == 0;

    /// <summary>How many hats are visible, as text.</summary>
    public string Summary => (IsFiltered, IsLimited) switch
    {
        (true, _) => $"{CountHats(VisibleHats)} of {CountHats(_hats)} hats",
        (_, true) => $"{CountHats(_hats)} hats · more in Advanced mode",
        _ => $"{CountHats(_hats)} hats",
    };

    /// <summary>Offers other hats, or the same ones in another design.</summary>
    /// <param name="hats">The hats, and the choice to wear none.</param>
    /// <param name="lastGame">The game after which the hats are missing, or <see langword="null"/> if none are.</param>
    public void Replace(IReadOnlyList<FigureOption> hats, SkylanderGame? lastGame)
    {
        _hats = [.. hats.Select(GetTile)];
        IsLimited = lastGame is not null;

        var selectedGames = Games.Tags.Where(tag => tag.IsSelected).Select(tag => tag.Kind).ToList();
        Games = new([.. hats.Select(hat => hat.Game).OfType<SkylanderGame>().Distinct().Where(game => lastGame is null || game <= lastGame)
            .Select(game => new FilterTagViewModel(game, game.Title, catalog.GetGameSymbol(game)) { IsSelected = selectedGames.Contains(game) })]);
        Games.Changed += Refresh;
        Refresh();
    }

    /// <summary>Drops all filters and the search.</summary>
    [RelayCommand]
    private void ShowAll()
    {
        SearchText = string.Empty;
        Games.Clear();
    }

    private OptionViewModel GetTile(FigureOption hat)
    {
        if (!_tiles.TryGetValue(hat.Id, out var tile))
            return _tiles[hat.Id] = new(hat, selector);

        tile.Option = hat;
        return tile;
    }

    private static int CountHats(IEnumerable<OptionViewModel> hats) => hats.Count(hat => hat.Option.Game is not null);

    // To wear no hat is a choice in every game.
    private void Refresh()
    {
        var matches = _hats
            .Where(hat => hat.Option.Name.Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase))
            .Where(hat => hat.Option.Game is null || Games.Matches(hat.Option.Game))
            .ToList();

        // A new list would start at its top again.
        if (!matches.SequenceEqual(VisibleHats))
            VisibleHats = matches;
        OnPropertyChanged(nameof(IsFiltered));
        OnPropertyChanged(nameof(Summary));
    }

    partial void OnSearchTextChanged(string value) => Refresh();
}
