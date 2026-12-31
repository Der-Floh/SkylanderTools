using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Tests.Fakes;

namespace VirtualSkylanderPortal.Tests;

/// <summary>Figures of the real catalog that the tests work with.</summary>
internal static class TestCatalog
{
    public static ISkylanderRepository Repository { get; } = new SkylanderRepository();

    /// <summary>All figures as they are when nobody has used them yet.</summary>
    public static IFigureService Figures { get; } = CreateFigures(CreateContents(new FakeVirtualPortal().Store));

    public static SkyObjectEntry Whirlwind { get; } = Find(0);

    public static SkyObjectEntry WhirlwindSeries2 { get; } = Find(0, variant: 0x1801);

    public static SkyObjectEntry SonicBoom { get; } = Find(1);

    public static SkyObjectEntry Warnado { get; } = Find(2);

    public static SkyObjectEntry LightningRod { get; } = Find(3);

    public static SkyObjectEntry Bash { get; } = Find(4);

    public static SkyObjectEntry AnvilRain { get; } = Find(200);

    public static SkyObjectEntry DraftyDecanter { get; } = Find(212, variant: 0x3006);

    public static SkyObjectEntry HotStreak { get; } = Find(3224, variant: 0x4000);

    public static SkyObjectEntry AirCrystalAngel { get; } = Find(682, variant: 0x5202);

    public static SkyObjectEntry AirCrystalLantern { get; } = Find(682, variant: 0x5207);

    public static SkylanderEntry HootLoopTop { get; } = FindHalf(2008);

    public static SkylanderEntry HootLoopBottom { get; } = FindHalf(1008);

    public static SkylanderEntry FreeRangerTop { get; } = FindHalf(2001);

    public static SkylanderEntry FreeRangerBottom { get; } = FindHalf(1001);

    public static IFigureContentService CreateContents(FakeFigureStore store)
        => new FigureContentService(store, Repository, new FakeAssetService(), NullLogger<FigureContentService>.Instance);

    public static IFigureService CreateFigures(IFigureContentService contents) => new FigureService(Repository, new FakeAssetService(), contents);

    /// <summary>What the app shows of a new figure that consists of <paramref name="chips"/>.</summary>
    public static FigureItem Describe(params IReadOnlyList<SkyObjectEntry> chips) => Figures.Describe(Load(chips), isFromApp: true);

    /// <summary>What an emulator reports about a figure that consists of <paramref name="chips"/>.</summary>
    public static IReadOnlyList<LoadedFigure> Load(params IReadOnlyList<SkyObjectEntry> chips)
        => [.. chips.Select(chip => new LoadedFigure(0, (ushort)chip.Id!, (ushort)chip.VariantNumber!))];

    private static SkylanderEntry FindHalf(ushort characterId) => (SkylanderEntry)Find(characterId, variant: 0x2000);

    private static SkyObjectEntry Find(ushort characterId, ushort variant = 0)
        => Repository.FindEntry(characterId, variant) ?? throw new InvalidOperationException($"The catalog has no figure {characterId}.");
}
