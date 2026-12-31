using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>Which figures are in the files of a folder, as it was at a certain time.</summary>
/// <param name="files">The files by their paths.</param>
internal sealed class FigureFileIndex(IReadOnlyDictionary<string, FigureFileIndex.IndexedFile> files)
{
    private readonly ILookup<SkyObjectEntry, string> _pathsByEntry = files.Where(file => file.Value.Entry is not null).ToLookup(file => file.Value.Entry!, file => file.Key);

    /// <summary>The paths of all files with the extension of figures, even if there is something else inside.</summary>
    public IReadOnlyDictionary<string, IndexedFile> Files => files;

    /// <summary>The paths of all files with a figure of a kind.</summary>
    public IEnumerable<string> Find(SkyObjectEntry entry) => _pathsByEntry[entry];

    /// <summary>What was known about a file.</summary>
    /// <param name="Entry">The figure inside, or <see langword="null"/> if it is none.</param>
    /// <param name="Length">The size of the file in bytes.</param>
    /// <param name="LastWriteTime">When the file was changed.</param>
    public sealed record IndexedFile(SkyObjectEntry? Entry, long Length, DateTime LastWriteTime);
}
