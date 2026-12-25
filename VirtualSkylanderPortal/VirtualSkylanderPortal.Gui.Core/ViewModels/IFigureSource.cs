using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>Something the user can drag a figure from.</summary>
public interface IFigureSource
{
    /// <summary>The figure to drag, or <see langword="null"/> if there is none.</summary>
    FigureItem? Figure { get; }
}
