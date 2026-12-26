using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.Tests;

/// <summary>One figure of every kind, and the services to work with them.</summary>
internal static class TestFigures
{
    public const ushort Spyro = 16;
    public const ushort BlastZoneTop = 2004;
    public const ushort Chopscotch = 603;
    public const ushort JetStream = 3220;
    public const ushort DoomJet = 3497;
    public const ushort BitersBane = 210;
    public const ushort MagicCrystal = 680;
    public const ushort AnvilRain = 200;

    private static readonly ISkylanderRepository Repository = new SkylanderRepository();

    public static ISkyFileSerializer Serializer { get; } = new SkyFileSerializer(Repository);

    public static IFigureCatalogService Catalog { get; } = new FigureCatalogService(Repository, new FakeAssetService());

    public static byte[] CreateDump(ushort characterId)
        => Serializer.Serialize(new SkyFileFactory(Serializer).Create(characterId, Repository.FindEntry(characterId)?.VariantNumber ?? 0));

    public static TFile Create<TFile>(ushort characterId) where TFile : SkyFile
        => (TFile)Serializer.Deserialize(CreateDump(characterId));
}
