using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The figures of all games. Every game has a list of its own, which keeps its filters and its place while another one is
/// shown. The search applies to all of them.</summary>
public sealed partial class SkylanderListsViewModel : ObservableObject
{
    private readonly IFigureService _figureService;
    private readonly ISkyAssetService _assetService;
    private readonly SkylanderPortalViewModel _portal;

    /// <param name="figureService">Provides the figures.</param>
    /// <param name="assetService">Provides the symbols of the filters.</param>
    /// <param name="portal">The portal that figures are put on.</param>
    public SkylanderListsViewModel(IFigureService figureService, ISkyAssetService assetService, SkylanderPortalViewModel portal)
    {
        _figureService = figureService;
        _assetService = assetService;
        _portal = portal;
        Current = Open(figureService.Games[0].Game);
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
        var isNavigating = Current.IsNavigating;
        Current.Hide();

        Current = Opened.FirstOrDefault(list => list.Game == game) ?? Open(game);
        Current.Show();
        if (isNavigating)
            Current.StartNavigation();
    }

    private SkylanderListViewModel Open(SkylanderGame game)
    {
        var list = new SkylanderListViewModel(game, _figureService, _assetService, _portal, Search);
        Opened.Add(list);
        return list;
    }
}
