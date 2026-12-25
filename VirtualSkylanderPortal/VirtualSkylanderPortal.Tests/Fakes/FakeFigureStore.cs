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

    public string GetOrCreateFile(SkyObjectEntry entry) => $"{entry.Id}/{entry.VariantNumber}";

    public bool IsInUse(SkyObjectEntry entry) => portal.OpenFiles.ContainsValue(GetOrCreateFile(entry));
}
