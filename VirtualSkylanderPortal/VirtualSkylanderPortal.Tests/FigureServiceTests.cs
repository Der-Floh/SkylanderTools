using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Extensions;

using VirtualSkylanderPortal.Core;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class FigureServiceTests
{
    [Fact]
    public void GetFigures_ListsEveryPlayableFigureOnce()
    {
        var expected = TestCatalog.Repository.Games
            .SelectMany(game => game.Entries)
            .Where(entry => entry.Id is not null && entry.VariantNumber is not null && entry.Existence.IsPlayable)
            .Select(entry => (entry.Game, entry.Id, entry.VariantNumber));

        var actual = TestCatalog.Figures.Games
            .SelectMany(game => TestCatalog.Figures.GetFigures(game.Game))
            .SelectMany(group => group.Variants)
            .SelectMany(variant => variant.Chips)
            .Select(chip => (chip.Game, chip.Id, chip.VariantNumber));

        Assert.Equal(expected.Order(), actual.Order());
    }

    [Fact]
    public void GetFigures_PutsTheVariantsOfACharacterTogether()
    {
        var groups = TestCatalog.Figures.GetFigures(SkylanderGame.TrapTeam);

        Assert.Contains(groups, group => group.Variants.Count > 1);
        Assert.All(groups, group => Assert.Single(group.Variants.Select(variant => variant.Entry!.Id).Distinct()));
        Assert.All(groups, group => Assert.Contains(group.DefaultVariant, group.Variants));
    }

    [Fact]
    public void GetFigures_ShowsNoTwoCardsWithTheSameName()
        => Assert.All(TestCatalog.Figures.Games, game =>
        {
            var names = TestCatalog.Figures.GetFigures(game.Game).Select(group => group.DefaultVariant.Name).ToList();
            Assert.Equal(names.Distinct(), names);
        });

    [Theory]
    [InlineData(SkylanderGame.Superchargers, "Nightfall", 3427, 0x4100, new[] { 3427, 3527 })]
    [InlineData(SkylanderGame.Imaginators, "Create Your Own Skylander", 660, 0x5001, new[] { 660, 661 })]
    public void GetFigures_PutsTheIdsOfACharacterTogether(SkylanderGame game, string name, int defaultId, int defaultVariant, int[] ids)
    {
        var group = Assert.Single(TestCatalog.Figures.GetFigures(game), group => group.DefaultVariant.Name == name);

        Assert.Equal((defaultId, defaultVariant), (group.DefaultVariant.Entry!.Id!.Value, group.DefaultVariant.Entry.VariantNumber!.Value));
        Assert.Equal(ids, group.Variants.Select(variant => (int)variant.Entry!.Id!.Value).Distinct());
    }

    [Fact]
    public void GetFigures_ListsSwapForceFiguresAsAWhole()
    {
        var figures = TestCatalog.Figures.GetFigures(SkylanderGame.SwapForce).SelectMany(group => group.Variants).Where(figure => figure.SwapForce is not null).ToList();

        Assert.Equal(16, figures.Select(figure => figure.Name).Distinct().Count());
        Assert.All(figures, figure =>
        {
            Assert.DoesNotContain("(", figure.Name);
            Assert.Equal(figure.Entry!.IconPath, figure.Picture);
            Assert.Equal((figure.Name, figure.Entry.VariantId), (figure.SwapForce!.Bottom!.WholeBaseName, figure.SwapForce.Bottom.VariantId));
        });
    }

    [Fact]
    public void GetHalves_LookLikeTheFigureThatComesOut()
    {
        var hootRanger = TestCatalog.Describe(TestCatalog.HootLoopTop, TestCatalog.FreeRangerBottom).SwapForce!;

        var tops = TestCatalog.Figures.GetHalves(SwapForceHalf.Top, hootRanger);
        var bottoms = TestCatalog.Figures.GetHalves(SwapForceHalf.Bottom, hootRanger);

        Assert.Equal((16, 16), (tops.Count, bottoms.Count));
        Assert.All(tops, top => Assert.EndsWith(" Ranger", top.DefaultVariant.Name));
        Assert.All(bottoms, bottom => Assert.StartsWith("Hoot ", bottom.DefaultVariant.Name));
        Assert.Contains(tops, top => top.DefaultVariant is { Entry.Id: 2015, Name: "Wash Ranger", Picture: "2015+1001" });
        Assert.Contains(bottoms, bottom => bottom.DefaultVariant is { Entry.Id: 1015, Name: "Hoot Buckler", Picture: "2008+1015" });
    }

    [Fact]
    public void GetFigures_ShowsTheLatestSeriesFirst()
    {
        var groups = TestCatalog.Figures.GetFigures(SkylanderGame.Giants)
            .Where(group => group.Variants.Any(variant => variant.Entry!.Variants.Contains("Series 2")))
            .ToList();

        Assert.NotEmpty(groups);
        Assert.All(groups, group => Assert.Contains("Series 2", group.DefaultVariant.Entry!.Variants));
    }

    [Fact]
    public void Games_AreAllOfferedInTheOrderOfTheirRelease()
    {
        var games = TestCatalog.Figures.Games;

        Assert.Equal(Enum.GetValues<SkylanderGame>(), games.Select(game => game.Game));
        Assert.All(games, game => Assert.NotEmpty(game.Symbol));
        Assert.Equal(games.Count, games.Select(game => game.Name).Distinct().Count());
    }

    [Fact]
    public void Describe_NamesAnUnknownFigureByItsId()
    {
        var item = TestCatalog.Figures.Describe([new LoadedFigure(0, 9999, 0)]);

        Assert.Null(item.Entry);
        Assert.Contains("9999", item.Name);
        Assert.NotEmpty(item.Picture);
    }
}
