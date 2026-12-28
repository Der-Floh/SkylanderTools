using System.Runtime.CompilerServices;
using System.Security.Cryptography;

using SkylanderTools.Common.Core.Data.Catalog;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class CatalogIntegrityTests
{
    private static readonly HashSet<string> FiguresWithoutArtwork =
    [
        "Skylander/505_0x3000.webp",
        "Skylander/514_0x3000.webp",
        "Skylander/519_0x3000.webp",
        "Skylander/526_0x0000.webp",
        "Skylander/540_0x1000.webp",
        "Skylander/541_0x1000.webp",
        "Skylander/542_0x1000.webp",
        "Skylander/543_0x3000.webp",
        "Skylander/3527_0x4100.webp",
        "Item/308_0x3000.webp",
        "Vehicle/3224_0x401f.webp",
        "CreationCrystal/660_0x5001.webp",
        "CreationCrystal/660_0x5002.webp",
        "CreationCrystal/660_0x5003.webp",
        "CreationCrystal/661_0x5004.webp",
        "CreationCrystal/661_0x5005.webp",
        "CreationCrystal/661_0x5006.webp",
        "CreationCrystal/661_0x5007.webp",
    ];

    private static readonly HashSet<string> FiguresWithIdenticalLook =
    [
        "Item/235_0x5017.webp",
        "Item/235_0x5019.webp",
    ];

    private static readonly IReadOnlyList<SkyObjectEntry> Entries =
    [
        .. SkyFileTestHelper.CreateRepository().Games.SelectMany(game => new IEnumerable<SkyObjectEntry>[]
        {
            game.Skylanders,
            game.Items,
            game.Traps,
            game.Vehicles,
            game.CreationCrystals,
        }).SelectMany(entries => entries),
    ];

    [Fact]
    public void SharedIds_ResolveToTheOnlyNonPhysicalFigure()
    {
        var repository = SkyFileTestHelper.CreateRepository();
        var figuresBySharedId = Entries.GroupBy(e => (e.Id, e.VariantId)).Where(g => g.Count() > 1);

        Assert.All(figuresBySharedId, figures =>
        {
            var expected = Assert.Single(figures, f => f.Existence is not SkyExistence.Physical);
            var resolved = repository.FindEntry((ushort)figures.Key.Id!, Convert.ToUInt16(figures.Key.VariantId, 16));

            Assert.Equal(expected.DisplayName, resolved?.DisplayName);
        });
    }

    [Fact]
    public void HeroicChallenges_UseEveryKnownBitOnce()
    {
        var bits = SkyFileTestHelper.CreateRepository().Games
            .SelectMany(g => g.HeroicChallenges)
            .Select(c => c.Bit)
            .OrderBy(bit => bit);

        Assert.Equal([.. Enumerable.Range(0, 40), .. Enumerable.Range(46, 10)], bits);
    }

    [Fact]
    public void NormalFigures_HaveArtwork()
    {
        var missing = Entries
            .Where(e => e.Existence is SkyExistence.Normal)
            .Select(GetArtworkName)
            .Where(name => !File.Exists(GetArtworkPath(name)))
            .Except(FiguresWithoutArtwork);

        Assert.Empty(missing);
    }

    [Fact]
    public void Figures_DoNotShareArtwork()
    {
        var shared = Entries
            .DistinctBy(GetArtworkName)
            .Where(e => File.Exists(GetArtworkPath(GetArtworkName(e))))
            .Where(e => !FiguresWithIdenticalLook.Contains(GetArtworkName(e)))
            .GroupBy(e => GetArtworkHash(GetArtworkName(e)), GetFigure)
            .Where(figures => figures.Distinct().Count() > 1)
            .Select(figures => string.Join(" / ", figures));

        Assert.Empty(shared);
    }

    [Fact]
    public void Hats_HaveArtworkOfTheirOwn()
    {
        var hats = SkyFileTestHelper.CreateRepository().GetHats().Select(hat => $"Hat/{hat.Id}.webp").Prepend("Hat/0.webp");

        AssertEachHasItsOwnArtwork("Hat", hats);
    }

    [Fact]
    public void OriginalHats_AreOlderPicturesOfHatsThatWereRedesigned()
    {
        var originals = GetArtworkNames("Hat/Original");

        Assert.NotEmpty(originals);
        Assert.All(originals, name => Assert.True(File.Exists(GetArtworkPath(name.Replace("Original/", string.Empty)))));
        AssertNoneIsStoredTwice([.. originals, .. GetArtworkNames("Hat")]);
    }

    [Fact]
    public void VehicleMods_ComeInFoursAndHaveArtworkOfTheirOwn()
    {
        var vehicles = Entries.OfType<VehicleEntry>().Where(vehicle => vehicle.Mods is not null).ToList();
        var horns = Enumerable.Range(0, 4).Select(horn => $"VehicleMods/Horn_{horn}.webp");
        var mods = vehicles.Select(vehicle => vehicle.Id).Distinct().SelectMany(id => Enumerable.Range(0, 4)
            .SelectMany(mod => new[] { $"VehicleMods/{id}_Performance_{mod}.webp", $"VehicleMods/{id}_Specialty_{mod}.webp" }));

        Assert.All(vehicles, vehicle =>
        {
            Assert.Equal(4, vehicle.Mods!.Performance.Distinct().Count());
            Assert.Equal(4, vehicle.Mods.Specialty.Distinct().Count());
            Assert.Equal(4, vehicle.Mods.Horn.Distinct().Count());
        });
        AssertEachHasItsOwnArtwork("VehicleMods", [.. horns, .. mods]);
    }

    [Fact]
    public void VariantsOfAVehicle_HaveTheSameMods()
    {
        var modsByVehicle = Entries.OfType<VehicleEntry>().Where(vehicle => vehicle.Mods is not null).GroupBy(vehicle => vehicle.Id);

        Assert.All(modsByVehicle, vehicles => Assert.Single(vehicles
            .Select(vehicle => string.Join('|', [.. vehicle.Mods!.Performance, .. vehicle.Mods.Specialty, .. vehicle.Mods.Horn])).Distinct()));
    }

    private static void AssertEachHasItsOwnArtwork(string folder, IEnumerable<string> names)
    {
        var files = GetArtworkNames(folder);

        Assert.Equal(names.Order(StringComparer.Ordinal), files.Order(StringComparer.Ordinal));
        AssertNoneIsStoredTwice(files);
    }

    private static void AssertNoneIsStoredTwice(IReadOnlyList<string> names)
        => Assert.Equal(names.Count, names.Select(GetArtworkHash).Distinct().Count());

    private static IReadOnlyList<string> GetArtworkNames(string folder)
        => [.. Directory.GetFiles(GetArtworkPath(folder)).Select(path => $"{folder}/{Path.GetFileName(path)}")];

    private static string GetArtworkHash(string name) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(GetArtworkPath(name))));

    private static string GetFigure(SkyObjectEntry entry)
        => entry is SkylanderEntry { SubType: SkylanderSubType.Swappable }
            ? entry.DisplayName!.Replace(" (Top)", "").Replace(" (Bottom)", "")
            : GetArtworkName(entry);

    private static string GetArtworkName(SkyObjectEntry entry) => $"{entry.Type}/{entry.Id}_{entry.VariantId}.webp";

    private static string GetArtworkPath(string name)
        => Path.Combine(GetTestDirectory(), "..", "SkylanderTools.Common.Avalonia.Assets", "Assets", "SkyAssets", name);

    private static string GetTestDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}
