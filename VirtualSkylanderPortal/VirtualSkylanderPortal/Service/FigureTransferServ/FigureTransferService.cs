using System.Globalization;
using System.IO.Compression;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Core.Data.Figures;

using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Service.FigureTransferServ;

/// <inheritdoc cref="IFigureTransferService"/>
/// <summary>Creates the service.</summary>
/// <param name="store">Keeps the figures of the app.</param>
/// <param name="logger">Records files that can't be read.</param>
public sealed class FigureTransferService(IVirtualFigureStore store, ILogger<FigureTransferService> logger) : IFigureTransferService
{
    private const string ZipExtension = ".zip";

    // Zip files can't store any other years.
    private const int FirstZipYear = 1980;
    private const int LastZipYear = 2107;

    /// <inheritdoc/>
    public Task<ExportSummary?> ExportAsync(string folder) => Task.Run(() => Export(folder));

    /// <inheritdoc/>
    public Task<ImportSummary> ImportAsync(string folder) => Task.Run(() => Import(folder));

    /// <inheritdoc/>
    public Task<int> CopyAsync(string folder) => Task.Run(() => Copy(folder));

    private ExportSummary? Export(string folder)
    {
        var files = FileSearch.Find(store.Folder, SkyFile.FileExtension).OrderBy(file => file.FullName, StringComparer.Ordinal).ToList();
        if (files.Count == 0)
            return null;

        var path = FindFreePath(folder, string.Create(CultureInfo.InvariantCulture, $"Skylander figures {DateTime.Now:yyyy-MM-dd}"));
        try
        {
            using var zip = new ZipArchive(new FileStream(path, FileMode.CreateNew), ZipArchiveMode.Create);
            foreach (var file in files)
                Pack(file, zip);
        }
        catch
        {
            File.Delete(path);
            throw;
        }
        return new ExportSummary(path, files.Count);
    }

    private void Pack(FileInfo file, ZipArchive zip)
    {
        var entry = zip.CreateEntry(Path.GetRelativePath(store.Folder, file.FullName).Replace(Path.DirectorySeparatorChar, '/'));
        if (file.LastWriteTime.Year is >= FirstZipYear and <= LastZipYear)
            entry.LastWriteTime = file.LastWriteTime;

        using var source = LockedFile.OpenRead(file.FullName);
        using var target = entry.Open();
        source.CopyTo(target);
    }

    private ImportSummary Import(string folder)
    {
        var results = FindDumps(folder).Select(file => file.Dump is null ? ImportResult.Unknown : store.Import(file.Dump, file.Name)).CountBy(result => result).ToDictionary();
        return new ImportSummary(
            results.GetValueOrDefault(ImportResult.Added),
            results.GetValueOrDefault(ImportResult.AlreadyThere),
            results.GetValueOrDefault(ImportResult.Unknown));
    }

    private IEnumerable<(string Name, byte[]? Dump)> FindDumps(string folder)
    {
        foreach (var file in FileSearch.Find(folder, SkyFile.FileExtension).OrderBy(file => file.FullName, StringComparer.Ordinal))
            yield return (file.Name, TryRead(file.FullName, () => ReadDump(file.Length, () => LockedFile.OpenRead(file.FullName))));

        foreach (var file in FileSearch.Find(folder, ZipExtension).OrderBy(file => file.FullName, StringComparer.Ordinal))
        {
            foreach (var dump in TryRead(file.FullName, () => Unpack(file.FullName)) ?? [])
                yield return dump;
        }
    }

    private IReadOnlyList<(string Name, byte[]? Dump)> Unpack(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        return [.. zip.Entries.Where(entry => entry.Name.EndsWith(SkyFile.FileExtension, StringComparison.OrdinalIgnoreCase))
            .Select(entry => (entry.Name, TryRead(path, () => ReadDump(entry.Length, () => entry.Open()))))];
    }

    private int Copy(string folder)
    {
        store.PrepareFolder();
        var files = FileSearch.Find(folder, SkyFile.FileExtension).ToList();
        foreach (var file in files)
        {
            var path = Path.Combine(store.Folder, Path.GetRelativePath(folder, file.FullName));
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);

            using var source = LockedFile.OpenRead(file.FullName);
            using var target = new FileStream(path, FileMode.CreateNew);
            source.CopyTo(target);
        }
        return files.Count;
    }

    private static byte[]? ReadDump(long length, Func<Stream> open)
    {
        if (length != SkyFile.FileSize)
            return null;

        using var stream = open();
        var dump = new byte[SkyFile.FileSize];
        stream.ReadExactly(dump);
        return dump;
    }

    // One damaged file must not keep the others from being imported.
    private T? TryRead<T>(string path, Func<T?> read) where T : class
    {
        try
        {
            return read();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "Could not read {Path}", path);
            return null;
        }
    }

    private static string FindFreePath(string folder, string name)
        => Enumerable.Range(2, int.MaxValue - 2).Select(number => $"{name} ({number})").Prepend(name)
            .Select(name => Path.Combine(folder, name + ZipExtension))
            .First(path => !File.Exists(path));
}
