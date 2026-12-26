using SkylanderTools.Common.Avalonia.ViewModels;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>An entry of the navigation that shows the figures of a game.</summary>
public sealed class GameItemViewModel : NavigationItemViewModel
{
    private const string FallbackIconKey = "FigureIcon";

    public GameItemViewModel(GameInfo info) : base(info.Name, FallbackIconKey)
    {
        Info = info;
        Symbol = info.Symbol;
    }

    public GameInfo Info { get; }
}
