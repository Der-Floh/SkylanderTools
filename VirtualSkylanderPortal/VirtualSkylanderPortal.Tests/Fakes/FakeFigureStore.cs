using System.Collections.Concurrent;
using System.Globalization;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Keeps the files in memory. Their paths start with the ids of the figure.</summary>
/// <param name="portal">The portal that loads the files.</param>
internal sealed class FakeFigureStore(FakeVirtualPortal portal) : IVirtualFigureStore
{
    private readonly SkyFileFactory _factory = new(new SkyFileSerializer(TestCatalog.Repository));
    private readonly ConcurrentDictionary<FigureChip, SkyFile> _files = [];
    private ConcurrentBag<string> _changedFiles = [];

    /// <summary>The figure whose files can't be created or read.</summary>
    public SkyObjectEntry? Broken { get; set; }

    public string Folder => ".";

    public bool IsEmpty => _files.IsEmpty;

    public void PrepareFolder() { }

    /// <summary>The first figure of a kind, or one of the next.</summary>
    public static FigureChip GetChip(SkyObjectEntry entry, int number = 1)
        => new(entry, $"{entry.Id}/{entry.VariantNumber}/{Path.GetFileName(FigureFileName.GetPath(entry, number: number))}");

    public static (ushort CharacterId, ushort Variant) Parse(string path)
        => path.Split('/') is [var characterId, var variant, _]
            ? (ushort.Parse(characterId, CultureInfo.InvariantCulture), ushort.Parse(variant, CultureInfo.InvariantCulture))
            : throw new ArgumentException("Not a path of this store.", nameof(path));

    /// <summary>Changes the file of a figure like a game does while it is on the portal.</summary>
    public void Save<TFile>(SkyObjectEntry entry, Action<TFile> change) where TFile : SkyFile => Save(GetChip(entry), change);

    /// <inheritdoc cref="Save{TFile}(SkyObjectEntry, Action{TFile})"/>
    public void Save<TFile>(FigureChip chip, Action<TFile> change) where TFile : SkyFile
    {
        Prepare(chip);
        change((TFile)_files[chip]);
        _changedFiles.Add(chip.File!);
    }

    public IReadOnlyList<FigureChip> GetChips(SkyObjectEntry entry)
    {
        var chips = _files.Keys.Where(chip => chip.Entry == entry).OrderBy(chip => chip.File!.Length).ThenBy(chip => chip.File, StringComparer.Ordinal).ToList();
        return chips.Count > 0 ? chips : [GetChip(entry)];
    }

    public bool HasFile(SkyObjectEntry entry) => _files.Keys.Any(chip => chip.Entry == entry);

    public IReadOnlySet<string> Refresh() => Interlocked.Exchange(ref _changedFiles, []).ToHashSet();

    public string Prepare(FigureChip chip)
    {
        if (chip.Entry == Broken)
            throw new IOException("Disk full");

        if (_files.TryAdd(chip, _factory.Create((ushort)chip.Entry.Id!, (ushort)chip.Entry.VariantNumber!)))
            _changedFiles.Add(chip.File!);
        return chip.File!;
    }

    public SkyFile? Read(FigureChip chip) => chip.Entry == Broken ? throw new IOException("Disk error") : _files.GetValueOrDefault(chip)?.Clone();

    public bool IsInUse(FigureChip chip) => portal.OpenFiles.ContainsValue(chip.File!);

    public IReadOnlyList<FigureChip> Add(params IReadOnlyList<SkyObjectEntry> entries)
    {
        foreach (var entry in entries.Where(entry => !HasFile(entry)))
            Prepare(GetChip(entry));

        var number = Enumerable.Range(2, 10).First(number => !entries.Any(entry => _files.ContainsKey(GetChip(entry, number))));
        List<FigureChip> chips = [.. entries.Select(entry => GetChip(entry, number))];
        foreach (var chip in chips)
            Prepare(chip);
        return chips;
    }

    public void Delete(FigureChip chip)
    {
        _files.TryRemove(chip, out _);
        _changedFiles.Add(chip.File!);
    }

    public ImportResult Import(byte[] dump, string fileName) => throw new NotSupportedException();
}
