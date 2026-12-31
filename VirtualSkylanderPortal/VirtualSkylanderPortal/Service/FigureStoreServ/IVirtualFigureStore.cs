using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>Keeps one <c>.sky</c> file per catalog entry on disk. The files are never replaced, since
/// emulators save the progress of the figures in them.</summary>
public interface IVirtualFigureStore
{
    /// <summary>Returns the path of the file for <paramref name="entry"/>, creating it on first use.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    string GetOrCreateFile(SkyObjectEntry entry);

    /// <summary>Reads the file for <paramref name="entry"/>, which also works while an emulator has loaded it.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    /// <returns>The figure, or <see langword="null"/> if it was never used and has no file yet.</returns>
    SkyFile? Read(SkyObjectEntry entry);

    /// <summary>Whether an emulator has loaded the file for <paramref name="entry"/>.</summary>
    /// <param name="entry">The figure's catalog entry.</param>
    bool IsInUse(SkyObjectEntry entry);
}
