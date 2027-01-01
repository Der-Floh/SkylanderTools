using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Material3.Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.FocusServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Avalonia.Views;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Figures;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Extensions;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.PortalServ;
using VirtualSkylanderPortal.Tests.Fakes;
using VirtualSkylanderPortal.ViewModels;
using VirtualSkylanderPortal.Views;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public sealed partial class MainWindowTests
{
    private readonly FakeVirtualPortal _portal = new();
    private readonly FakeControllerService _controller = new();
    private readonly FakeWindowFocusService _focus = new();
    private readonly FakeNotificationService _notifications = new();
    private IPictureStore _pictures = new EmptyPictureStore();

    [AvaloniaFact]
    public Task DraggingACardOntoAPlace_PutsTheFigureThere() => RunAsync(window =>
    {
        var view = window.GetVisualDescendants().OfType<MainView>().Single();
        var card = Center(window, GetCards(window)[0]);
        var place = GetPlaces(window)[2];

        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(Center(window, place));

        Assert.Contains("drop-target", place.Classes);
        Assert.True(GetDragPreview(window).IsVisible);
        Assert.Equal(nameof(StandardCursorType.Hand), view.Cursor?.ToString());

        window.MouseUp(Center(window, place), MouseButton.Left);

        Assert.Equal("2:0/0", _portal.Content);
        Assert.DoesNotContain("drop-target", place.Classes);
        Assert.Null(view.Cursor);
    });

    [AvaloniaFact]
    public Task DraggingAFigureOffThePortal_RemovesIt() => RunAsync(window =>
    {
        ViewModel(window).Figures.Current.VisibleItems[0].ToggleCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("0:0/0", _portal.Content);

        window.MouseDown(Center(window, GetPlaces(window)[0]), MouseButton.Left);
        window.MouseMove(Center(window, GetCards(window)[0]));
        window.MouseUp(Center(window, GetCards(window)[0]), MouseButton.Left);

        Assert.Empty(_portal.Content);
    });

    [AvaloniaFact]
    public Task ASecondFinger_DoesNotDisturbTheDrag() => RunAsync(window =>
    {
        ViewModel(window).Figures.Current.VisibleItems[0].ToggleCommand.Execute(null);
        ViewModel(window).Figures.Current.VisibleItems[1].ToggleCommand.Execute(null);
        var (first, second) = (CreateFinger(), CreateFinger());
        var (place, otherPlace) = (GetPlaces(window)[0], GetPlaces(window)[1]);
        var outside = Center(window, GetCards(window)[0]);

        Touch(window, InputElement.PointerPressedEvent, place, first, Center(window, place));
        Touch(window, InputElement.PointerMovedEvent, place, first, outside);
        Touch(window, InputElement.PointerPressedEvent, otherPlace, second, Center(window, otherPlace));
        Touch(window, InputElement.PointerReleasedEvent, otherPlace, second, Center(window, otherPlace));
        Assert.Contains("dragged", place.Classes);
        Touch(window, InputElement.PointerReleasedEvent, place, first, outside);

        Assert.Equal("1:1/0", _portal.Content);
        Assert.DoesNotContain("dragged", place.Classes);
    });

    [AvaloniaFact]
    public Task ARightClickWhileDragging_DoesNotDropTheFigure() => RunAsync(window =>
    {
        var card = Center(window, GetCards(window)[0]);
        var place = Center(window, GetPlaces(window)[2]);

        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(place, RawInputModifiers.LeftMouseButton);
        window.MouseDown(place, MouseButton.Right, RawInputModifiers.LeftMouseButton);
        window.MouseUp(place, MouseButton.Right, RawInputModifiers.LeftMouseButton);
        Assert.Empty(_portal.Content);
        window.MouseUp(place, MouseButton.Left);

        Assert.Equal("2:0/0", _portal.Content);
    });

    [AvaloniaFact]
    public Task ClickingACard_PutsItsFigureOnThePortalAndTakesItOff() => RunAsync(window =>
    {
        var card = Center(window, GetCards(window)[0]);

        Click(window, card);
        Assert.Equal("0:0/0", _portal.Content);
        Assert.False(GetDragPreview(window).IsVisible);
        Assert.True(ViewModel(window).Figures.Current.VisibleItems[0].IsPlaced);

        Click(window, card);
        Assert.Empty(_portal.Content);
    });

    [AvaloniaFact]
    public Task AnUnsteadyClick_IsStillAClick() => RunAsync(window =>
    {
        var card = Center(window, GetCards(window)[0]);

        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(card + new Point(2, 2));
        window.MouseUp(card + new Point(2, 2), MouseButton.Left);

        Assert.Equal("0:0/0", _portal.Content);
    });

    [AvaloniaFact]
    public Task DroppingACardWhereItCameFrom_ChangesNothing() => RunAsync(window =>
    {
        var card = Center(window, GetCards(window)[0]);

        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(card + new Point(40, 0));
        window.MouseMove(card);
        window.MouseUp(card, MouseButton.Left);

        Assert.Empty(_portal.Content);
        Assert.False(GetDragPreview(window).IsVisible);
    });

    [AvaloniaFact]
    public Task RemoveButton_TakesTheFigureOffThePortal() => RunAsync(window =>
    {
        Click(window, Center(window, GetCards(window)[0]));

        Click(window, Center(window, GetPlaces(window)[0].GetVisualDescendants().OfType<IconButton>().Single()));

        Assert.Empty(_portal.Content);
    });

    [AvaloniaFact]
    public Task Settings_MakeWayForTheFiguresOnceASearchBegins() => RunAsync(window =>
    {
        Click(window, Center(window, window.GetVisualDescendants().OfType<NavigationRailItem>().Last()));
        Assert.True(ViewModel(window).IsSettingsOpen);
        Assert.False(window.GetVisualDescendants().OfType<SkylanderListView>().Single().IsEffectivelyVisible);

        window.GetVisualDescendants().OfType<TextBox>().Single(box => box.Classes.Contains("search")).Focus();
        window.KeyTextInput("bash");
        Dispatcher.UIThread.RunJobs();

        Assert.False(ViewModel(window).IsSettingsOpen);
        Assert.All(ViewModel(window).Figures.Current.VisibleItems, item => Assert.Contains("Bash", item.Figure.Name));
    });

    [AvaloniaFact]
    public Task NarrowWindow_ShowsThePortalAsAStripBelowTheFigures() => RunAsync(window =>
    {
        window.Width = 420;
        Dispatcher.UIThread.RunJobs();

        var places = GetPlaces(window).Select(place => Center(window, place)).ToList();
        Assert.Single(places.Select(place => place.Y).Distinct());
        Assert.All(GetCards(window).Take(3), card => Assert.True(Center(window, card).Y < places[0].Y));
        Assert.True(window.GetVisualDescendants().OfType<LabeledField>().Single(field => field.Label == "Game").IsEffectivelyVisible);
        Assert.DoesNotContain(window.GetVisualDescendants().OfType<NavigationRailItem>(), item => item.IsEffectivelyVisible);
    });

    [AvaloniaTheory]
    [InlineData(1190)]
    [InlineData(420)]
    public Task ClickOnAHalfOfAFigure_LetsTheUserPickAnotherOne(int windowWidth) => RunAsync(window =>
    {
        window.Width = windowWidth;
        PutOnPortal(window, "Boom Jet", "Free Ranger");

        Click(window, GetHalf(window, place: 0, isTop: false));
        Assert.Equal("Pick a new bottom half for Boom Jet", GetList(window).GetVisualDescendants().OfType<TextBlock>().First(text => text.Text?.StartsWith("Pick a", StringComparison.Ordinal) == true).Text);
        Assert.Equal([false, true], GetHalfRings(window, place: 0));
        Assert.Empty(HandCursorCheck.FindOtherCursors(window));

        Click(window, Center(window, GetCard(window, "Boom Ranger")));
        Assert.Equal("0:2000/8192 1:2001/8192 4:1001/8192 5:1000/8192", _portal.Content);
        Assert.DoesNotContain(GetList(window).GetVisualDescendants().OfType<Border>(), border => border.Classes.Contains("banner") && border.IsEffectivelyVisible);

        Click(window, GetHalf(window, place: 1, isTop: true));
        Assert.True(ViewModel(window).Portal.IsSwapping);
        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.False(ViewModel(window).Portal.IsSwapping);
        Assert.Equal("0:2000/8192 1:2001/8192 4:1001/8192 5:1000/8192", _portal.Content);
    });

    [AvaloniaFact]
    public Task DraggingACardOntoAHalf_SwapsThatHalf() => RunAsync(window =>
    {
        PutOnPortal(window, "Boom Jet");
        var place = GetPlaces(window)[0];

        window.MouseDown(Center(window, GetCard(window, "Free Ranger")), MouseButton.Left);
        window.MouseMove(GetHalf(window, place: 0, isTop: true));
        Assert.Equal((true, false, false), (place.Classes.Contains("drop-top"), place.Classes.Contains("drop-bottom"), place.Classes.Contains("drop-target")));
        Assert.Equal([true, false], GetHalfRings(window, place: 0));

        window.MouseMove(GetHalf(window, place: 0, isTop: false));
        Assert.Equal([false, true], GetHalfRings(window, place: 0));
        window.MouseMove(Center(window, GetPlaces(window)[1]));
        Assert.Equal([false, false], GetHalfRings(window, place: 0));
        Assert.Contains("drop-target", GetPlaces(window)[1].Classes);

        window.MouseMove(GetHalf(window, place: 0, isTop: true));
        window.MouseUp(GetHalf(window, place: 0, isTop: true), MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("0:2001/8192 4:1000/8192", _portal.Content);
        Assert.False(ViewModel(window).Portal.IsSwapping);
    });

    [AvaloniaFact]
    public Task AController_LeadsFromTheGameToTheApp_AndBack() => RunAsync(window =>
    {
        Refresh(window);
        _focus.Leave();

        Perform(ControllerAction.TogglePortalMode);
        Assert.True(_focus.HasFocus);
        Assert.Single(GetCards(window), IsHighlighted);

        Perform(ControllerAction.ExitPortalMode);
        Assert.False(_focus.HasFocus);
        Assert.DoesNotContain(GetCards(window), IsHighlighted);
    });

    [AvaloniaFact]
    public Task GoingBackToTheGameWithTheMouse_EndsTheUseOfTheController() => RunAsync(window =>
    {
        Perform(ControllerAction.TogglePortalMode);
        _focus.Leave();

        Perform(ControllerAction.Confirm);

        Assert.Empty(_portal.Content);
        Assert.DoesNotContain(GetCards(window), IsHighlighted);
    });

    [AvaloniaFact]
    public Task WithoutAnEmulator_AControllerDoesNotOpenTheApp() => RunAsync(window =>
    {
        Refresh(window);
        _portal.IsOnline = false;
        Refresh(window);
        _focus.Leave();

        Perform(ControllerAction.TogglePortalMode);

        Assert.False(_focus.HasFocus);
        Assert.DoesNotContain(GetCards(window), IsHighlighted);
    });

    [AvaloniaFact]
    public Task ASearchWithoutMatches_DoesNotStopAController() => RunAsync(window =>
    {
        ViewModel(window).Figures.Search.Text = "nobody";

        Perform(ControllerAction.TogglePortalMode);

        Assert.Empty(ViewModel(window).Figures.Search.Text);
        Assert.Single(GetCards(window), IsHighlighted);
    });

    [AvaloniaFact]
    public Task TheButtonOfTheSettings_OpensTheApp() => RunAsync(window =>
    {
        var settings = ViewModel(window).Settings;
        Assert.Equal((true, ControllerButton.Start), (settings.HasController, _controller.OpenButton));

        settings.SelectedOpenButton = settings.OpenButtons.Single(choice => choice.Value == ControllerButton.RightStick);

        Assert.Equal(ControllerButton.RightStick, _controller.OpenButton);
    });

    [AvaloniaTheory]
    [InlineData(ControllerLayout.Xbox, "A X Y LB RB B")]
    [InlineData(ControllerLayout.PlayStation, "× □ △ L1 R1 ○")]
    [InlineData(ControllerLayout.Nintendo, "B Y X L R A")]
    public Task TheBar_NamesTheButtonsOfTheController(ControllerLayout layout, string expected) => RunAsync(window =>
    {
        Perform(ControllerAction.TogglePortalMode, layout);

        Assert.Equal(expected, string.Join(' ', GetKeyHints(window)));
    });

    [AvaloniaFact]
    public Task AController_CanSwapAHalf() => RunAsync(window =>
    {
        PutOnPortal(window, "Boom Jet");
        Perform(ControllerAction.TogglePortalMode);
        Assert.Equal(["A", "X", "Y", "LT RT", "LB RB", "B"], GetKeyHints(window));

        Perform(ControllerAction.SwapTop);
        Perform(ControllerAction.MoveRight);
        Assert.Equal("Free Jet", ((SkylanderItemViewModel)Assert.Single(GetCards(window), IsHighlighted).DataContext!).Figure.Name);
        Assert.Equal(["A", "X", "LT RT", "B"], GetKeyHints(window));

        Perform(ControllerAction.ExitPortalMode);
        Assert.Equal("0:2000/8192 4:1000/8192", _portal.Content);
        Assert.Single(GetCards(window), IsHighlighted);

        Perform(ControllerAction.SwapTop);
        Perform(ControllerAction.MoveRight);
        Perform(ControllerAction.Confirm);
        Assert.Equal("0:2001/8192 4:1000/8192", _portal.Content);
        Assert.Single(GetCards(window), IsHighlighted);

        Perform(ControllerAction.SwapBottom);
        Perform(ControllerAction.MoveRight);
        Perform(ControllerAction.Confirm);
        Assert.Equal("0:2001/8192 4:1001/8192", _portal.Content);
    });

    [AvaloniaTheory]
    [InlineData(700)]
    [InlineData(1190)]
    [InlineData(1800)]
    public Task MovingDownWithAController_SelectsTheCardBelow(int windowWidth) => RunAsync(window =>
    {
        window.Width = windowWidth;
        ViewModel(window).SelectedGame = ViewModel(window).Games.Single(game => game.Info.Game == SkylanderGame.Imaginators);
        Dispatcher.UIThread.RunJobs();

        Perform(ControllerAction.TogglePortalMode);
        Perform(ControllerAction.MoveRight);
        var before = Assert.Single(GetCards(window), IsHighlighted);
        var start = Center(window, before);

        Perform(ControllerAction.MoveDown);
        var after = Assert.Single(GetCards(window), IsHighlighted);

        Assert.Equal(start.X, Center(window, after).X);
        Assert.True(Center(window, after).Y > start.Y);
    });

    [AvaloniaFact]
    public Task MovingThroughTheWholeListWithAController_KeepsTheSelectedCardVisible() => RunAsync(window =>
    {
        ViewModel(window).SelectedGame = ViewModel(window).Games.Single(game => game.Info.Game == SkylanderGame.TrapTeam);
        Dispatcher.UIThread.RunJobs();
        var list = ViewModel(window).Figures.Current;
        var scroller = GetScroller(window);
        Perform(ControllerAction.TogglePortalMode);

        while (list.HighlightedItem != list.VisibleItems[^1])
        {
            Perform(ControllerAction.MoveDown);
            var card = Assert.Single(GetCards(window), IsHighlighted);
            var top = card.TranslatePoint(default, scroller)!.Value.Y;
            Assert.InRange(top, -1, scroller.Bounds.Height - card.Bounds.Height + 1);
        }

        Assert.True(scroller.Offset.Y > 0);
    });

    [AvaloniaFact]
    public Task SwitchingTheGame_KeepsFiltersAndScrollPosition() => RunAsync(window =>
    {
        SelectGame(window, SkylanderGame.TrapTeam);
        Click(window, Center(window, GetElementFilter(window, "Water")));
        Click(window, Center(window, GetElementFilter(window, "Fire")));
        Assert.True(GetElementFilter(window, "Water").IsChecked);
        window.MouseWheel(Center(window, GetCards(window)[0]), new Vector(0, -4));
        Dispatcher.UIThread.RunJobs();
        var offset = GetScroller(window).Offset;
        Assert.True(offset.Y > 0);

        SelectGame(window, SkylanderGame.Giants);
        Assert.False(GetElementFilter(window, "Water").IsChecked);
        Assert.Equal(default, GetScroller(window).Offset);

        SelectGame(window, SkylanderGame.TrapTeam);
        Assert.True(GetElementFilter(window, "Water").IsChecked);
        Assert.True(GetElementFilter(window, "Fire").IsChecked);
        Assert.Equal(offset, GetScroller(window).Offset);

        Click(window, Center(window, GetElementFilter(window, "Fire")));
        Assert.Equal(default, GetScroller(window).Offset);
    });

    [AvaloniaFact]
    public Task ANewImaginator_GetsItsCardWithoutMovingTheList() => RunAsync(window =>
    {
        SelectGame(window, SkylanderGame.Imaginators);
        var figures = ViewModel(window).Figures.Current.VisibleItems;
        var crystal = figures.Last(figure => figure.HasVariants);
        crystal.ToggleCommand.Execute(null);
        GetScroller(window).ScrollToEnd();
        Dispatcher.UIThread.RunJobs();
        var offset = GetScroller(window).Offset;
        Assert.True(offset.Y > 0);

        _portal.Store.Save<CreationCrystalFile>(crystal.Entry, file => file.Nickname = "Stormfeather");
        Refresh(window);

        Assert.Equal(offset, GetScroller(window).Offset);
        Assert.Contains("Stormfeather", GetCards(window).SelectMany(card => card.GetVisualDescendants().OfType<TextBlock>()).Select(text => text.Text));
        Assert.Contains(figures[figures.IndexOf(crystal) + 1], GetCards(window).Select(card => card.DataContext));
    });

    [AvaloniaTheory]
    [InlineData(1190)]
    [InlineData(420)]
    public Task ATrap_ShowsItsVillain(int windowWidth)
    {
        const string Gulper = "Villains/9.webp";
        _pictures = new NamedPictureStore(Gulper);
        return RunAsync(window =>
        {
            window.Width = windowWidth;
            _portal.Store.Save<TrapFile>(TestCatalog.DraftyDecanter, trap => trap.ActiveVillain.VillainId = 9);
            SelectGame(window, SkylanderGame.TrapTeam);
            ViewModel(window).Figures.Search.Text = "gulper";
            Dispatcher.UIThread.RunJobs();
            var card = Assert.Single(GetCards(window));
            Assert.Equal(["Drafty Decanter", "The Gulper"], card.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text));

            Click(window, Center(window, GetContentPicture(card)));

            var place = GetPlaces(window)[0];
            Assert.Contains("The Gulper", place.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text));
            Assert.All([GetContentPicture(card), GetContentPicture(place)], picture => Assert.Equal(Gulper, picture.Picture));
        });
    }

    [AvaloniaFact]
    public Task FiguresOfEarlierGames_StayOnThePortal() => RunAsync(window =>
    {
        PutFirstCardOnPortal(window, SkylanderGame.SpyrosAdventure);
        PutFirstCardOnPortal(window, SkylanderGame.Giants);
        PutFirstCardOnPortal(window, SkylanderGame.TrapTeam);
        Assert.Equal([SkylanderGame.SpyrosAdventure, SkylanderGame.Giants, SkylanderGame.TrapTeam], GetGamesOnPortal(window));

        SelectGame(window, SkylanderGame.Imaginators);
        Assert.Equal([SkylanderGame.SpyrosAdventure, SkylanderGame.Giants, SkylanderGame.TrapTeam], GetGamesOnPortal(window));

        SelectGame(window, SkylanderGame.SwapForce);
        Assert.Equal([SkylanderGame.SpyrosAdventure, SkylanderGame.Giants], GetGamesOnPortal(window));

        SelectGame(window, SkylanderGame.SpyrosAdventure);
        Assert.Equal([SkylanderGame.SpyrosAdventure], GetGamesOnPortal(window));
    });

    [AvaloniaFact]
    public Task FiguresFromBeforeTheStart_StayOnTheWayToTheirGame() => RunAsync(window =>
    {
        _ = _portal.PlaceAsync(_portal.Store.Prepare(FakeFigureStore.GetChip(TestCatalog.DraftyDecanter)), slot: 0);
        Dispatcher.UIThread.RunJobs();

        foreach (var game in new[] { SkylanderGame.Giants, SkylanderGame.SwapForce, SkylanderGame.Giants, SkylanderGame.TrapTeam })
        {
            SelectGame(window, game);
            Assert.Equal("0:212/12294", _portal.Content);
        }
    });

    [AvaloniaTheory]
    [InlineData(1190)]
    [InlineData(900)]
    [InlineData(420)]
    public Task OlderFigures_AreSwitchedOnNextToTheSummary(double windowWidth) => RunAsync(window =>
    {
        window.Width = windowWidth;
        SelectGame(window, SkylanderGame.Imaginators);
        var figures = ViewModel(window).Figures;
        var ownCount = figures.Current.VisibleItems.Count;
        var chip = GetList(window).GetVisualDescendants().OfType<FilterChip>().Single(chip => chip is { Content: "Older figures", IsEffectivelyVisible: true });

        Click(window, Center(window, chip));
        Assert.True(figures.Current.VisibleItems.Count > ownCount);

        GetElementFilter(window, "Air").IsChecked = true;
        Dispatcher.UIThread.RunJobs();
        var summary = GetList(window).GetVisualDescendants().OfType<StackPanel>().Single(panel => panel.Classes.Contains("summary"));
        Assert.All(summary.Children, child => Assert.True(child is { IsVisible: true } && GetBounds(window, child).Right <= GetBounds(window, chip).Left));

        SelectGame(window, SkylanderGame.SpyrosAdventure);
        Assert.DoesNotContain(GetList(window).GetVisualDescendants().OfType<FilterChip>(), chip => chip is { Content: "Older figures", IsEffectivelyVisible: true });
    });

    [AvaloniaFact]
    public Task CtrlF_LeadsToTheSearch_AndEscapeClearsIt() => RunAsync(window =>
    {
        var search = ViewModel(window).Figures.Search;

        window.KeyPressQwerty(PhysicalKey.F, RawInputModifiers.Control);
        window.KeyTextInput("bash");
        Assert.Equal("bash", search.Text);
        window.KeyPressQwerty(PhysicalKey.F, RawInputModifiers.Control);
        window.KeyTextInput("camo");
        Assert.Equal("camo", search.Text);

        window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Assert.Empty(search.Text);
    });

    [AvaloniaFact]
    public Task SearchingInAnotherGame_OnlyMovesAListThatChanged() => RunAsync(window =>
    {
        var figures = ViewModel(window).Figures;
        SelectGame(window, SkylanderGame.TrapTeam);
        window.MouseWheel(Center(window, GetCards(window)[0]), new Vector(0, -4));
        Dispatcher.UIThread.RunJobs();
        var offset = GetScroller(window).Offset;
        Assert.True(offset.Y > 0);

        SelectGame(window, SkylanderGame.Giants);
        figures.Search.Text = "a";
        figures.Search.Text = string.Empty;
        SelectGame(window, SkylanderGame.TrapTeam);
        Assert.Equal(offset, GetScroller(window).Offset);

        SelectGame(window, SkylanderGame.Giants);
        figures.Search.Text = "a";
        SelectGame(window, SkylanderGame.TrapTeam);
        Assert.All(figures.Current.VisibleItems, item => Assert.Contains("a", item.Entry.DisplayName, StringComparison.OrdinalIgnoreCase));
        Assert.True(GetScroller(window).Extent.Height > GetScroller(window).Viewport.Height + offset.Y);
        Assert.Equal(default, GetScroller(window).Offset);
    });

    [AvaloniaFact]
    public Task OnlyTheCardsNearTheVisibleOnes_Exist() => RunAsync(window =>
    {
        SelectGame(window, SkylanderGame.TrapTeam);
        var figures = ViewModel(window).Figures.Current.VisibleItems;
        var cards = GetCards(window);
        Assert.InRange(cards.Count, 10, figures.Count / 2);
        Assert.Equal(figures.Take(cards.Count), cards.Select(card => card.DataContext));

        GetScroller(window).ScrollToEnd();
        Dispatcher.UIThread.RunJobs();

        Assert.Contains(GetCards(window), card => card.DataContext == figures[^1]);
        Assert.InRange(GetCards(window).Count, 10, figures.Count / 2);
    });

    [AvaloniaFact]
    public Task ConfirmingWithAController_PlacesTheFigure() => RunAsync(_ =>
    {
        Perform(ControllerAction.Confirm);
        Assert.Empty(_portal.Content);

        Perform(ControllerAction.TogglePortalMode);
        Perform(ControllerAction.Confirm);
        Assert.Equal("0:0/0", _portal.Content);
    });

    [AvaloniaFact]
    public Task ChangingToAnEarlierGame_OnlyRemovesFiguresFromTheApp() => RunAsync(window =>
    {
        _portal.Load(3, 212, 0x3006);
        PutFirstCardOnPortal(window, SkylanderGame.Imaginators);

        Perform(ControllerAction.TogglePortalMode);
        Perform(ControllerAction.Next);

        Assert.Equal(SkylanderGame.SpyrosAdventure, ViewModel(window).SelectedGame.Info.Game);
        Assert.Equal("3:212/12294", _portal.Content);
    });

    [AvaloniaTheory]
    [InlineData(1190)]
    [InlineData(420)]
    public Task EverythingToClick_HasTheHandCursor(int windowWidth) => RunAsync(window =>
    {
        window.Width = windowWidth;
        ViewModel(window).Figures.Current.VisibleItems[0].ToggleCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(nameof(StandardCursorType.Hand), HandCursorCheck.GetCursor(GetPlaces(window)[0], window));
        Assert.Equal(nameof(StandardCursorType.Arrow), HandCursorCheck.GetCursor(GetPlaces(window)[1], window));
        foreach (var item in ViewModel(window).NavigationItems)
        {
            ViewModel(window).SelectedItem = item;
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(HandCursorCheck.FindOtherCursors(window));
        }
    });

    [AvaloniaFact]
    public Task CtrlClickOnTheSelectedGame_KeepsIt() => RunAsync(window =>
    {
        window.Width = 420;
        Dispatcher.UIThread.RunJobs();
        var games = window.GetVisualDescendants().OfType<ComboBox>().Single(box => box.IsEffectivelyVisible);
        games.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();
        var selected = window.GetVisualDescendants().OfType<ComboBoxItem>().Single(item => item.IsSelected);

        window.MouseDown(Center(window, selected), MouseButton.Left, RawInputModifiers.Control);
        window.MouseUp(Center(window, selected), MouseButton.Left, RawInputModifiers.Control);
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(ViewModel(window).Games[0], games.SelectedItem);
        Assert.Equal(ViewModel(window).Games[0], ViewModel(window).SelectedGame);
    });

    [AvaloniaFact]
    public Task VariantButton_OffersEveryVariant() => RunAsync(window =>
    {
        ViewModel(window).SelectedGame = ViewModel(window).Games.Single(game => game.Info.Game == SkylanderGame.TrapTeam);
        Dispatcher.UIThread.RunJobs();
        var card = GetCards(window).First(card => ((SkylanderItemViewModel)card.DataContext!).HasVariants);
        var viewModel = (SkylanderItemViewModel)card.DataContext!;

        card.GetVisualDescendants().OfType<IconButton>().Single().Flyout!.ShowAt(card);
        Dispatcher.UIThread.RunJobs();

        var items = window.GetVisualDescendants().OfType<MenuItem>().ToList();
        Assert.Equal(viewModel.Variants.Select(variant => variant.Label), items.Select(item => item.Header));
        Assert.Equal(viewModel.Variants.Select(variant => variant.ChooseCommand), items.Select(item => item.Command));
    });

    [AvaloniaFact]
    public Task VariantButton_FollowsTheFigureOnItsCard() => RunAsync(window =>
    {
        SelectGame(window, SkylanderGame.TrapTeam);

        Assert.Equal(["Tidal Wave", "Eon's Elite"], OpenVariants("gill grunt"));
        Assert.Equal(["Fizzy Frenzy", "Love Potion"], OpenVariants("pop fizz"));

        IReadOnlyList<object?> OpenVariants(string figure)
        {
            ViewModel(window).Figures.Search.Text = figure;
            Dispatcher.UIThread.RunJobs();
            var button = Assert.Single(GetCards(window)).GetVisualDescendants().OfType<IconButton>().Single();
            button.Flyout!.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            var variants = window.GetVisualDescendants().OfType<MenuItem>().Select(item => item.Header).ToList();
            button.Flyout.Hide();
            Dispatcher.UIThread.RunJobs();
            return variants;
        }
    });

    private Task RunAsync(Action<MainWindow> test)
    {
        using var services = new ServiceCollection()
            .AddCommonAvaloniaServices()
            .AddVirtualPortalServices()
            .AddSingleton(TestCatalog.Repository)
            .AddSingleton<IAppDataStore, MemoryAppDataStore>()
            .AddSingleton(_pictures)
            .AddSingleton<IVirtualFigureStore>(_portal.Store)
            .AddSingleton<IVirtualPortalService>(_portal.CreateService())
            .AddSingleton<INotificationService>(_notifications)
            .AddSingleton<IControllerService>(_controller)
            .AddSingleton<IWindowFocusService>(_focus)
            .BuildServiceProvider();

        var window = ActivatorUtilities.CreateInstance<MainWindow>(services);
        window.Content = ActivatorUtilities.CreateInstance<AppContainer>(services, new MainView { DataContext = window.DataContext });
        (window.Width, window.Height) = (1190, 890);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        test(window);
        window.Close();
        return Task.CompletedTask;
    }

    /// <summary>Looks for the emulator, as the app does all the time.</summary>
    private static void Refresh(MainWindow window)
    {
        _ = ViewModel(window).Portal.RefreshAsync();
        Dispatcher.UIThread.RunJobs();
    }

    private static void SelectGame(MainWindow window, SkylanderGame game)
    {
        ViewModel(window).SelectedGame = ViewModel(window).Games.Single(item => item.Info.Game == game);
        Dispatcher.UIThread.RunJobs();
    }

    private static void PutFirstCardOnPortal(MainWindow window, SkylanderGame game)
    {
        SelectGame(window, game);
        Click(window, Center(window, GetCards(window)[0]));
    }

    private static IEnumerable<SkylanderGame?> GetGamesOnPortal(MainWindow window)
        => ViewModel(window).Portal.Places.Where(place => place.IsOccupied).Select(place => place.Figure!.Entry!.Game);

    private static void PutOnPortal(MainWindow window, params IReadOnlyList<string> names)
    {
        SelectGame(window, SkylanderGame.SwapForce);
        foreach (var name in names)
            Click(window, Center(window, GetCard(window, name)));
        Assert.Equal(names, ViewModel(window).Portal.Places.Select(place => place.Figure?.Name).OfType<string>());
    }

    private static SkylanderItemView GetCard(MainWindow window, string name)
        => GetCards(window).Single(card => ((SkylanderItemViewModel)card.DataContext!).Figure.Name == name);

    private static Point GetHalf(MainWindow window, int place, bool isTop)
    {
        var bounds = GetPlaces(window)[place].Bounds;
        return GetPlaces(window)[place].TranslatePoint(new Point(bounds.Width / 2, bounds.Height * (isTop ? 0.3 : 0.7)), window)!.Value;
    }

    /// <summary>Whether the rings around the top and the bottom half are visible.</summary>
    private static IEnumerable<bool> GetHalfRings(MainWindow window, int place)
        => GetPlaces(window)[place].GetVisualDescendants().OfType<TemplatedControl>()
            .Where(ring => ring.Classes.Contains("target-ring") && !ring.Classes.Contains("whole"))
            .Select(ring => ring.IsEffectivelyVisible);

    private static IEnumerable<string?> GetKeyHints(MainWindow window)
        => window.GetVisualDescendants().OfType<TextBlock>().Where(text => text is { DataContext: KeyHint, Parent: Border, IsEffectivelyVisible: true }).Select(text => text.Text);

    private void Perform(ControllerAction action, ControllerLayout layout = ControllerLayout.Xbox)
    {
        _controller.Perform(action, layout);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Click(MainWindow window, Point position)
    {
        window.MouseDown(position, MouseButton.Left);
        window.MouseUp(position, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static AssetImage GetContentPicture(Visual figure) => figure.GetVisualDescendants().OfType<AssetImage>().Single(image => image.Classes.Contains("content"));

    private static AssetImage GetDragPreview(MainWindow window)
        => window.GetVisualDescendants().OfType<AssetImage>().Single(image => image.Name == "DragPreview");

    private static Pointer CreateFinger() => new(Pointer.GetNextFreeId(), PointerType.Touch, isPrimary: false);

    private static void Touch(MainWindow window, RoutedEvent routedEvent, Control target, Pointer finger, Point position)
    {
        var isDown = routedEvent != InputElement.PointerReleasedEvent;
        var properties = new PointerPointProperties(
            isDown ? RawInputModifiers.LeftMouseButton : RawInputModifiers.None,
            isDown ? PointerUpdateKind.LeftButtonPressed : PointerUpdateKind.LeftButtonReleased);
        target.RaiseEvent(routedEvent == InputElement.PointerPressedEvent
            ? new PointerPressedEventArgs(target, finger, window, position, 0, properties, KeyModifiers.None)
            : isDown
                ? new PointerEventArgs(routedEvent, target, finger, window, position, 0, properties, KeyModifiers.None)
                : new PointerReleasedEventArgs(target, finger, window, position, 0, properties, KeyModifiers.None, MouseButton.Left));
    }

    private static MainViewModel ViewModel(MainWindow window) => (MainViewModel)window.DataContext!;

    private static SkylanderListView GetList(MainWindow window)
        => window.GetVisualDescendants().OfType<SkylanderListView>().Single(list => list.IsEffectivelyVisible);

    private static IReadOnlyList<SkylanderItemView> GetCards(MainWindow window)
        => [.. GetList(window).GetVisualDescendants().OfType<SkylanderItemView>().Where(card => card.IsEffectivelyVisible)
            .OrderBy(card => card.TranslatePoint(default, window)!.Value.Y).ThenBy(card => card.TranslatePoint(default, window)!.Value.X)];

    private static bool IsHighlighted(SkylanderItemView card) => ((SkylanderItemViewModel)card.DataContext!).IsHighlighted;

    private static ScrollViewer GetScroller(MainWindow window) => GetList(window).GetVisualDescendants().OfType<TileList>().Single().FindAncestorOfType<ScrollViewer>()!;

    private static ToggleButton GetElementFilter(MainWindow window, string name)
        => GetList(window).GetVisualDescendants().OfType<ToggleButton>().Single(button => button.Classes.Contains("element") && AutomationProperties.GetName(button) == name);

    private static IReadOnlyList<ContentPresenter> GetPlaces(MainWindow window)
        => [.. window.GetVisualDescendants().OfType<ContentPresenter>().Where(presenter => presenter.Content is PortalPlaceViewModel)];

    private static Rect GetBounds(MainWindow window, Visual visual) => new(visual.TranslatePoint(default, window)!.Value, visual.Bounds.Size);

    private static Point Center(MainWindow window, Visual visual)
        => visual.TranslatePoint(new Rect(visual.Bounds.Size).Center, window)!.Value;

    /// <summary>Only knows the name of one picture, which it can't load.</summary>
    private sealed class NamedPictureStore(string picture) : IPictureStore
    {
        public bool Contains(string name) => name == picture;

        public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default) => throw new FileNotFoundException($"There is no picture '{name}'.", name);
    }
}
