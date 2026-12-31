using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Service.FigureContentServ;

/// <summary>Knows who is inside the traps and the Creation Crystals of the app. Only for the UI thread.</summary>
public interface IFigureContentService
{
    /// <summary>Raised when somebody else is inside a figure than before, or when an Imaginator has another name or level.</summary>
    event Action? Changed;

    /// <summary>Tells who is inside a figure.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    /// <returns>The villain or the Imaginator, or <see langword="null"/> if nobody is inside.</returns>
    FigureContent? Get(SkyObjectEntry entry);

    /// <summary>Looks into figures again, which the game or the user may have changed.</summary>
    /// <param name="entries">The catalog entries of the figures.</param>
    void Refresh(IEnumerable<SkyObjectEntry> entries);
}
