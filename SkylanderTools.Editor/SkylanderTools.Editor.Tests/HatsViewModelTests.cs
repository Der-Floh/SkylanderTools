using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Editor.Tests.Fakes;
using SkylanderTools.Editor.ViewModels.Editors;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class HatsViewModelTests
{
    private const string CowboyHat = "Cowboy Hat";
    private const string BeetleHat = "Beetle Hat";

    private readonly SkylanderFile _figure = TestFigures.Create<SkylanderFile>(TestFigures.Spyro);
    private readonly FakeAppearanceService _appearance = new();
    private readonly AdvancedModeViewModel _advancedMode = new() { IsOn = true };
    private readonly SkylanderEditorViewModel _editor;

    public HatsViewModelTests() => _editor = new(_figure, TestFigures.CreateCatalog(_appearance), _advancedMode);

    private HatsViewModel Hats => _editor.Hats;

    [Fact]
    public void WithoutAFilter_EveryHatIsShownAfterNoHat()
    {
        Assert.Equal("No Hat", Hats.VisibleHats[0].Option.Name);
        Assert.Equal(267, Hats.VisibleHats.Count);
        Assert.Equal("266 hats", Hats.Summary);
        Assert.False(Hats.IsFiltered);
        Assert.Equal(["Spyro’s Adventure", "Giants", "SWAP Force", "Trap Team", "SuperChargers"], Hats.Games.Tags.Select(tag => tag.Name));
    }

    [Theory]
    [InlineData(45, "Spyro’s Adventure")]
    [InlineData(98, "Trap Team")]
    [InlineData(65, "Giants", "SuperChargers")]
    public void Games_ShowTheHatsThatCameWithThem(int hatCount, params string[] games)
    {
        foreach (var game in games)
            FindGame(game).IsSelected = true;

        Assert.Equal($"{hatCount} of 266 hats", Hats.Summary);
        Assert.Equal(["No Hat"], Hats.VisibleHats.Where(hat => hat.Option.Game is null).Select(hat => hat.Option.Name));
        Assert.All(Hats.VisibleHats.Skip(1), hat => Assert.Contains(hat.Option.Game?.Title, games));
    }

    [Fact]
    public void Search_FindsPartsOfTheNameWithinTheGames()
    {
        Hats.SearchText = " helm ";
        Assert.All(Hats.VisibleHats, hat => Assert.Contains("helm", hat.Option.Name, StringComparison.OrdinalIgnoreCase));
        var all = Hats.VisibleHats.Count;

        FindGame("Trap Team").IsSelected = true;
        Assert.InRange(Hats.VisibleHats.Count, 1, all - 1);

        Hats.SearchText = "there is no hat like this";
        Assert.True(Hats.HasNoMatches);
        Assert.Equal("0 of 266 hats", Hats.Summary);

        Hats.ShowAllCommand.Execute(null);
        Assert.Empty(Hats.SearchText);
        Assert.False(Hats.IsFiltered);
        Assert.Equal(267, Hats.VisibleHats.Count);
    }

    [Fact]
    public void ChoosingAHat_ChangesTheFigureAndTheDropdown()
    {
        AssertSelected("No Hat");

        Find(CowboyHat).IsSelected = true;
        AssertSelected(CowboyHat);
        Assert.Equal(Find(CowboyHat).Option.Id, _figure.HatEquipId);

        Find(CowboyHat).IsSelected = false;
        AssertSelected(CowboyHat);
    }

    [Fact]
    public void TheDropdown_ChangesTheHatOfThePage()
    {
        var changes = new List<string>();
        foreach (var hat in Hats.VisibleHats)
            hat.PropertyChanged += (_, _) => { if (hat.IsSelected) changes.Add(hat.Option.Name); };

        _editor.Hat.Selected = _editor.Hat.Options.Single(hat => hat.Name == CowboyHat);

        AssertSelected(CowboyHat);
        Assert.Equal([CowboyHat], changes);
    }

    [Fact]
    public void AnotherDesign_OnlyChangesThePictures()
    {
        Find(CowboyHat).IsSelected = true;
        Hats.SearchText = "cow";
        var hats = Hats.VisibleHats;
        Assert.Equal("Newest 22", _editor.Hat.Selected?.Picture);

        _appearance.Apply(new AppearanceSettings { HatDesign = HatDesign.Original });
        _editor.RefreshPictures();

        Assert.Same(hats, Hats.VisibleHats);
        AssertSelected(CowboyHat);
        Assert.Equal("Original 22", _editor.Hat.Selected?.Picture);
        Assert.Equal("Original 22", Find(CowboyHat).Option.Picture);
    }

    [Theory]
    [InlineData(TestFigures.Spyro, "45 hats · more in Advanced mode", "Spyro’s Adventure")]
    [InlineData(TestFigures.HotHead, "89 hats · more in Advanced mode", "Spyro’s Adventure", "Giants")]
    [InlineData(TestFigures.BlastZoneTop, "147 hats · more in Advanced mode", "Spyro’s Adventure", "Giants", "SWAP Force")]
    [InlineData(TestFigures.Chopscotch, "266 hats", "Spyro’s Adventure", "Giants", "SWAP Force", "Trap Team", "SuperChargers")]
    public void WithoutAdvancedMode_TheHatsEndWithTheGameOfTheFigure(ushort characterId, string summary, params string[] games)
    {
        var editor = new SkylanderEditorViewModel(TestFigures.Create<SkylanderFile>(characterId), TestFigures.Catalog, new AdvancedModeViewModel());

        Assert.Equal(summary, editor.Hats.Summary);
        Assert.Equal(games, editor.Hats.Games.Tags.Select(tag => tag.Name));
        Assert.Equal(games, editor.Hats.VisibleHats.Skip(1).Select(hat => hat.Option.Game?.Title).Distinct());
        Assert.Equal(editor.Hats.VisibleHats.Select(hat => hat.Option), editor.Hat.Options);
    }

    [Fact]
    public void WithoutAdvancedMode_AHatOfALaterGameStaysOn()
    {
        Find(BeetleHat).IsSelected = true;

        _advancedMode.IsOn = false;
        AssertSelected(BeetleHat);
        Assert.Equal(["Spyro’s Adventure"], Hats.Games.Tags.Select(tag => tag.Name));
        Assert.Equal([BeetleHat], Hats.VisibleHats.Skip(1).Where(hat => hat.Option.Game is not SkylanderGame.SpyrosAdventure).Select(hat => hat.Option.Name));

        Find(CowboyHat).IsSelected = true;
        Find(BeetleHat).IsSelected = true;
        AssertSelected(BeetleHat);

        _advancedMode.IsOn = true;
        AssertSelected(BeetleHat);
        Assert.Equal("266 hats", Hats.Summary);
    }

    [Fact]
    public void AdvancedMode_KeepsTheSearchAndTheFilters()
    {
        var editor = new SkylanderEditorViewModel(TestFigures.Create<SkylanderFile>(TestFigures.HotHead), TestFigures.Catalog, _advancedMode);
        foreach (var game in editor.Hats.Games.Tags.Where(tag => tag.Name is "Giants" or "Trap Team"))
            game.IsSelected = true;
        editor.Hats.SearchText = "helm";

        _advancedMode.IsOn = false;
        AssertGames(SkylanderGame.Giants);

        _advancedMode.IsOn = true;
        AssertGames(SkylanderGame.Giants);
        editor.Hats.Games.Tags.Single(tag => tag.Name == "Trap Team").IsSelected = true;
        AssertGames(SkylanderGame.Giants, SkylanderGame.TrapTeam);

        void AssertGames(params SkylanderGame[] games)
        {
            Assert.Equal(games, editor.Hats.Games.Tags.Where(tag => tag.IsSelected).Select(tag => tag.Kind).Cast<SkylanderGame>());
            Assert.Equal(games, editor.Hats.VisibleHats.Select(hat => hat.Option.Game).OfType<SkylanderGame>().Distinct());
            Assert.All(editor.Hats.VisibleHats, hat => Assert.Contains("helm", hat.Option.Name, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void AnUnknownHat_IsKeptWithoutASelection()
    {
        _figure.HatEquipId = 495;
        var editor = new SkylanderEditorViewModel(_figure, TestFigures.Catalog, new AdvancedModeViewModel());

        Assert.DoesNotContain(editor.Hats.VisibleHats, hat => hat.IsSelected);
        Assert.Equal(495, _figure.HatEquipId);
    }

    private void AssertSelected(string name)
    {
        Assert.Equal([name], Hats.VisibleHats.Where(hat => hat.IsSelected).Select(hat => hat.Option.Name));
        Assert.Equal(name, _editor.Hat.Selected?.Name);
    }

    private OptionViewModel Find(string name) => Hats.VisibleHats.Single(hat => hat.Option.Name == name);

    private FilterTagViewModel FindGame(string name) => Hats.Games.Tags.Single(tag => tag.Name == name);
}
