using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>What the cards of a list are for: to put figures on the portal, or to pick a half for one of them.</summary>
public interface IFigureTarget
{
    /// <summary>Raised when other figures are in use than before.</summary>
    event Action? FiguresChanged;

    /// <summary>Whether figures can be dragged from the cards.</summary>
    bool CanDragFigures { get; }

    /// <summary>Whether the figures on the cards can be edited.</summary>
    bool CanEditFigures { get; }

    /// <summary>Whether a figure is in use.</summary>
    bool Contains(FigureItem figure);

    /// <summary>Tells what a click on a card does.</summary>
    /// <param name="isInUse">Whether the figure of the card is in use.</param>
    string GetToggleLabel(bool isInUse);

    /// <summary>Reacts to a click on the card of a figure.</summary>
    Task ToggleAsync(FigureItem figure);

    /// <summary>Lets the user edit a figure.</summary>
    void Edit(FigureItem figure);
}
