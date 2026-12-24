using System.Runtime.CompilerServices;

using SkylanderTools.Common.Core.Data.Catalog;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class CatalogIntegrityTests
{
    private const int CreateYourOwnCardId = 660;
    private const int CreateYourOwnPrintId = 661;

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
    public void ReleasedFigures_HaveArtwork()
    {
        var assets = Path.Combine(GetTestDirectory(), "..", "SkylanderTools.Common.Avalonia.Assets", "Assets", "SkyAssets");
        var missing = Entries
            .Where(e => e.Existence is SkyExistence.Normal or SkyExistence.Physical)
            .Where(e => e.Id is not (CreateYourOwnCardId or CreateYourOwnPrintId))
            .Where(e => !File.Exists(Path.Combine(assets, e.Type.ToString(), e.IconFileName!)))
            .Select(e => $"{e.DisplayName}: {e.Type}/{e.IconFileName}");

        Assert.Empty(missing);
    }

    [Theory]
    [InlineData("Metallic Purple Lightning Rod", "3_0x1801.png")]
    [InlineData("White Flocked LightCore Prism Break", "7_0x1206.png")]
    [InlineData("Easter Bunny Earth Trap", "216_0x301a.png")]
    [InlineData("Legendary Bash", "404_0x0000.png")]
    public void IconFileName_UsesNormalFigure_ForPhysicalOnes(string displayName, string expected)
        => Assert.Equal(expected, Entries.Single(e => e.DisplayName == displayName).IconFileName);

    private static string GetTestDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
}
