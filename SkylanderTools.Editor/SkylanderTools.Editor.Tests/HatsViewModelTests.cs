using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Extensions;
using SkylanderTools.Editor.Tests.Fakes;
using SkylanderTools.Editor.ViewModels.Editors;

using Xunit;

namespace SkylanderTools.Editor.Tests;

public sealed class HatsViewModelTests
{
    private const string CowboyHat = "Cowboy Hat";

    private readonly SkylanderFile _figure = TestFigures.Create<SkylanderFile>(TestFigures.Spyro);
    private readonly FakeAppearanceService _appearance = new();
    private readonly SkylanderEditorViewModel _editor;

    public HatsViewModelTests() => _editor = new(_figure, TestFigures.CreateCatalog(_appearance), new AdvancedModeViewModel());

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
