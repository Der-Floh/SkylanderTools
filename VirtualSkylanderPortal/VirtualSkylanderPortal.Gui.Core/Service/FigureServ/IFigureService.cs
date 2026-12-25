using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.Gui.Core.Service.FigureServ;

/// <summary>Prepares the catalog for the app: the games, their figures, and the names and pictures to show.</summary>
public interface IFigureService
{
    /// <summary>The games to choose from, in the order of their release.</summary>
    IReadOnlyList<SkyObjectGameData> Games { get; }

    /// <summary>Gets the figures of a game that can be placed on a portal, one group per character.</summary>
    /// <param name="game">The game to list.</param>
    IReadOnlyList<FigureGroup> GetFigures(SkylanderGame game);

    /// <summary>Finds what to show for a figure that a portal reports.</summary>
    /// <param name="figure">The figure on the portal.</param>
    FigureItem Describe(LoadedFigure figure);
}
