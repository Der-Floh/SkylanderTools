using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Gui.Core.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.Tests.Fakes;

/// <summary>Hands out paths that only consist of the ids of a figure.</summary>
internal sealed class FakeFigureStore : IVirtualFigureStore
{
    public static (ushort CharacterId, ushort Variant) Parse(string path)
        => path.Split('/') is [var characterId, var variant]
            ? (ushort.Parse(characterId), ushort.Parse(variant))
            : throw new ArgumentException("Not a path of this store.", nameof(path));

    public string GetOrCreateFile(SkyObjectEntry entry) => $"{entry.Id}/{entry.VariantNumber}";
}
