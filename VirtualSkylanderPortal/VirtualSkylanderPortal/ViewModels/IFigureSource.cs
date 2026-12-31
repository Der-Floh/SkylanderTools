using CommunityToolkit.Mvvm.Input;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>Something that shows a figure, which the user can drag from there or edit.</summary>
public interface IFigureSource
{
    /// <summary>The figure to drag, or <see langword="null"/> if there is none.</summary>
    FigureItem? Figure { get; }

    /// <summary>Opens the editor for the figure.</summary>
    IRelayCommand EditCommand { get; }
}
