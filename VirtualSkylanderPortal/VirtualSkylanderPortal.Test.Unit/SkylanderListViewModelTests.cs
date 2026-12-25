using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Gui.Core.Service.PortalServ;
using VirtualSkylanderPortal.Gui.Core.ViewModels;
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
    public void DisabledTags_HideTheirFigures()
    {
        var total = _list.VisibleItems.Count;
        var water = _list.FilterGroups.SelectMany(group => group.Tags).Single(tag => tag.Name == nameof(SkylanderElement.Water));

        water.IsEnabled = false;

        Assert.DoesNotContain(_list.VisibleItems, item => item.Entry.Element == SkylanderElement.Water);
        Assert.InRange(_list.VisibleItems.Count, 1, total - 1);

        water.IsEnabled = true;
        Assert.Equal(total, _list.VisibleItems.Count);
    }

    [Fact]
    public void DisablingEveryType_HidesEverything()
    {
        foreach (var tag in _list.FilterGroups[1].Tags)
            tag.IsEnabled = false;

        Assert.Empty(_list.VisibleItems);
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
        Assert.False(other.ChooseCommand.CanExecute(null));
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
}
