using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Service.FigureContentServ;

/// <summary>Knows how far the figures of the app have come, and who is inside of them. Only for the UI thread.</summary>
public interface IFigureContentService
{
    /// <summary>Raised when the files of the figures tell something else than before.</summary>
    event Action? Changed;

    /// <summary>Looks into the file of a figure.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    /// <returns>What the file tells, or <see langword="null"/> if the figure was never used.</returns>
    FigureProgress? Get(SkyObjectEntry entry);

    /// <summary>Looks into figures again, which the game or the user may have changed.</summary>
    /// <param name="entries">The catalog entries of the figures.</param>
    void Refresh(IEnumerable<SkyObjectEntry> entries);
}
