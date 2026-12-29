using System.Globalization;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Hands out paths that only consist of the ids of a figure.</summary>
/// <param name="portal">The portal that loads the files.</param>
internal sealed class FakeFigureStore(FakeVirtualPortal portal) : IVirtualFigureStore
{
    public static (ushort CharacterId, ushort Variant) Parse(string path)
        => path.Split('/') is [var characterId, var variant]
            ? (ushort.Parse(characterId, CultureInfo.InvariantCulture), ushort.Parse(variant, CultureInfo.InvariantCulture))
            : throw new ArgumentException("Not a path of this store.", nameof(path));

    /// <summary>The figure whose file can't be created.</summary>
    public SkyObjectEntry? Broken { get; set; }

    public string GetOrCreateFile(SkyObjectEntry entry) => entry == Broken ? throw new IOException("Disk full") : GetPath(entry);

    public bool IsInUse(SkyObjectEntry entry) => portal.OpenFiles.ContainsValue(GetPath(entry));

    private static string GetPath(SkyObjectEntry entry) => $"{entry.Id}/{entry.VariantNumber}";
}
