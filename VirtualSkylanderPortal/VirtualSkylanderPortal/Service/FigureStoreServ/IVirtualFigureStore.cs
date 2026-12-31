using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>Keeps the figures of the app as <c>.sky</c> files in a folder. The user can put own files there: what is in a file tells which figure it is, not its
/// name. Emulators save the progress of the figures in the files, so none of them is ever replaced. Can be used from any thread.</summary>
public interface IVirtualFigureStore
{
    /// <summary>The absolute path of the folder.</summary>
    string Folder { get; }

    /// <summary>Whether there are no files in the folder.</summary>
    bool IsEmpty { get; }

    /// <summary>Creates the folder if it isn't there yet.</summary>
    /// <exception cref="DirectoryNotFoundException">The user has chosen the folder, so it should be there. Its drive may be missing.</exception>
    void PrepareFolder();

    /// <summary>Gets the figures of a kind, one for each file. If there is none yet, there is still one figure, whose file is created on first use.</summary>
    /// <param name="entry">The catalog entry of the figures.</param>
    IReadOnlyList<FigureChip> GetChips(SkyObjectEntry entry);

    /// <summary>Whether there is a file with a figure of a kind.</summary>
    /// <param name="entry">The catalog entry of the figure.</param>
    bool HasFile(SkyObjectEntry entry);

    /// <summary>Looks for files that were added, changed or deleted since the last time, no matter by whom. Until then, they aren't known.</summary>
    /// <returns>The paths of these files.</returns>
    IReadOnlySet<string> Refresh();

    /// <summary>Makes sure that an emulator can load a figure, and creates its file on first use.</summary>
    /// <returns>The path of the file.</returns>
    string Prepare(FigureChip chip);

    /// <summary>Reads the file of a figure, which also works while an emulator has loaded it.</summary>
    /// <returns>The figure, or <see langword="null"/> if it was never used and has no file yet.</returns>
    SkyFile? Read(FigureChip chip);

    /// <summary>Whether an emulator has loaded the file of a figure.</summary>
    bool IsInUse(FigureChip chip);

    /// <summary>Creates another figure of the same kind, next to the first one.</summary>
    /// <param name="entries">The catalog entries of its chips.</param>
    /// <returns>Its chips, in the order of <paramref name="entries"/>.</returns>
    IReadOnlyList<FigureChip> Add(params IReadOnlyList<SkyObjectEntry> entries);

    /// <summary>Deletes the file of a figure.</summary>
    void Delete(FigureChip chip);

    /// <summary>Copies a file from somewhere else to where it belongs in the folder, unless the last search has found one there with the same name and content.</summary>
    /// <param name="dump">The content of the file.</param>
    /// <param name="fileName">The name of the file. What it tells beyond the name of the figure is kept.</param>
    ImportResult Import(byte[] dump, string fileName);
}

/// <summary>What happened to a file that was to be imported.</summary>
public enum ImportResult
{
    Added,

    /// <summary>The same file is in the folder already.</summary>
    AlreadyThere,

    /// <summary>The file holds no figure that the catalog knows.</summary>
    Unknown,
}
