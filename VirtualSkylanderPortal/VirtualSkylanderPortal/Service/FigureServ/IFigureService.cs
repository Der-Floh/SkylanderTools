using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.PortalServ;

namespace VirtualSkylanderPortal.Service.FigureServ;

/// <summary>Prepares the catalog and the files of the app: the games, their figures, and the names and pictures to show.</summary>
public interface IFigureService
{
    /// <summary>The games to choose from, in the order of their release.</summary>
    IReadOnlyList<GameInfo> Games { get; }

    /// <summary>Gets the figures of a game that can be placed on a portal, one group per character. SWAP Force figures have their own halves, and
    /// every self-made Imaginator is a character of its own. Rare figures are only listed if there is a file for them.</summary>
    /// <param name="game">The game to list.</param>
    /// <param name="withOlder">Whether to add the figures of all games before it. A character then has the variants of every game.</param>
    IReadOnlyList<FigureGroup> GetFigures(SkylanderGame game, bool withOlder = false);

    /// <summary>Gets the halves that one of a SWAP Force figure can be swapped for, one group per character. They look like the figure that comes out.</summary>
    /// <param name="half">The half to swap.</param>
    /// <param name="figure">The figure that it is swapped on.</param>
    IReadOnlyList<FigureGroup> GetHalves(SwapForceHalf half, FigureItem figure);

    /// <summary>Finds what to show for a figure on the portal. Who is inside is only known if it was loaded from the files of the app.</summary>
    FigureItem Describe(PlacedFigure figure);
}
