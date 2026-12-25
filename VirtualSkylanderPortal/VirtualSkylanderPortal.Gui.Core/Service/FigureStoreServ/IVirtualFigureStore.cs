using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;

/// <summary>Keeps one <c>.sky</c> file per catalog entry on disk. The files are never replaced, since
/// emulators save the progress of the figures in them.</summary>
public interface IVirtualFigureStore
{
    /// <summary>Returns the path of the file for <paramref name="entry"/>, creating it on first use.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    string GetOrCreateFile(SkyObjectEntry entry);

    /// <summary>Whether an emulator has loaded the file for <paramref name="entry"/>.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    bool IsInUse(SkyObjectEntry entry);
}
