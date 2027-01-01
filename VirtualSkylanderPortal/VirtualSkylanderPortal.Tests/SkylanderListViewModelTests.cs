using Avalonia.Headless.XUnit;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.ViewModels;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public class SkylanderListViewModelTests
{
    private readonly FakeVirtualPortal _portal = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeNotificationService _notifications = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly SkylanderPortalViewModel _portalPanel;
    private readonly SkylanderListsViewModel _lists;

    public SkylanderListViewModelTests()
    {
        var service = _portal.CreateService();
        var contents = TestCatalog.CreateContents(_portal.Store);
        var figures = TestCatalog.CreateFigures(_portal.Store, contents);
        _portalPanel = new SkylanderPortalViewModel(service, figures, contents, _settings, _notifications, NullLogger<SkylanderPortalViewModel>.Instance);
        var copies = new FigureCopiesViewModel(_portalPanel, _portal.Store, contents, _dialogs, _notifications, NullLogger<FigureCopiesViewModel>.Instance);
        _lists = new SkylanderListsViewModel(figures, contents, new FakeAssetService(), _settings, _portalPanel, copies);
        List.ColumnCount = 4;
    }

    private SkylanderListViewModel List => _lists.Current;

    [AvaloniaFact]
    public void WithoutAFilter_EveryFigureIsShown()
    {
        Assert.False(List.IsFiltered);
        Assert.Equal($"{List.VisibleItems.Count} figures", List.Summary);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
    public void ElementsAndKinds_HaveToMatchBoth()
    {
        Find(List.Elements, "Water").IsSelected = true;
        Find(List.Kinds, "Sidekick").IsSelected = true;

        Assert.NotEmpty(List.VisibleItems);
        Assert.All(List.VisibleItems, item => Assert.Equal((SkylanderElement.Water, "Sidekick"), (item.Entry.Element, item.Entry.SubTypeTag)));
    }

    [AvaloniaTheory]
    [InlineData(SkylanderGame.SwapForce, "SWAP Force")]
    [InlineData(SkylanderGame.TrapTeam, "Trap Master")]
    [InlineData(SkylanderGame.Imaginators, "Creation Crystal")]
    public void Kinds_AreNamedLikeInTheGames(SkylanderGame game, string kind)
    {
        _lists.Show(game);

        Find(List.Kinds, kind).IsSelected = true;

        Assert.NotEmpty(List.VisibleItems);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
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

    [AvaloniaFact]
    public void ChosenVariant_IsShownOnTheCard()
    {
        _lists.Show(SkylanderGame.TrapTeam);
        var card = List.VisibleItems.First(item => item.HasVariants);
        var other = card.Variants.First(variant => !variant.IsShown);

        other.ChooseCommand.Execute(null);

        Assert.Same(other.Figure, card.Figure);
        Assert.Single(card.Variants, variant => variant.IsShown);
        Assert.Contains(other.Name, card.VariantHint);
    }

    [AvaloniaFact]
    public async Task AFigureThatIsUsedForTheFirstTime_ShowsItsLevel()
    {
        var card = FindCard("Whirlwind");
        var total = List.VisibleItems.Count;
        Assert.Equal((null, "Whirlwind"), (card.Figure.Subtitle, card.FullName));

        await card.ToggleCommand.ExecuteAsync(null);

        Assert.Equal(("Level 1", "Whirlwind, Level 1"), (card.Figure.Subtitle, card.FullName));
        Assert.Equal($"{total} figures · 1 used", List.Summary);
        Find(List.Elements, "Air").IsSelected = true;
        Assert.Equal($"{List.VisibleItems.Count} of {total} figures", List.Summary);
    }

    [AvaloniaFact]
    public async Task EveryVariant_HasItsOwnLevel()
    {
        _portal.Store.Save<SkylanderFile>(TestCatalog.WhirlwindSeries2, whirlwind => whirlwind.Experience = SkylanderLevels.GetExperience(6));
        await ShowAsync(SkylanderGame.Giants);

        var card = FindCard("Whirlwind");

        Assert.Equal(["Series 2 · Level 6", "Polar"], card.Variants.Select(variant => variant.Label));
        Assert.Equal(("Series 2 · Level 6", "Variant: Series 2 (2 to choose from)"), (card.Figure.Subtitle, card.VariantHint));
    }

    [AvaloniaFact]
    public async Task AnotherFigureOfTheSameKind_IsShownAtOnce()
    {
        var card = FindCard("Whirlwind");
        var cards = List.VisibleItems;
        Assert.Equal((true, false), (card.CanAdd, card.CanDelete));

        await card.AddAnotherCommand.ExecuteAsync(null);

        Assert.Equal(("(2) · Level 1", "Whirlwind (2), Level 1"), (card.Figure.Subtitle, card.FullName));
        Assert.Equal(["Base · Level 1", "Base (2) · Level 1"], card.Variants.Select(variant => variant.Label));
        Assert.Equal((true, true, "Variant: Base (2) (2 to choose from)"), (card.HasVariants, card.CanDelete, card.VariantHint));
        Assert.Same(cards, List.VisibleItems);
        Assert.Contains(card, cards);
    }

    [AvaloniaFact]
    public async Task AFigureThatCantBeAdded_ChangesNothing()
    {
        _portal.Store.Broken = TestCatalog.Whirlwind;
        var card = FindCard("Whirlwind");

        await card.AddAnotherCommand.ExecuteAsync(null);

        Assert.Equal(["Error: Disk full"], _notifications.Messages);
        Assert.False(card.HasVariants);
    }

    [AvaloniaFact]
    public async Task Delete_AsksFirst_AndTakesTheFigureOffThePortal()
    {
        var card = FindCard("Whirlwind");
        await card.AddAnotherCommand.ExecuteAsync(null);
        await card.ToggleCommand.ExecuteAsync(null);
        var second = card.Figure.Chip!;
        Assert.Equal((second.File, true), (_portal.OpenFiles[0], card.IsPlaced));

        _dialogs.Answer = false;
        await card.DeleteCommand.ExecuteAsync(null);
        Assert.Equal((2, second), (card.Variants.Count, card.Figure.Chip));

        _dialogs.Answer = true;
        await card.DeleteCommand.ExecuteAsync(null);
        Assert.Empty(_portal.Content);
        Assert.Null(_portal.Store.Read(second));
        Assert.Equal((FakeFigureStore.GetChip(TestCatalog.Whirlwind), "Level 1", false), (card.Figure.Chip, card.Figure.Subtitle, card.CanDelete));
        Assert.Contains(card, List.VisibleItems);
    }

    [AvaloniaFact]
    public async Task Delete_KeepsAFigureThatIsLoadedElsewhere()
    {
        var card = FindCard("Whirlwind");
        await _portalPanel.RefreshAsync();
        await card.AddAnotherCommand.ExecuteAsync(null);
        _portal.OpenFiles.Add(7, card.Figure.Chip!.File!);

        await card.DeleteCommand.ExecuteAsync(null);

        Assert.Equal("Error: Whirlwind is loaded in Fake, so it can’t be deleted. Take it off there first.", _notifications.Messages[^1]);
        Assert.Equal(2, card.Variants.Count);
    }

    [AvaloniaFact]
    public async Task Delete_KeepsAHalfThatAnotherFigureNeeds()
    {
        _lists.Show(SkylanderGame.SwapForce);
        var card = FindCard("Hoot Loop");
        await card.AddAnotherCommand.ExecuteAsync(null);
        var second = card.Figure.Chips;
        Assert.Equal(["(2)", "(2)"], second.Select(chip => chip.Suffix));
        _portal.Store.Add(TestCatalog.HootLoopTop);
        await _lists.RefreshAsync();

        await card.DeleteCommand.ExecuteAsync(null);
        Assert.All(second, chip => Assert.Null(_portal.Store.Read(chip)));

        card.Variants.Single(variant => variant.Figure.Chip!.Suffix == "(3)").ChooseCommand.Execute(null);
        await card.DeleteCommand.ExecuteAsync(null);
        Assert.All(new[] { TestCatalog.HootLoopTop, TestCatalog.HootLoopBottom }, half => Assert.NotNull(_portal.Store.Read(FakeFigureStore.GetChip(half))));
        Assert.False(card.CanDelete);
    }

    [AvaloniaFact]
    public async Task AnotherCrystalOfTheSameKind_IsForAnotherImaginator()
    {
        _portal.Store.Save<CreationCrystalFile>(TestCatalog.AirCrystalLantern, crystal => crystal.Nickname = "Nimbus");
        _portal.Store.Save<CreationCrystalFile>(TestCatalog.AirCrystalAngel, crystal => crystal.Nickname = "Breeze");
        await ShowAsync(SkylanderGame.Imaginators);
        var card = FindCard("Nimbus");
        Assert.DoesNotContain(List.VisibleItems, item => item.Figure.Name == "Air Creation Crystal");
        Assert.False(card.CanDelete);

        await card.AddAnotherCommand.ExecuteAsync(null);
        Assert.Equal("Nimbus", card.Figure.Name);
        var second = FindCard("Air Creation Crystal");
        Assert.Equal((TestCatalog.AirCrystalLantern, "Lantern (2)"), (second.Entry, second.Figure.Subtitle));
        Assert.Equal(["Added: Air Creation Crystal (Lantern) (2) is in the list now."], _notifications.Messages);
        Assert.Equal((true, true), (card.CanDelete, second.CanDelete));

        await card.DeleteCommand.ExecuteAsync(null);
        Assert.DoesNotContain(card, List.VisibleItems);
        Assert.Equal((second, false), (FindCard("Air Creation Crystal"), second.CanDelete));
    }

    [AvaloniaFact]
    public async Task FiguresThatWouldBeNoDifferent_CantBeAdded()
    {
        Assert.False(List.VisibleItems.First(item => item.Entry is ItemEntry).CanAdd);

        await PutOnPortalAsync("Hoot Loop");
        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Top);
        Assert.All(List.VisibleItems, item => Assert.Equal((false, false), (item.CanAdd, item.CanDelete)));
    }

    [AvaloniaFact]
    public async Task OnlyTheFigureThatIsThere_CountsAsPlaced()
    {
        var card = FindCard("Whirlwind");
        await card.AddAnotherCommand.ExecuteAsync(null);
        await card.ToggleCommand.ExecuteAsync(null);

        card.ChooseNextVariant();
        Assert.False(card.IsPlaced);

        await card.ToggleCommand.ExecuteAsync(null);
        Assert.Equal((true, "0:0/0", card.Figure.Chip!.File), (card.IsPlaced, _portal.Content, _portal.OpenFiles[0]));
        card.ChooseNextVariant();
        Assert.False(card.IsPlaced);
    }

    [AvaloniaFact]
    public async Task AHalfToPick_CanBeAnotherOneOfTheSameKind()
    {
        await PutOnPortalAsync("Hoot Loop");
        var top = Assert.Single(_portal.Store.Add(TestCatalog.HootLoopTop));
        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Top);
        var card = FindCard("Hoot Loop");
        Assert.True(card.IsPlaced);

        card.Variants.Single(variant => variant.Figure.Chip == top).ChooseCommand.Execute(null);
        Assert.False(card.IsPlaced);
        await card.ToggleCommand.ExecuteAsync(null);

        Assert.Equal(top.File, _portal.OpenFiles[0]);
        Assert.False(_portalPanel.IsSwapping);
    }

    [AvaloniaFact]
    public async Task Search_IgnoresLevels()
    {
        await FindCard("Whirlwind").ToggleCommand.ExecuteAsync(null);

        _lists.Search.Text = "level";

        Assert.True(List.HasNoMatches);
    }

    [AvaloniaTheory]
    [InlineData(ControllerAction.MoveRight, 1)]
    [InlineData(ControllerAction.MoveDown, 4)]
    [InlineData(ControllerAction.ScrollDown, 4)]
    [InlineData(ControllerAction.MoveLeft, 0)]
    [InlineData(ControllerAction.MoveUp, 0)]
    [InlineData(ControllerAction.ScrollUp, 0)]
    public void Highlight_MovesByColumnsAndRows(ControllerAction action, int expectedIndex)
    {
        List.StartNavigation();

        List.MoveHighlight(action);

        Assert.Same(List.VisibleItems[expectedIndex], List.HighlightedItem);
        Assert.Single(List.VisibleItems, item => item.IsHighlighted);
    }

    [AvaloniaFact]
    public void Highlight_MovesToAVisibleCardWhenTheListChanges()
    {
        List.StartNavigation();

        _lists.Search.Text = "eruptor";
        Assert.Same(List.VisibleItems[0], List.HighlightedItem);

        _lists.Show(SkylanderGame.TrapTeam);
        Assert.Contains(List.HighlightedItem, List.VisibleItems);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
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
        Assert.Same(List, Assert.Single(_lists.Opened, list => list.IsShown));
    }

    [AvaloniaFact]
    public void OlderFigures_AreAddedToEveryLaterGame()
    {
        Assert.Null(List.OlderFigures);
        var first = List.VisibleItems.ToList();
        _lists.Show(SkylanderGame.TrapTeam);
        var trapTeam = List;
        var ownCards = List.VisibleItems.ToList();
        _lists.Show(SkylanderGame.Giants);
        var ownCount = List.VisibleItems.Count;

        List.OlderFigures!.AreShown = true;
        Assert.InRange(List.VisibleItems.Count, ownCount + 1, ownCount + first.Count);
        Assert.Equal($"{List.VisibleItems.Count} figures", List.Summary);
        Assert.Equal(TestCatalog.Warnado, FindCard("Warnado").Entry);
        Assert.Equal(["Base", "Series 2", "Polar"], FindCard("Whirlwind").Variants.Select(variant => variant.Name));
        Assert.True(_settings.Current.Figures.ShowOlder);

        Assert.False(trapTeam.IsShown);
        Assert.Equal(ownCards, trapTeam.VisibleItems);
        _lists.Show(SkylanderGame.TrapTeam);
        Assert.Same(trapTeam, List);
        Assert.Equal(ownCards, List.VisibleItems.Where(ownCards.Contains));
        Assert.Contains(List.VisibleItems, item => item.Entry.Game == SkylanderGame.Giants);

        List.OlderFigures!.AreShown = false;
        Assert.Equal(ownCards, List.VisibleItems);
        _lists.Show(SkylanderGame.SpyrosAdventure);
        Assert.Equal(first, List.VisibleItems);
    }

    [AvaloniaFact]
    public void OlderFigures_AreStillThereAfterARestart()
    {
        _settings.Current.Figures.ShowOlder = true;

        _lists.Show(SkylanderGame.Giants);

        Assert.True(List.OlderFigures!.AreShown);
        Assert.NotNull(FindCard("Warnado"));
    }

    [AvaloniaFact]
    public void OlderFigures_ComeWithTheirFilters()
    {
        _lists.Show(SkylanderGame.TrapTeam);
        Find(List.Elements, "Water").IsSelected = true;
        Assert.DoesNotContain(List.Kinds.Tags, tag => tag.Name == "Giant");

        List.OlderFigures!.AreShown = true;
        Assert.Equal(["Water"], List.Elements.Tags.Where(tag => tag.IsSelected).Select(tag => tag.Name));
        Assert.All(List.VisibleItems, item => Assert.Equal(SkylanderElement.Water, item.Entry.Element));
        Find(List.Kinds, "Giant").IsSelected = true;
        Assert.Equal(["Thumpback"], List.VisibleItems.Select(item => item.Figure.Name));

        List.OlderFigures.AreShown = false;
        Assert.Equal((false, true), (List.Kinds.HasSelection, List.Elements.HasSelection));
        Assert.All(List.VisibleItems, item => Assert.Equal((SkylanderGame.TrapTeam, SkylanderElement.Water), (item.Entry.Game!.Value, item.Entry.Element!.Value)));
    }

    [AvaloniaFact]
    public void Filters_FindOtherVariantsAndRestoreTheChosenOneAfterwards()
    {
        _settings.Current.Figures.ShowOlder = true;
        _lists.Show(SkylanderGame.TrapTeam);
        var card = FindCard("Terrabite");
        Assert.Equal("Mini", card.Entry.SubTypeTag);

        Find(List.Kinds, "Sidekick").IsSelected = true;
        Assert.Contains(card, List.VisibleItems);
        Assert.All(List.VisibleItems, item => Assert.Equal("Sidekick", item.Entry.SubTypeTag));

        List.ShowAllCommand.Execute(null);
        Assert.Equal("Mini", card.Entry.SubTypeTag);
    }

    [AvaloniaFact]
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

    [AvaloniaFact]
    public void AFilterThatHidesNothingMore_KeepsTheList()
    {
        Find(List.Elements, "Water").IsSelected = true;
        var visible = List.VisibleItems;

        _lists.Search.Text = " ";

        Assert.Same(visible, List.VisibleItems);
    }

    [AvaloniaFact]
    public async Task ToggleHighlighted_AddsAndRemovesTheFigure()
    {
        List.StartNavigation();

        await List.ToggleHighlightedAsync();
        Assert.Equal("0:0/0", _portal.Content);

        await List.ToggleHighlightedAsync();
        Assert.Empty(_portal.Content);
    }

    [AvaloniaFact]
    public async Task SwappingAHalf_ShowsTheHalvesToPickFrom()
    {
        await PutOnPortalAsync("Hoot Loop");
        var figures = List;

        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Bottom);
        Assert.NotSame(figures, List);
        Assert.Same(_portalPanel.Swap, List.Swap);
        Assert.Equal("16 bottom halves", List.Summary);
        Assert.Null(List.OlderFigures);
        Assert.False(List.Kinds.IsUseful);
        Assert.Equal(["Hoot Loop"], List.VisibleItems.Where(item => item.IsPlaced).Select(item => item.Figure.Name));
        Assert.All(List.VisibleItems, item => Assert.NotNull(item.Figure.Details));
        Assert.All(List.VisibleItems, item => Assert.Null(((IFigureSource)item).Figure));

        await FindCard("Hoot Ranger").ToggleCommand.ExecuteAsync(null);
        Assert.Equal("Hoot Ranger", _portalPanel.Places[0].Figure?.Name);
        Assert.Same(figures, List);
        Assert.Equal([figures], _lists.Opened.Where(list => list.IsShown));
        Assert.DoesNotContain(_lists.Opened, list => list.Swap is not null);
        Assert.Equal(["Free Ranger", "Hoot Loop"], List.VisibleItems.Where(item => item.IsPlaced).Select(item => item.Figure.Name).Order());
    }

    [AvaloniaFact]
    public async Task SwappingAHalf_LeavesTheListOfTheGameAsItWas()
    {
        await PutOnPortalAsync("Hoot Loop");
        _lists.Search.Text = "loop";
        Find(List.Elements, "Magic").IsSelected = true;
        var visible = List.VisibleItems;

        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Top);
        Assert.Empty(_lists.Search.Text);
        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Bottom);
        Assert.Equal("16 bottom halves", List.Summary);
        _lists.Search.Text = "climb";
        Assert.Equal(["Hoot Buckler", "Hoot Rise"], List.VisibleItems.Select(item => item.Figure.Name).Order());

        _portalPanel.CancelSwapCommand.Execute(null);
        Assert.Equal("loop", _lists.Search.Text);
        Assert.Same(visible, List.VisibleItems);
        Assert.Equal("Hoot Loop", _portalPanel.Places[0].Figure?.Name);
    }

    [AvaloniaFact]
    public async Task SwappingAHalf_EndsWithTheHalfThatIsThereOrWithAnotherGame()
    {
        await PutOnPortalAsync("Hoot Loop");

        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Top);
        await FindCard("Hoot Loop").ToggleCommand.ExecuteAsync(null);
        Assert.False(_portalPanel.IsSwapping);
        Assert.Equal("Hoot Loop", _portalPanel.Places[0].Figure?.Name);

        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Top);
        _lists.Show(SkylanderGame.Giants);
        Assert.False(_portalPanel.IsSwapping);
        Assert.Null(List.Swap);
        Assert.DoesNotContain(List.VisibleItems, item => item.Entry.Game != SkylanderGame.Giants);
    }

    [AvaloniaFact]
    public async Task SpecialVersions_CanBePickedAsAHalf()
    {
        await PutOnPortalAsync("Hoot Loop");
        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Top);

        _lists.Search.Text = "Dark Blast";
        await FindCard("Dark Blast Loop").ToggleCommand.ExecuteAsync(null);
        Assert.Equal("Dark Blast Loop", _portalPanel.Places[0].Figure?.Name);

        _portalPanel.Places[0].SwapCommand.Execute(SwapForceHalf.Bottom);
        var card = List.VisibleItems.Single(item => item.Figure.Name == "Dark Blast Zone");
        Assert.Equal("Rocket", card.Figure.Subtitle);
        card.ChooseNextVariant();
        Assert.Equal(("Dark Blast Zone", "Rocket · Dark"), (card.Figure.Name, card.Figure.Subtitle));
    }

    [AvaloniaFact]
    public async Task AnImaginatorThatIsCreatedInTheGame_TakesOverTheCardOfItsCrystal()
    {
        _lists.Show(SkylanderGame.Imaginators);
        var card = FindCard("Air Creation Crystal");
        while (card.Entry != TestCatalog.AirCrystalLantern)
            card.ChooseNextVariant();
        await card.ToggleCommand.ExecuteAsync(null);
        HighlightCard(card);
        card.PropertyChanged += (_, _) => Assert.StartsWith("Variant: ", card.VariantHint, StringComparison.Ordinal);
        var (cards, count, index) = (List.VisibleItems, List.VisibleItems.Count, List.VisibleItems.IndexOf(card));

        _portal.Store.Save<CreationCrystalFile>(TestCatalog.AirCrystalLantern, crystal => (crystal.Nickname, crystal.Experience) = ("Nimbus", ImaginatorLevels.GetExperience(2)));
        await _portalPanel.RefreshAsync();

        Assert.Equal(("Nimbus", "Air · Level 2", "Lantern"), (card.Figure.Name, card.Figure.Details, Assert.Single(card.Variants).Name));
        Assert.Equal((true, true, false), (card.IsPlaced, card.IsHighlighted, card.HasVariants));
        Assert.Same(cards, List.VisibleItems);
        Assert.Equal((count + 1, index), (List.VisibleItems.Count, List.VisibleItems.IndexOf(card)));
        Assert.Equal($"{count + 1} figures · 1 used", List.Summary);
        var others = List.VisibleItems[index + 1];
        Assert.Equal(("Air Creation Crystal", false), (others.Figure.Name, others.IsPlaced));
        Assert.DoesNotContain(others.Variants, variant => variant.Figure.Entry == TestCatalog.AirCrystalLantern);

        _portal.Store.Save<CreationCrystalFile>(TestCatalog.AirCrystalLantern, crystal => crystal.Nickname = null);
        await _portalPanel.RefreshAsync();
        Assert.Equal(count, List.VisibleItems.Count);
        Assert.Equal(("Air Creation Crystal", TestCatalog.AirCrystalLantern, true), (card.Figure.Name, card.Entry, card.IsPlaced));
        Assert.Same(card, FindCard("Air Creation Crystal"));
    }

    [AvaloniaFact]
    public async Task AVillainThatIsTrappedRightBeforeItsTrapIsTakenOff_IsShown()
    {
        _lists.Show(SkylanderGame.TrapTeam);
        var card = FindCard("Drafty Decanter");
        Assert.Equal("Empty", card.Figure.Details);
        await card.ToggleCommand.ExecuteAsync(null);

        _portal.Store.Save<TrapFile>(TestCatalog.DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        await card.ToggleCommand.ExecuteAsync(null);

        Assert.False(card.IsPlaced);
        Assert.Equal(("The Gulper", "Villain 9"), (card.Figure.Details, card.Figure.Content?.Picture));
        Assert.Equal("Drafty Decanter, The Gulper", card.FullName);
    }

    [AvaloniaFact]
    public async Task AFileThatAnotherProgramChanged_IsNoticedWhenTheGameIsShownAgain()
    {
        _lists.Show(SkylanderGame.TrapTeam);
        _portal.Store.Save<TrapFile>(TestCatalog.DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);

        _lists.Show(SkylanderGame.Giants);
        await ShowAsync(SkylanderGame.TrapTeam);

        Assert.Equal("The Gulper", FindCard("Drafty Decanter").Figure.Details);
    }

    [AvaloniaTheory]
    [InlineData(SkylanderGame.TrapTeam, "gulp", "Drafty Decanter")]
    [InlineData(SkylanderGame.Imaginators, "stormf", "Stormfeather")]
    [InlineData(SkylanderGame.Imaginators, "air creation crystal (angel)", "Stormfeather")]
    public async Task Search_FindsVillainsAndImaginators(SkylanderGame game, string text, string expected)
    {
        _portal.Store.Save<TrapFile>(TestCatalog.DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        _portal.Store.Save<CreationCrystalFile>(TestCatalog.AirCrystalAngel, crystal => crystal.Nickname = "Stormfeather");
        await ShowAsync(game);

        _lists.Search.Text = text;

        Assert.Equal([expected], List.VisibleItems.Select(item => item.Figure.Name));
    }

    [AvaloniaFact]
    public async Task Search_FindsEmptyTraps()
    {
        _portal.Store.Save<TrapFile>(TestCatalog.DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
        await ShowAsync(SkylanderGame.TrapTeam);
        Find(List.Kinds, "Trap").IsSelected = true;
        var traps = List.VisibleItems.ToList();

        _lists.Search.Text = "empty";

        Assert.Equal(["Drafty Decanter"], traps.Except(List.VisibleItems).Select(item => item.Figure.Name));
    }

    private Task ShowAsync(SkylanderGame game)
    {
        _lists.Show(game);
        return _lists.RefreshAsync();
    }

    private void HighlightCard(SkylanderItemViewModel card)
    {
        List.StartNavigation();
        while (List.HighlightedItem != card)
            List.MoveHighlight(ControllerAction.MoveRight);
    }

    private async Task PutOnPortalAsync(string name)
    {
        _lists.Show(SkylanderGame.SwapForce);
        await FindCard(name).ToggleCommand.ExecuteAsync(null);
    }

    private SkylanderItemViewModel FindCard(string name) => List.VisibleItems.Single(item => item.Figure.Name == name);

    private static FilterTagViewModel Find(FilterGroupViewModel group, string name) => group.Tags.Single(tag => tag.Name == name);
}
