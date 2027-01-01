using System.Globalization;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Hands out paths that only consist of the ids of a figure, and keeps the content of the files in memory.</summary>
/// <param name="portal">The portal that loads the files.</param>
internal sealed class FakeFigureStore(FakeVirtualPortal portal) : IVirtualFigureStore
{
    private readonly SkyFileFactory _factory = new(new SkyFileSerializer(TestCatalog.Repository));
    private readonly Dictionary<string, SkyFile> _files = [];

    public static (ushort CharacterId, ushort Variant) Parse(string path)
        => path.Split('/') is [var characterId, var variant]
            ? (ushort.Parse(characterId, CultureInfo.InvariantCulture), ushort.Parse(variant, CultureInfo.InvariantCulture))
            : throw new ArgumentException("Not a path of this store.", nameof(path));

    /// <summary>The figure whose file can't be created or read.</summary>
    public SkyObjectEntry? Broken { get; set; }

    /// <summary>Changes the file of a figure like a game does while it is on the portal.</summary>
    public void Save<TFile>(SkyObjectEntry entry, Action<TFile> change) where TFile : SkyFile => change((TFile)_files[GetOrCreateFile(entry)]);

    public string GetOrCreateFile(SkyObjectEntry entry)
    {
        if (entry == Broken)
            throw new IOException("Disk full");

        var path = GetPath(entry);
        if (!_files.ContainsKey(path))
            _files[path] = _factory.Create((ushort)entry.Id!, (ushort)entry.VariantNumber!);
        return path;
    }

    public SkyFile? Read(SkyObjectEntry entry) => entry == Broken ? throw new IOException("Disk error") : _files.GetValueOrDefault(GetPath(entry))?.Clone();

    public bool IsInUse(SkyObjectEntry entry) => portal.OpenFiles.ContainsValue(GetPath(entry));

    private static string GetPath(SkyObjectEntry entry) => $"{entry.Id}/{entry.VariantNumber}";
}
