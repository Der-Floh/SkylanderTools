using System.Collections.ObjectModel;
using System.ComponentModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The figures of all games. Every game has a list of its own, which keeps its filters and its place while another one is
/// shown. The search applies to all of them. While a half of a SWAP Force figure is swapped, there is a list of the halves to pick from instead.</summary>
public sealed partial class SkylanderListsViewModel : ObservableObject
{
    private readonly IFigureService _figureService;
    private readonly IFigureContentService _contentService;
    private readonly ISkyAssetService _assetService;
    private readonly SkylanderPortalViewModel _portal;
    private readonly Dictionary<SkylanderGame, SkylanderListViewModel> _games = [];
    private SkylanderListViewModel _currentGame;
    private string _searchBeforeSwap = string.Empty;

    /// <param name="figureService">Provides the figures.</param>
    /// <param name="contentService">Tells when somebody else is inside a figure.</param>
    /// <param name="assetService">Provides the symbols of the filters.</param>
    /// <param name="portal">The portal that figures are put on.</param>
    public SkylanderListsViewModel(IFigureService figureService, IFigureContentService contentService, ISkyAssetService assetService, SkylanderPortalViewModel portal)
    {
        _figureService = figureService;
        _contentService = contentService;
        _assetService = assetService;
        _portal = portal;
        _currentGame = Open(figureService.Games[0].Game);
        Current = _currentGame;
        portal.PropertyChanged += OnPortalChanged;
        contentService.Changed += OnContentsChanged;
    }

    public FigureSearchViewModel Search { get; } = new();

    /// <summary>The lists that were shown so far.</summary>
    public ObservableCollection<SkylanderListViewModel> Opened { get; } = [];

    /// <summary>The list that is shown.</summary>
    [ObservableProperty]
    public partial SkylanderListViewModel Current { get; private set; }

    /// <summary>Shows the figures of <paramref name="game"/>. A controller that is in use moves along.</summary>
    public void Show(SkylanderGame game)
    {
        _portal.CancelSwapCommand.Execute(null);
        _currentGame = _games.GetValueOrDefault(game) ?? Open(game);

        // Other programs, such as the Editor, can change the files as well.
        _contentService.Refresh(_currentGame.Entries);
        Show(_currentGame, Search.Text);
    }

    private void Show(SkylanderListViewModel list, string search)
    {
        var last = Current;
        var isNavigating = last.IsNavigating;
        last.Hide();

        // The hidden list doesn't follow the search, so it is as it was left once its search is back.
        Search.Text = search;
        Current = list;
        Current.Show();
        if (isNavigating)
            Current.StartNavigation();

        if (last.Swap is not null)
        {
            Opened.Remove(last);
            last.Dispose();
        }
    }

    private void OnPortalChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SkylanderPortalViewModel.Swap))
            return;

        if (Current.Swap is null)
            _searchBeforeSwap = Search.Text;
        if (_portal.Swap is { } swap)
            Show(Add(_figureService.GetHalves(swap.Half, swap.Figure.SwapForce!), swap), search: string.Empty);
        else
            Show(_currentGame, _searchBeforeSwap);
    }

    private void OnContentsChanged()
    {
        foreach (var (game, list) in _games)
            list.Update(_figureService.GetFigures(game));
    }

    private SkylanderListViewModel Open(SkylanderGame game) => _games[game] = Add(_figureService.GetFigures(game), _portal);

    private SkylanderListViewModel Add(IReadOnlyList<FigureGroup> figures, IFigureTarget target)
    {
        var list = new SkylanderListViewModel(figures, target, _assetService, Search);
        Opened.Add(list);
        return list;
    }
}
