using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Service.FileTypeServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <inheritdoc cref="IVirtualFigureStore"/>
/// <summary>Creates the store.</summary>
/// <param name="options">Where the files are if the user hasn't chosen another folder.</param>
/// <param name="settingsService">Knows the folder that the user has chosen.</param>
/// <param name="factory">Creates brand-new figures.</param>
/// <param name="serializer">Turns figures into the bytes of a file and back.</param>
/// <param name="fileIcons">Lets the files show their figures.</param>
/// <param name="logger">Records new and deleted files, and those that can't be read.</param>
public sealed class VirtualFigureStore(
    VirtualFigureStoreOptions options,
    ISettingsService settingsService,
    ISkyFileFactory factory,
    ISkyFileSerializer serializer,
    IFileIconService fileIcons,
    ILogger<VirtualFigureStore> logger) : IVirtualFigureStore
{
    private const int HeaderSize = 32;

    private static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private readonly object _writing = new();
    private volatile FigureFileIndex _index = new(new Dictionary<string, FigureFileIndex.IndexedFile>());

    /// <inheritdoc/>
    public string Folder => settingsService.Current.Figures.Folder ?? options.Folder;

    /// <inheritdoc/>
    public bool IsEmpty => _index.Files.Count == 0;

    /// <inheritdoc/>
    public void PrepareFolder()
    {
        if (settingsService.Current.Figures.Folder is { } folder && !Directory.Exists(folder))
            throw new DirectoryNotFoundException($"The folder {folder} isn't there. Connect its drive, or choose another folder in the settings.");
        Directory.CreateDirectory(Folder);
    }

    /// <inheritdoc/>
    public IReadOnlyList<FigureChip> GetChips(SkyObjectEntry entry)
    {
        var index = _index;
        var chips = index.Find(entry).Select(path => new FigureChip(entry, path))
            .OrderBy(chip => chip.Suffix?.Length)
            .ThenBy(chip => chip.Suffix, StringComparer.OrdinalIgnoreCase)
            .ThenBy(chip => chip.File, StringComparer.Ordinal)
            .ToList();
        return chips.Count > 0 ? chips : [new FigureChip(entry, CountFrom(1).Select(number => GetPath(entry, number)).First(path => !index.Files.ContainsKey(path)))];
    }

    /// <inheritdoc/>
    public bool HasFile(SkyObjectEntry entry) => _index.Find(entry).Any();

    /// <inheritdoc/>
    public IReadOnlySet<string> Refresh()
    {
        var before = _index.Files;
        var files = new Dictionary<string, FigureFileIndex.IndexedFile>(PathComparer);
        foreach (var file in FileSearch.Find(Folder, SkyFile.FileExtension))
            files[file.FullName] = Index(file, before.GetValueOrDefault(file.FullName));

        _index = new FigureFileIndex(files);
        return files.Where(file => before.GetValueOrDefault(file.Key) != file.Value).Select(file => file.Key)
            .Concat(before.Keys.Except(files.Keys, PathComparer))
            .ToHashSet(PathComparer);
    }

    /// <inheritdoc/>
    public string Prepare(FigureChip chip)
    {
        var path = GetPath(chip);
        lock (_writing)
        {
            if (File.Exists(path))
                EnsureLoadable(path, chip.Entry);
            else
                Create(path, chip.Entry);
        }

        _ = fileIcons.ShowAsync(path);
        return path;
    }

    /// <inheritdoc/>
    public SkyFile? Read(FigureChip chip)
    {
        var path = GetPath(chip);
        return new FileInfo(path) is { Exists: true, Length: SkyFile.FileSize } ? serializer.Deserialize(ReadBytes(path)) : null;
    }

    /// <inheritdoc/>
    public bool IsInUse(FigureChip chip)
    {
        var path = GetPath(chip);
        if (!File.Exists(path))
            return false;

        try
        {
            // Emulators save to the file, so they keep it open and don't let anyone else write to it.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            // A write-protected file is of no use for an emulator either.
            return false;
        }
    }

    /// <inheritdoc/>
    public IReadOnlyList<FigureChip> Add(params IReadOnlyList<SkyObjectEntry> entries)
    {
        lock (_writing)
        {
            foreach (var first in entries.Select(entry => GetChips(entry)[0]).Where(chip => !File.Exists(chip.File)))
                Create(GetPath(first), first.Entry);

            // The chips of a figure get the same number, which tells that they belong together.
            var number = CountFrom(2).First(number => !entries.Any(entry => File.Exists(GetPath(entry, number))));
            var chips = entries.Select(entry => new FigureChip(entry, GetPath(entry, number))).ToList();
            foreach (var chip in chips)
                Create(GetPath(chip), chip.Entry, serialNumber: (ushort)Random.Shared.Next(1, ushort.MaxValue + 1));
            return chips;
        }
    }

    /// <inheritdoc/>
    public void Delete(FigureChip chip)
    {
        var path = GetPath(chip);
        File.Delete(path);
        logger.LogDebug("Deleted the figure file {Path}", path);
    }

    /// <inheritdoc/>
    public ImportResult Import(byte[] dump, string fileName)
    {
        if (dump.Length != SkyFile.FileSize || Identify(dump) is not { } entry)
            return ImportResult.Unknown;

        lock (_writing)
        {
            var figure = serializer.Deserialize(dump);
            var suffix = FigureFileName.GetSuffix(entry, fileName);
            var places = CountFrom(1).Select(number => new FigureChip(entry, GetPath(entry, number, suffix)));
            var namesakes = GetChips(entry).Where(chip => string.Equals(chip.Suffix, suffix, StringComparison.OrdinalIgnoreCase))
                .Concat(places.TakeWhile(chip => File.Exists(chip.File)));
            if (namesakes.Any(chip => Read(chip) is { } namesake && HasSameContent(namesake, figure)))
                return ImportResult.AlreadyThere;

            Write(GetPath(places.First(chip => !File.Exists(chip.File))), Encrypt(figure));
            return ImportResult.Added;
        }
    }

    private static IEnumerable<int> CountFrom(int start) => Enumerable.Range(start, int.MaxValue - start);

    private static string GetPath(FigureChip chip)
        => chip.File ?? throw new ArgumentException($"{chip.Entry.DisplayName} was loaded from outside of the app, so its file isn't known.", nameof(chip));

    private string GetPath(SkyObjectEntry entry, int number, string? suffix = null) => Path.Combine(Folder, FigureFileName.GetPath(entry, suffix, number));

    private FigureFileIndex.IndexedFile Index(FileInfo file, FigureFileIndex.IndexedFile? known)
    {
        try
        {
            return known is not null && (known.Length, known.LastWriteTime) == (file.Length, file.LastWriteTimeUtc)
                ? known
                : new FigureFileIndex.IndexedFile(file.Length == SkyFile.FileSize ? Identify(ReadBytes(file.FullName, HeaderSize)) : null, file.Length, file.LastWriteTimeUtc);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Without its time, the file counts as changed the next time.
            logger.LogWarning(ex, "Could not look into {Path}", file.FullName);
            return new FigureFileIndex.IndexedFile(known?.Entry, SkyFile.FileSize, default);
        }
    }

    // Whirlwind has the number 0, so an empty file would pass for it.
    private SkyObjectEntry? Identify(byte[] header) => header.Any(value => value != 0) ? serializer.Identify(header) : null;

    private void EnsureLoadable(string path, SkyObjectEntry entry)
    {
        var figure = serializer.Deserialize(ReadBytes(path));
        if (figure.Entry != entry)
            throw new IOException($"There is another figure in {path} now.");
        if (figure.Format != SkyFileFormat.NFC)
            Write(path, Encrypt(figure), overwrites: true);
    }

    private bool HasSameContent(SkyFile first, SkyFile second)
        => serializer.Serialize(first, SkyFileFormat.Plain).SequenceEqual(serializer.Serialize(second, SkyFileFormat.Plain));

    // Games only understand figures that are encrypted like the real ones, and would reset any other.
    private byte[] Encrypt(SkyFile figure) => serializer.Serialize(figure, SkyFileFormat.NFC);

    private void Create(string path, SkyObjectEntry entry, ushort? serialNumber = null)
    {
        if (entry.Id is not { } id || entry.VariantNumber is not { } variant)
            throw new InvalidOperationException($"The catalog has no id for '{entry.DisplayName}', so no figure can be created.");

        Write(path, serializer.Serialize(factory.Create((ushort)id, variant, serialNumber)));
        logger.LogDebug("Created the figure file of {Name} at {Path}", entry.DisplayName, path);
    }

    private void Write(string path, byte[] dump, bool overwrites = false)
    {
        PrepareFolder();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // A file that was cut off by a crash would be no figure anymore, so it only gets its name once it is complete.
        var temporaryPath = path + ".tmp";
        try
        {
            File.WriteAllBytes(temporaryPath, dump);
            File.Move(temporaryPath, path, overwrites);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static byte[] ReadBytes(string path, int count = SkyFile.FileSize)
    {
        using var stream = LockedFile.OpenRead(path);
        var bytes = new byte[count];
        stream.ReadExactly(bytes);
        return bytes;
    }
}
