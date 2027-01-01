using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Tests;

/// <summary>A temporary folder with real figure files.</summary>
internal sealed class TestFolder : IDisposable
{
    private readonly SkyFileFactory _factory;

    public TestFolder() => _factory = new SkyFileFactory(Serializer);

    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));

    public SkyFileSerializer Serializer { get; } = new(TestCatalog.Repository);

    public void Dispose()
    {
        if (Directory.Exists(Path))
            Directory.Delete(Path, recursive: true);
    }

    /// <summary>The names of all files, relative to the folder.</summary>
    public IEnumerable<string> GetFiles(string folder = "")
        => Directory.Exists(GetPath(folder)) ? Directory.GetFiles(GetPath(folder), "*", SearchOption.AllDirectories).Select(file => System.IO.Path.GetRelativePath(GetPath(folder), file)).Order(StringComparer.Ordinal) : [];

    /// <summary>The full path of a file. Its name can have slashes on every system.</summary>
    public string GetPath(string name) => System.IO.Path.GetFullPath(name, Path);

    /// <summary>Creates a store with its files in a subfolder.</summary>
    public VirtualFigureStore CreateStore(string folder, FakeSettingsService? settings = null, FakeFileIconService? icons = null)
        => new(new VirtualFigureStoreOptions(GetPath(folder)), settings ?? new FakeSettingsService(), _factory, Serializer, icons ?? new FakeFileIconService(), NullLogger<VirtualFigureStore>.Instance);

    public byte[] CreateDump(SkyObjectEntry entry, ushort gold = 0)
    {
        var figure = _factory.Create((ushort)entry.Id!, (ushort)entry.VariantNumber!);
        if (gold > 0)
            ((SkylanderFile)figure).Gold = gold;
        return Serializer.Serialize(figure);
    }

    public string Put(string name, SkyObjectEntry entry, ushort gold = 0) => Put(name, CreateDump(entry, gold));

    public string Put(string name, byte[] content)
    {
        var path = GetPath(name);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
        return path;
    }
}
