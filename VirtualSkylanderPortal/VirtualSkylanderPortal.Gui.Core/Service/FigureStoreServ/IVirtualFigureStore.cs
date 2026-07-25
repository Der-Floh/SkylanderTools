using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;

/// <summary>Materializes catalog entries into real <c>.sky</c> files on disk so a virtual portal
/// backend (which needs a file path) can load them. Files are cached and reused so the emulator can
/// persist figure progress back to them.</summary>
public interface IVirtualFigureStore
{
    /// <summary>Returns the path to a persistent <c>.sky</c> file for <paramref name="entry"/>, generating
    /// it from the catalog on first use.</summary>
    string GetOrCreateFile(SkyObjectEntry entry);
}
