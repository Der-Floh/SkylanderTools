using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.ViewModels;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class SkylanderListViewModelTests
{
    private readonly FakeVirtualPortal _portal = new();
    private readonly SkylanderListsViewModel _lists;

    public SkylanderListViewModelTests()
    {
        var service = new VirtualPortalService(new VirtualPortalSelector([_portal]), new FakeFigureStore(_portal), TestCatalog.Repository);
        var portal = new SkylanderPortalViewModel(service, TestCatalog.Figures, new FakeNotificationService(), NullLogger<SkylanderPortalViewModel>.Instance);
        _lists = new SkylanderListsViewModel(TestCatalog.Figures, new FakeAssetService(), portal);
        List.ColumnCount = 4;
    }

    private SkylanderListViewModel List => _lists.Current;

    [Fact]
    public void WithoutAFilter_EveryFigureIsShown()
    {
        Assert.False(List.IsFiltered);
        Assert.Equal($"{List.VisibleItems.Count} figures", List.Summary);
    }

    [Fact]
    public void SelectedElements_ShowOnlyTheirFigures()
    {
        var total = List.VisibleItems.Count;

        Find(List.Elements, "Water").IsSelected = true;
        Assert.All(List.VisibleItems, item => Assert.Equal(SkylanderElement.Water, item.Entry.Element));
        var water = List.VisibleItems.Count;
        Assert.Equal($"{water} of {total} figures", List.Summary);

        Find(List.Elements, "Fire").IsSelected = true;
        Assert.InRange(List.VisibleItems.Count, water + 1, total - 1);
        Assert.All(List.VisibleItems, item => Assert.Contains(item.Entry.Element, new SkylanderElement?[] { SkylanderElement.Water, SkylanderElement.Fire }));
    }

    [Fact]
    public void ElementsAndKinds_HaveToMatchBoth()
    {
        Find(List.Elements, "Water").IsSelected = true;
        Find(List.Kinds, "Sidekick").IsSelected = true;

        Assert.NotEmpty(List.VisibleItems);
        Assert.All(List.VisibleItems, item => Assert.Equal((SkylanderElement.Water, "Sidekick"), (item.Entry.Element, item.Entry.SubTypeTag)));
    }

    [Theory]
    [InlineData(SkylanderGame.SwapForce, "SWAP Force")]
    [InlineData(SkylanderGame.TrapTeam, "Trap Master")]
    [InlineData(SkylanderGame.Imaginators, "Creation Crystal")]
    public void Kinds_AreNamedLikeInTheGames(SkylanderGame game, string kind)
    {
        _lists.Show(game);

        Find(List.Kinds, kind).IsSelected = true;

        Assert.NotEmpty(List.VisibleItems);
    }

    [Fact]
    public void ShowAll_DropsFiltersAndSearch()
    {
        var total = List.VisibleItems.Count;
        Find(List.Elements, "Water").IsSelected = true;
        _lists.Search.Text = "no figure is called like this";
        Assert.True(List.HasNoMatches);

        List.ShowAllCommand.Execute(null);

        Assert.Equal(total, List.VisibleItems.Count);
        Assert.False(List.IsFiltered);
        Assert.Empty(_lists.Search.Text);
    }

    [Fact]
    public async Task PlacedFigures_AreMarkedOnTheirCard()
    {
        _lists.Show(SkylanderGame.TrapTeam);
        var card = List.VisibleItems.First(item => item.HasVariants);
        await card.ToggleCommand.ExecuteAsync(null);
        Assert.Equal([card], List.VisibleItems.Where(item => item.IsPlaced));

        card.ChooseNextVariant();
        Assert.False(card.IsPlaced);

        card.ChooseNextVariant();
        Assert.Equal(card.Variants.Count == 2, card.IsPlaced);
    }

    [Fact]
    public void Search_FindsOtherVariantsAndRestoresTheChosenOneAfterwards()
    {
        _lists.Show(SkylanderGame.TrapTeam);
        var before = List.VisibleItems.Select(item => item.Figure).ToList();

        _lists.Search.Text = " legendary ";
        Assert.NotEmpty(List.VisibleItems);
        Assert.All(List.VisibleItems, item => Assert.Contains("Legendary", item.Entry.DisplayName));

        _lists.Search.Text = string.Empty;
        Assert.Equal(before, List.VisibleItems.Select(item => item.Figure));
    }

    [Fact]
    public void Search_KeepsTheOrderOfTheCards()
    {
        var all = List.VisibleItems.ToList();

        foreach (var text in new[] { "s", "sp", "spyro", "sp", "l", string.Empty })
        {
            _lists.Search.Text = text;
            Assert.Equal(all.Where(List.VisibleItems.Contains), List.VisibleItems);
        }
        Assert.Equal(all, List.VisibleItems);
    }

    [Fact]
    public void ChosenVariant_IsShownOnTheCard()
    {
        _lists.Show(SkylanderGame.TrapTeam);
        var card = List.VisibleItems.First(item => item.HasVariants);
        var other = card.Variants.First(variant => !variant.IsShown);

        other.ChooseCommand.Execute(null);

        Assert.Same(other.Figure, card.Figure);
        Assert.Single(card.Variants, variant => variant.IsShown);
        Assert.Contains(other.Label, card.VariantHint);
    }

    [Theory]
    [InlineData(ControllerAction.MoveRight, 1)]
    [InlineData(ControllerAction.MoveDown, 4)]
    [InlineData(ControllerAction.MoveLeft, 0)]
    [InlineData(ControllerAction.MoveUp, 0)]
    public void Highlight_MovesByColumnsAndRows(ControllerAction action, int expectedIndex)
    {
        List.StartNavigation();

        List.MoveHighlight(action);

        Assert.Same(List.VisibleItems[expectedIndex], List.HighlightedItem);
        Assert.Single(List.VisibleItems, item => item.IsHighlighted);
    }

    [Fact]
    public void Highlight_MovesToAVisibleCardWhenTheListChanges()
    {
        List.StartNavigation();

        _lists.Search.Text = "eruptor";
        Assert.Same(List.VisibleItems[0], List.HighlightedItem);

        _lists.Show(SkylanderGame.TrapTeam);
        Assert.Contains(List.HighlightedItem, List.VisibleItems);
    }

    [Fact]
    public void Highlight_IsStillThereWhenTheGameIsShownAgain()
    {
        List.StartNavigation();
        List.MoveHighlight(ControllerAction.MoveDown);
        var highlighted = List.HighlightedItem;

        _lists.Show(SkylanderGame.TrapTeam);
        Assert.Same(List.VisibleItems[0], List.HighlightedItem);
        Assert.False(highlighted!.IsHighlighted);

        _lists.Show(SkylanderGame.SpyrosAdventure);
        Assert.Same(highlighted, List.HighlightedItem);
    }

    [Fact]
    public void EveryGame_KeepsItsFiltersAndVariants()
    {
        _lists.Show(SkylanderGame.TrapTeam);
        var card = List.VisibleItems.First(item => item.HasVariants && item.Entry.Element == SkylanderElement.Water);
        card.ChooseNextVariant();
        var figure = card.Figure;
        Find(List.Elements, "Water").IsSelected = true;
        Find(List.Kinds, "Trap").IsSelected = true;
        var visible = List.VisibleItems;

        _lists.Show(SkylanderGame.Giants);
        Assert.False(List.IsFiltered);
        Find(List.Elements, "Fire").IsSelected = true;

        _lists.Show(SkylanderGame.TrapTeam);
        Assert.Same(visible, List.VisibleItems);
        Assert.Same(figure, card.Figure);
        Assert.Equal(["Water"], List.Elements.Tags.Where(tag => tag.IsSelected).Select(tag => tag.Name));
        Assert.Equal(["Trap"], List.Kinds.Tags.Where(tag => tag.IsSelected).Select(tag => tag.Name));
        Assert.Equal([SkylanderGame.TrapTeam], _lists.Opened.Where(list => list.IsShown).Select(list => list.Game));
    }

    [Fact]
    public void Search_AppliesToEveryGame()
    {
        _lists.Search.Text = "eruptor";

        foreach (var game in new[] { SkylanderGame.SwapForce, SkylanderGame.TrapTeam, SkylanderGame.SwapForce })
        {
            _lists.Show(game);
            Assert.NotEmpty(List.VisibleItems);
            Assert.All(List.VisibleItems, item => Assert.Contains("eruptor", item.Entry.DisplayName, StringComparison.OrdinalIgnoreCase));
        }

        List.ShowAllCommand.Execute(null);
        Assert.All(_lists.Opened, list => Assert.False(list.IsFiltered));
    }

    [Fact]
    public void AFilterThatHidesNothingMore_KeepsTheList()
    {
        Find(List.Elements, "Water").IsSelected = true;
        var visible = List.VisibleItems;

        _lists.Search.Text = " ";

        Assert.Same(visible, List.VisibleItems);
    }

    [Fact]
    public async Task ToggleHighlighted_AddsAndRemovesTheFigure()
    {
        List.StartNavigation();

        await List.ToggleHighlightedAsync();
        Assert.Equal("0:0/0", _portal.Content);

        await List.ToggleHighlightedAsync();
        Assert.Empty(_portal.Content);
    }

    private static FilterTagViewModel Find(FilterGroupViewModel group, string name) => group.Tags.Single(tag => tag.Name == name);
}
