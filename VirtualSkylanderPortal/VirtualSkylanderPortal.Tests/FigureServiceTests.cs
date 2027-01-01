using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Extensions;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.Tests.Fakes;
using VirtualSkylanderPortal.ViewModels;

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
            .Select(chip => (chip.Entry.Game, chip.Entry.Id, chip.Entry.VariantNumber));

        Assert.Equal(expected.Order(), actual.Order());
    }

    [Fact]
    public void WithOlder_EveryCharacterOfTheGamesSoFarHasOneCard()
        => Assert.All(TestCatalog.Figures.Games.Select(info => info.Game), game =>
        {
            var groups = TestCatalog.Figures.GetFigures(game, withOlder: true);

            var expected = TestCatalog.Figures.Games.Where(info => info.Game <= game).SelectMany(info => GetEntries(TestCatalog.Figures.GetFigures(info.Game)));
            Assert.Equal(expected.Order(), GetEntries(groups).Order());
            Assert.All(groups, group => Assert.Equal(group.Variants.Max(variant => variant.Entry!.Game), group.DefaultVariant.Entry!.Game));
            Assert.Equal(groups.Count, groups.Select(group => (group.DefaultVariant.Name, group.DefaultVariant.Entry!.Type)).Distinct().Count());
            Assert.All(groups.Select(group => group.Variants.Select(variant => new VariantViewModel(variant, _ => { }).Name).ToList()), names => Assert.Equal(names.Distinct(), names));
        });

    [Theory]
    [InlineData(SkylanderGame.Giants, "Trigger Happy", "Base, Legendary, Series 2", "Series 2")]
    [InlineData(SkylanderGame.SwapForce, "Whirlwind", "Base, Series 2, Polar, Horn Blast", "Horn Blast")]
    [InlineData(SkylanderGame.Superchargers, "Whirlwind", "Base, Series 2, Polar, Horn Blast, Eon's Elite", "Eon's Elite")]
    [InlineData(SkylanderGame.TrapTeam, "Terrabite", "Sidekick, Mini", null)]
    public void WithOlder_ACharacterLooksLikeInTheLatestGame(SkylanderGame game, string name, string variants, string? expected)
    {
        var group = Assert.Single(TestCatalog.Figures.GetFigures(game, withOlder: true), group => group.DefaultVariant.Name == name);

        Assert.Equal(variants, string.Join(", ", group.Variants.Select(variant => new VariantViewModel(variant, _ => { }).Name)));
        Assert.Equal(expected, group.DefaultVariant.Subtitle);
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
    [InlineData(SkylanderGame.SpyrosAdventure, "Legendary Trigger Happy", null)]
    [InlineData(SkylanderGame.Giants, "Bash", "Series 2")]
    [InlineData(SkylanderGame.SwapForce, "Pop Fizz", "Super Gulp")]
    [InlineData(SkylanderGame.SwapForce, "Hoot Loop", null)]
    [InlineData(SkylanderGame.TrapTeam, "Drafty Decanter", "Empty")]
    public void Subtitle_TellsTheVersionThatTheNameLeavesOut(SkylanderGame game, string name, string? expected)
    {
        var group = Assert.Single(TestCatalog.Figures.GetFigures(game), group => group.DefaultVariant.Name == name);

        Assert.Equal(expected, group.DefaultVariant.Subtitle);
    }

    [Fact]
    public void EveryFigure_TellsItsVersionExactlyOnce()
        => Assert.All(TestCatalog.Figures.Games.SelectMany(game => TestCatalog.Figures.GetFigures(game.Game)).SelectMany(group => group.Variants), figure =>
            Assert.All(figure.Entry!.Variants, tag => Assert.Single(new[] { figure.Name, figure.Version }, text => text?.Contains(tag, StringComparison.Ordinal) == true)));

    [Fact]
    public void SwapForceFigures_HaveTheLevelOfTheirTop()
    {
        var store = new FakeVirtualPortal().Store;
        store.Save<SkylanderFile>(TestCatalog.HootLoopTop, top => top.Experience = SkylanderLevels.GetExperience(12));
        store.Save<SkylanderFile>(TestCatalog.FreeRangerBottom, bottom => bottom.Experience = SkylanderLevels.GetExperience(5));
        var figures = TestCatalog.CreateFigures(store);

        var whole = figures.GetFigures(SkylanderGame.SwapForce).Select(group => group.DefaultVariant).ToDictionary(figure => figure.Name);
        Assert.Equal(("Level 12", null), (whole["Hoot Loop"].Subtitle, whole["Free Ranger"].Progress));

        var hootRanger = figures.Describe(TestCatalog.Place(FakeFigureStore.GetChip(TestCatalog.HootLoopTop), FakeFigureStore.GetChip(TestCatalog.FreeRangerBottom)));
        Assert.Null(hootRanger.Progress);
        Assert.Equal("Level 12", figures.GetHalves(SwapForceHalf.Top, hootRanger).Single(group => group.DefaultVariant.Name == "Hoot Ranger").DefaultVariant.Subtitle);
        Assert.Equal("Spin", figures.GetHalves(SwapForceHalf.Bottom, hootRanger).Single(group => group.DefaultVariant.Name == "Hoot Ranger").DefaultVariant.Subtitle);
    }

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
    public void GetFigures_MakesEveryImaginatorACharacterOfItsOwn()
    {
        var store = new FakeVirtualPortal().Store;
        store.Save<CreationCrystalFile>(TestCatalog.AirCrystalLantern, crystal => crystal.Nickname = "Air Creation Crystal");

        var groups = TestCatalog.CreateFigures(store).GetFigures(SkylanderGame.Imaginators);

        var air = groups.Where(group => group.DefaultVariant.Entry is CreationCrystalEntry { Element: SkylanderElement.Air }).ToList();
        Assert.Equal(["Air Creation Crystal", "Air Creation Crystal"], air.Select(group => group.DefaultVariant.Name));
        Assert.Equal([TestCatalog.AirCrystalLantern], air[0].Variants.Select(variant => variant.Entry));
        Assert.Contains(TestCatalog.AirCrystalAngel, air[1].Variants.Select(variant => variant.Entry));
        Assert.Equal(TestCatalog.Figures.GetFigures(SkylanderGame.Imaginators).Count + 1, groups.Count);
    }

    [Fact]
    public void Traps_TellWhoIsInside_IfTheyAreFromTheApp()
    {
        var store = new FakeVirtualPortal().Store;
        store.Save<TrapFile>(TestCatalog.DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        var figures = TestCatalog.CreateFigures(store);

        var details = figures.GetFigures(SkylanderGame.TrapTeam).Where(group => group.DefaultVariant.Entry is TrapEntry).ToDictionary(group => group.DefaultVariant.Name, group => group.DefaultVariant.Details);
        Assert.Equal("The Gulper", details["Drafty Decanter"]);
        Assert.All(details.Where(trap => trap.Key != "Drafty Decanter"), trap => Assert.Equal("Empty", trap.Value));

        var trap = TestCatalog.Place(FakeFigureStore.GetChip(TestCatalog.DraftyDecanter));
        Assert.Equal(("The Gulper", "The Gulper"), (figures.Describe(trap).Details, figures.Describe(trap).Content?.Name));
        var foreignTrap = TestCatalog.Place(new FigureChip(TestCatalog.DraftyDecanter, File: null));
        Assert.Equal((null, null), (figures.Describe(foreignTrap).Details, figures.Describe(foreignTrap).Content));
    }

    [Theory]
    [InlineData("Bash:Sparky, Bash (2):, Bash (L):Bolt", "(Sparky), (2), (L)")]
    [InlineData("Bash:Sparky, Bash (2):Sparky", ", (2)")]
    [InlineData("Bash:, Bash (2):Bolt, Bash (3):", ", (Bolt), (3)")]
    [InlineData("./Anna/Bash:, ./Ben/Bash:, ./Bash:", "(Anna), (Ben), ")]
    [InlineData("Bash (L):Sparky", "")]
    public void SeveralFiles_CanBeToldApart(string files, string labels)
    {
        var store = new FakeVirtualPortal().Store;
        foreach (var file in files.Split(", ").Select(file => file.Split(':')))
            store.Save<SkylanderFile>(new FigureChip(TestCatalog.Bash, $"{file[0]}.sky"), bash => bash.Nickname = file[1]);

        var bash = Assert.Single(TestCatalog.CreateFigures(store).GetFigures(SkylanderGame.SpyrosAdventure), group => group.DefaultVariant.Name == "Bash");

        Assert.Equal(labels.Split(", ").Order(), bash.Variants.Select(variant => variant.Label ?? string.Empty).Order());
    }

    [Fact]
    public void TheHalvesOfAFigure_BelongTogetherByTheirNumber()
    {
        var store = new FakeVirtualPortal().Store;
        var second = store.Add(TestCatalog.HootLoopTop, TestCatalog.HootLoopBottom);
        var thirdTop = Assert.Single(store.Add(TestCatalog.HootLoopTop));

        var hootLoop = Assert.Single(TestCatalog.CreateFigures(store).GetFigures(SkylanderGame.SwapForce), group => group.DefaultVariant.Name == "Hoot Loop");

        var figures = hootLoop.Variants.Where(variant => variant.Entry == TestCatalog.HootLoopTop).Select(variant => variant.Chips).ToList();
        var (firstTop, firstBottom) = (FakeFigureStore.GetChip(TestCatalog.HootLoopTop), FakeFigureStore.GetChip(TestCatalog.HootLoopBottom));
        Assert.Equal([[firstTop, firstBottom], second, [thirdTop, firstBottom]], figures);
    }

    [Fact]
    public void EveryImaginator_HasItsOwnCard_EvenInCrystalsOfTheSameKind()
    {
        var store = new FakeVirtualPortal().Store;
        store.Save<CreationCrystalFile>(TestCatalog.AirCrystalLantern, crystal => crystal.Nickname = "Nimbus");
        store.Save<CreationCrystalFile>(Assert.Single(store.Add(TestCatalog.AirCrystalLantern)), crystal => crystal.Nickname = "Breeze");

        var names = TestCatalog.CreateFigures(store).GetFigures(SkylanderGame.Imaginators).Where(group => group.DefaultVariant.Entry!.Element == SkylanderElement.Air && group.DefaultVariant.Entry is CreationCrystalEntry);

        Assert.Equal(["Nimbus", "Breeze", "Air Creation Crystal"], names.Select(group => group.DefaultVariant.Name));
    }

    [Fact]
    public void RareFigures_AreListedOnceThereIsAFile()
    {
        var store = new FakeVirtualPortal().Store;
        var figures = TestCatalog.CreateFigures(store);
        Assert.DoesNotContain(TestCatalog.StoneWhirlwind, GetVariants());

        store.Prepare(FakeFigureStore.GetChip(TestCatalog.StoneWhirlwind));

        Assert.Contains(TestCatalog.StoneWhirlwind, GetVariants());
        Assert.Equal(["Series 2", "Stone", "Polar"], figures.GetFigures(SkylanderGame.Giants).Single(group => group.DefaultVariant.Name == "Whirlwind").Variants.Select(variant => variant.Version));

        IEnumerable<SkyObjectEntry?> GetVariants() => figures.GetFigures(SkylanderGame.Giants).SelectMany(group => group.Variants).Select(variant => variant.Entry);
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
        var hootRanger = TestCatalog.Describe(TestCatalog.HootLoopTop, TestCatalog.FreeRangerBottom);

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
        var item = TestCatalog.Figures.Describe(new PlacedFigure(0, [new PlacedChip(new LoadedFigure(0, 9999, 0), Chip: null)]));

        Assert.Null(item.Entry);
        Assert.Contains("9999", item.Name);
        Assert.NotEmpty(item.Picture);
    }

    private static IEnumerable<(SkylanderGame? Game, int? Id, ushort? Variant)> GetEntries(IEnumerable<FigureGroup> groups)
        => groups.SelectMany(group => group.Variants).SelectMany(variant => variant.Chips).Select(chip => (chip.Entry.Game, chip.Entry.Id, chip.Entry.VariantNumber));
}
