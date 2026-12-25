using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.ViewModels;
using VirtualSkylanderPortal.Views;
using VirtualSkylanderPortal.Tests.Fakes;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

public sealed class MainWindowTests
{
    private readonly FakeVirtualPortal _portal = new();
    private readonly FakeControllerService _controller = new();

    [AvaloniaFact]
    public Task DraggingACardOntoASlot_PlacesTheFigure() => RunAsync(window =>
    {
        var card = Center(window, GetCards(window)[0]);
        var slot = GetSlots(window)[2];

        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(Center(window, slot));

        Assert.Contains("dropTarget", slot.Classes);
        Assert.True(window.GetVisualDescendants().OfType<Image>().Single(image => image.Name == "DragPreview").IsVisible);

        window.MouseUp(Center(window, slot), MouseButton.Left);

        Assert.Equal("2:0/0", _portal.Content);
        Assert.DoesNotContain("dropTarget", slot.Classes);
    });

    [AvaloniaFact]
    public Task DraggingAFigureOffThePortal_RemovesIt() => RunAsync(window =>
    {
        ViewModel(window).Figures.VisibleItems[0].AddToPortalCommand.Execute(null);
        Assert.Equal("0:0/0", _portal.Content);

        window.MouseDown(Center(window, GetSlots(window)[0]), MouseButton.Left);
        window.MouseMove(Center(window, GetCards(window)[0]));
        window.MouseUp(Center(window, GetCards(window)[0]), MouseButton.Left);

        Assert.Empty(_portal.Content);
    });

    [AvaloniaFact]
    public Task ASecondFinger_DoesNotDisturbTheDrag() => RunAsync(window =>
    {
        ViewModel(window).Figures.VisibleItems[0].AddToPortalCommand.Execute(null);
        ViewModel(window).Figures.VisibleItems[1].AddToPortalCommand.Execute(null);
        var (first, second) = (CreateFinger(), CreateFinger());
        var (slot, otherSlot) = (GetSlots(window)[0], GetSlots(window)[1]);
        var outside = Center(window, GetCards(window)[0]);

        Touch(window, InputElement.PointerPressedEvent, slot, first, Center(window, slot));
        Touch(window, InputElement.PointerMovedEvent, slot, first, outside);
        Touch(window, InputElement.PointerPressedEvent, otherSlot, second, Center(window, otherSlot));
        Touch(window, InputElement.PointerReleasedEvent, otherSlot, second, Center(window, otherSlot));
        Assert.Contains("dragged", slot.Classes);
        Touch(window, InputElement.PointerReleasedEvent, slot, first, outside);

        Assert.Equal("1:1/0", _portal.Content);
        Assert.DoesNotContain("dragged", slot.Classes);
    });

    [AvaloniaFact]
    public Task ARightClickWhileDragging_DoesNotDropTheFigure() => RunAsync(window =>
    {
        var card = Center(window, GetCards(window)[0]);
        var slot = Center(window, GetSlots(window)[2]);

        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(slot, RawInputModifiers.LeftMouseButton);
        window.MouseDown(slot, MouseButton.Right, RawInputModifiers.LeftMouseButton);
        window.MouseUp(slot, MouseButton.Right, RawInputModifiers.LeftMouseButton);
        Assert.Empty(_portal.Content);
        window.MouseUp(slot, MouseButton.Left);

        Assert.Equal("2:0/0", _portal.Content);
    });

    [AvaloniaFact]
    public Task ClickingACard_DoesNotDragIt() => RunAsync(window =>
    {
        var card = Center(window, GetCards(window)[0]);

        window.MouseDown(card, MouseButton.Left);
        window.MouseMove(card + new Point(1, 1));
        window.MouseUp(card, MouseButton.Left);
        window.MouseMove(Center(window, GetSlots(window)[0]));

        Assert.Empty(_portal.Content);
        Assert.False(window.GetVisualDescendants().OfType<Image>().Single(image => image.Name == "DragPreview").IsVisible);
    });

    [AvaloniaTheory]
    [InlineData(700)]
    [InlineData(1190)]
    [InlineData(1800)]
    public Task MovingDownWithAController_SelectsTheCardBelow(int windowWidth) => RunAsync(window =>
    {
        window.Width = windowWidth;
        ViewModel(window).SelectedGame = ViewModel(window).Games.Single(game => game.Game == SkylanderGame.Imaginators);
        Dispatcher.UIThread.RunJobs();

        Perform(ControllerAction.TogglePortalMode);
        Perform(ControllerAction.MoveRight);
        var before = Assert.Single(GetCards(window), card => card.IsHighlighted);
        var start = Center(window, before);

        Perform(ControllerAction.MoveDown);
        var after = Assert.Single(GetCards(window), card => card.IsHighlighted);

        Assert.Equal(start.X, Center(window, after).X);
        Assert.True(Center(window, after).Y > start.Y);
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
    public Task ChangingTheGame_RemovesTheFiguresOfTheOldOne() => RunAsync(window =>
    {
        _portal.Load(3, 1, 0);
        ViewModel(window).Figures.VisibleItems[0].AddToPortalCommand.Execute(null);

        Perform(ControllerAction.TogglePortalMode);
        Perform(ControllerAction.PreviousGame);

        Assert.Equal(SkylanderGame.Imaginators, ViewModel(window).SelectedGame.Game);
        Assert.Equal("3:1/0", _portal.Content);
    });

    [AvaloniaFact]
    public Task CtrlClickOnTheSelectedGame_KeepsIt() => RunAsync(window =>
    {
        var games = window.GetVisualDescendants().OfType<ComboBox>().Single();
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
        ViewModel(window).SelectedGame = ViewModel(window).Games.Single(game => game.Game == SkylanderGame.TrapTeam);
        Dispatcher.UIThread.RunJobs();
        var card = GetCards(window).First(card => ((SkylanderItemViewModel)card.DataContext!).HasVariants);
        var viewModel = (SkylanderItemViewModel)card.DataContext!;

        card.GetVisualDescendants().OfType<Button>().Single().Flyout!.ShowAt(card);
        Dispatcher.UIThread.RunJobs();

        var items = window.GetVisualDescendants().OfType<MenuItem>().ToList();
        Assert.Equal(viewModel.Variants.Select(variant => variant.Label), items.Select(item => item.Header));
        Assert.Equal(viewModel.Variants.Select(variant => variant.ChooseCommand), items.Select(item => item.Command));
    });

    private Task RunAsync(Action<MainWindow> test)
    {
        using var services = new ServiceCollection()
            .AddCommonAvaloniaServices()
            .AddVirtualPortalGuiCore()
            .AddSingleton<IVirtualPortal>(_portal)
            .AddSingleton<IVirtualFigureStore>(new FakeFigureStore(_portal))
            .AddSingleton<INotificationService, FakeNotificationService>()
            .AddSingleton<IControllerService>(_controller)
            .BuildServiceProvider();

        var window = new MainWindow { DataContext = services.GetRequiredService<MainViewModel>(), Width = 1190, Height = 890 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        test(window);
        window.Close();
        return Task.CompletedTask;
    }

    private void Perform(ControllerAction action)
    {
        _controller.Perform(action);
        Dispatcher.UIThread.RunJobs();
    }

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

    private static IReadOnlyList<SkylanderItemView> GetCards(MainWindow window)
        => [.. window.GetVisualDescendants().OfType<SkylanderItemView>()];

    private static IReadOnlyList<ContentPresenter> GetSlots(MainWindow window)
        => [.. window.GetVisualDescendants().OfType<ContentPresenter>().Where(presenter => presenter.Content is PortalSlotViewModel)];

    private static Point Center(MainWindow window, Visual visual)
        => visual.TranslatePoint(new Rect(visual.Bounds.Size).Center, window)!.Value;
}
