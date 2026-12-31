namespace VirtualSkylanderPortal.Service.FigureTransferServ;

/// <summary>Takes the figures of the app elsewhere, and brings in others.</summary>
public interface IFigureTransferService
{
    /// <summary>Packs the files of all figures into a new zip file.</summary>
    /// <param name="folder">Where to put the zip file.</param>
    /// <returns>What was exported, or <see langword="null"/> if there are no figures.</returns>
    Task<ExportSummary?> ExportAsync(string folder);

    /// <summary>Copies all figure files from a folder and its subfolders to where they belong in the folder of the app. Zip files count as folders. Nothing is
    /// ever replaced: a figure that is there in another state gets a file next to it.</summary>
    /// <param name="folder">Where to look for files.</param>
    Task<ImportSummary> ImportAsync(string folder);

    /// <summary>Copies all figure files from the folder that the app has used before. They keep their names and subfolders.</summary>
    /// <param name="folder">The old folder.</param>
    /// <returns>How many files were copied.</returns>
    Task<int> CopyAsync(string folder);
}

/// <summary>What was exported.</summary>
/// <param name="Path">The path of the zip file.</param>
/// <param name="FileCount">How many files are in it.</param>
public sealed record ExportSummary(string Path, int FileCount);

/// <summary>What was imported.</summary>
/// <param name="AddedCount">How many files were copied.</param>
/// <param name="KnownCount">How many files were in the folder of the app already.</param>
/// <param name="UnknownCount">How many files hold no figure that the catalog knows, or couldn't be read.</param>
public sealed record ImportSummary(int AddedCount, int KnownCount, int UnknownCount);
