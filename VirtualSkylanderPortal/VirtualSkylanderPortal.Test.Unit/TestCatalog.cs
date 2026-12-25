using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;
using VirtualSkylanderPortal.Tests.Fakes;

namespace VirtualSkylanderPortal.Tests;

/// <summary>Figures of the real catalog that the tests work with.</summary>
internal static class TestCatalog
{
    public static ISkylanderRepository Repository { get; } = new SkylanderRepository();

    public static IFigureService Figures { get; } = new FigureService(Repository, new FakeAssetService());

    public static SkyObjectEntry Whirlwind { get; } = Find(0);

    public static SkyObjectEntry SonicBoom { get; } = Find(1);

    public static SkyObjectEntry Warnado { get; } = Find(2);

    public static SkyObjectEntry LightningRod { get; } = Find(3);

    public static SkyObjectEntry Bash { get; } = Find(4);

    private static SkyObjectEntry Find(ushort characterId)
        => Repository.FindEntry(characterId, 0) ?? throw new InvalidOperationException($"The catalog has no figure {characterId}.");
}
