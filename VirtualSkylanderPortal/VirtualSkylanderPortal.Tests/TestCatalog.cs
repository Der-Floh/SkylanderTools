using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureServ;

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

    public static SkylanderEntry HootLoopTop { get; } = FindHalf(2008);

    public static SkylanderEntry HootLoopBottom { get; } = FindHalf(1008);

    public static SkylanderEntry FreeRangerTop { get; } = FindHalf(2001);

    public static SkylanderEntry FreeRangerBottom { get; } = FindHalf(1001);

    /// <summary>What the app shows of a figure that consists of <paramref name="chips"/>.</summary>
    public static FigureItem Describe(params IReadOnlyList<SkyObjectEntry> chips)
        => Figures.Describe([.. chips.Select(chip => new LoadedFigure(0, (ushort)chip.Id!, (ushort)chip.VariantNumber!))]);

    private static SkylanderEntry FindHalf(ushort characterId) => (SkylanderEntry)Find(characterId, variant: 0x2000);

    private static SkyObjectEntry Find(ushort characterId, ushort variant = 0)
        => Repository.FindEntry(characterId, variant) ?? throw new InvalidOperationException($"The catalog has no figure {characterId}.");
}
