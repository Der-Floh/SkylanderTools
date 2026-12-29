using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.Tests.Fakes;

namespace SkylanderTools.Editor.Tests;

/// <summary>One figure of every kind, and the services to work with them.</summary>
internal static class TestFigures
{
    public const ushort Spyro = 16;
    public const ushort BlastZoneTop = 2004;
    public const ushort HootLoopTop = 2008;
    public const ushort HootLoopBottom = 1008;
    public const ushort FreeRangerTop = 2001;
    public const ushort FreeRangerBottom = 1001;
    public const ushort HotHead = 104;
    public const ushort Chopscotch = 603;
    public const ushort JetStream = 3220;
    public const ushort DoomJet = 3497;
    public const ushort BitersBane = 210;
    public const ushort MagicCrystal = 680;
    public const ushort PrintedImaginator = 661;
    public const ushort AnvilRain = 200;
    public const ushort DonkeyKong = 3423;

    public static ISkylanderRepository Repository { get; } = new SkylanderRepository();

    public static ISkyFileSerializer Serializer { get; } = new SkyFileSerializer(Repository);

    public static IFigureCatalogService Catalog { get; } = CreateCatalog(new FakeAppearanceService());

    public static IFigureCatalogService CreateCatalog(IAppearanceService appearance) => new FigureCatalogService(Repository, new FakeAssetService(), appearance);

    public static byte[] CreateDump(ushort characterId)
        => Serializer.Serialize(new SkyFileFactory(Serializer).Create(characterId, Repository.FindEntry(characterId)?.VariantNumber ?? 0));

    public static TFile Create<TFile>(ushort characterId) where TFile : SkyFile
        => (TFile)Serializer.Deserialize(CreateDump(characterId));
}
