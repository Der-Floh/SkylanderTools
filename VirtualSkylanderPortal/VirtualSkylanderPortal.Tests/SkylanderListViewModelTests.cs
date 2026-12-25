using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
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
    private readonly SkylanderListViewModel _list;

    public SkylanderListViewModelTests()
    {
        var service = new VirtualPortalService(new VirtualPortalSelector([_portal]), new FakeFigureStore(_portal), TestCatalog.Repository);
        var portal = new SkylanderPortalViewModel(service, TestCatalog.Figures, new FakeNotificationService(), NullLogger<SkylanderPortalViewModel>.Instance);
        _list = new SkylanderListViewModel(TestCatalog.Figures, new FakeAssetService(), portal) { ColumnCount = 4 };
        _list.Load(SkylanderGame.SpyrosAdventure);
    }

    [Fact]
    public void WithoutAFilter_EveryFigureIsShown()
    {
        Assert.False(_list.IsFiltered);
        Assert.Equal($"{_list.VisibleItems.Count} figures", _list.Summary);
    }

    [Fact]
    public void SelectedElements_ShowOnlyTheirFigures()
    {
        var total = _list.VisibleItems.Count;

        Find(_list.Elements, "Water").IsSelected = true;
        Assert.All(_list.VisibleItems, item => Assert.Equal(SkylanderElement.Water, item.Entry.Element));
        var water = _list.VisibleItems.Count;
        Assert.Equal($"{water} of {total} figures", _list.Summary);

        Find(_list.Elements, "Fire").IsSelected = true;
        Assert.InRange(_list.VisibleItems.Count, water + 1, total - 1);
        Assert.All(_list.VisibleItems, item => Assert.Contains(item.Entry.Element, new SkylanderElement?[] { SkylanderElement.Water, SkylanderElement.Fire }));
    }

    [Fact]
    public void ElementsAndKinds_HaveToMatchBoth()
    {
        Find(_list.Elements, "Water").IsSelected = true;
        Find(_list.Kinds, "Sidekick").IsSelected = true;

        Assert.NotEmpty(_list.VisibleItems);
        Assert.All(_list.VisibleItems, item => Assert.Equal((SkylanderElement.Water, "Sidekick"), (item.Entry.Element, item.Entry.SubTypeTag)));
    }

    [Theory]
    [InlineData(SkylanderGame.SwapForce, "SWAP Force")]
    [InlineData(SkylanderGame.TrapTeam, "Trap Master")]
    [InlineData(SkylanderGame.Imaginators, "Creation Crystal")]
    public void Kinds_AreNamedLikeInTheGames(SkylanderGame game, string kind)
    {
        _list.Load(game);

        Find(_list.Kinds, kind).IsSelected = true;

        Assert.NotEmpty(_list.VisibleItems);
    }

    [Fact]
    public void ShowAll_DropsFiltersAndSearch()
    {
        var total = _list.VisibleItems.Count;
        Find(_list.Elements, "Water").IsSelected = true;
        _list.SearchText = "no figure is called like this";
        Assert.True(_list.HasNoMatches);

        _list.ShowAllCommand.Execute(null);

        Assert.Equal(total, _list.VisibleItems.Count);
        Assert.False(_list.IsFiltered);
        Assert.Empty(_list.SearchText);
    }

    [Fact]
    public async Task PlacedFigures_AreMarkedOnTheirCard()
    {
        _list.Load(SkylanderGame.TrapTeam);
        var card = _list.VisibleItems.First(item => item.HasVariants);
        await card.ToggleCommand.ExecuteAsync(null);
        Assert.Equal([card], _list.VisibleItems.Where(item => item.IsPlaced));

        card.ChooseNextVariant();
        Assert.False(card.IsPlaced);

        card.ChooseNextVariant();
        Assert.Equal(card.Variants.Count == 2, card.IsPlaced);
    }

    [Fact]
    public void Search_FindsOtherVariantsAndRestoresTheChosenOneAfterwards()
    {
        _list.Load(SkylanderGame.TrapTeam);
        var before = _list.VisibleItems.Select(item => item.Figure).ToList();

        _list.SearchText = " legendary ";
        Assert.NotEmpty(_list.VisibleItems);
        Assert.All(_list.VisibleItems, item => Assert.Contains("Legendary", item.Entry.DisplayName));

        _list.SearchText = string.Empty;
        Assert.Equal(before, _list.VisibleItems.Select(item => item.Figure));
    }

    [Fact]
    public void Search_KeepsTheOrderOfTheCards()
    {
        var all = _list.VisibleItems.ToList();

        foreach (var text in new[] { "s", "sp", "spyro", "sp", "l", string.Empty })
        {
            _list.SearchText = text;
            Assert.Equal(all.Where(_list.VisibleItems.Contains), _list.VisibleItems);
        }
        Assert.Equal(all, _list.VisibleItems);
    }

    [Fact]
    public void ChosenVariant_IsShownOnTheCard()
    {
        _list.Load(SkylanderGame.TrapTeam);
        var card = _list.VisibleItems.First(item => item.HasVariants);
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
        _list.StartNavigation();

        _list.MoveHighlight(action);

        Assert.Same(_list.VisibleItems[expectedIndex], _list.HighlightedItem);
        Assert.Single(_list.VisibleItems, item => item.IsHighlighted);
    }

    [Fact]
    public void Highlight_MovesToAVisibleCardWhenTheListChanges()
    {
        _list.StartNavigation();

        _list.SearchText = "eruptor";
        Assert.Same(_list.VisibleItems[0], _list.HighlightedItem);

        _list.Load(SkylanderGame.TrapTeam);
        Assert.Contains(_list.HighlightedItem, _list.VisibleItems);
    }

    [Fact]
    public async Task ToggleHighlighted_AddsAndRemovesTheFigure()
    {
        _list.StartNavigation();

        await _list.ToggleHighlightedAsync();
        Assert.Equal("0:0/0", _portal.Content);

        await _list.ToggleHighlightedAsync();
        Assert.Empty(_portal.Content);
    }

    private static FilterTagViewModel Find(FilterGroupViewModel group, string name) => group.Tags.Single(tag => tag.Name == name);
}
