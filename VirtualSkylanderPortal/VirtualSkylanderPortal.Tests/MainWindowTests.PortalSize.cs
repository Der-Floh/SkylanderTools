using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data;

using VirtualSkylanderPortal.Controls;
using VirtualSkylanderPortal.Views;

using Xunit;

namespace VirtualSkylanderPortal.Tests;

// The window of the tests has room for a portal that is 638 wide, and for places with a size of 258 below the figures.
public sealed partial class MainWindowTests
{
    private static readonly PortalPlacement Usual = new();

    [AvaloniaFact]
    public Task DraggingTheEdge_ResizesThePortalWithItsPlaces() => RunAsync(window =>
    {
        Assert.Equal((392, 110), (GetPortal(window).Width, GetPlaces(window)[0].Bounds.Width));

        DragEdge(window, -108, 30);
        Assert.Equal((500, 143), (GetPortal(window).Width, GetPlaces(window)[0].Bounds.Width));
        Assert.Equal(new Vector(156, 156), Center(window, GetPlaces(window)[3]) - Center(window, GetPlaces(window)[0]));
        Assert.Equal(GetPortal(window).Center.X, GetCenterOfPlaces(window), tolerance: 1);
        Assert.Equal((window.Width, GetPortal(window).Left), (GetPortal(window).Right, GetBounds(window, GetList(window)).Right));
        Assert.Equal(Usual with { Width = 500 }, ViewModel(window).PortalPlacement);

        DragEdge(window, 200, -30);
        Assert.Equal(300, GetPortal(window).Width);
        Assert.Empty(_portal.Content);
    });

    [AvaloniaFact]
    public Task ALargePortal_LeavesRoomForThreeCardsInARow() => RunAsync(window =>
    {
        DragEdge(window, -1000);

        Assert.Equal(638, GetPortal(window).Width);
        Assert.Equal(3, CountCardsInFirstRow(window));
        Assert.Equal(GetPortalScroller(window).Viewport, GetPortalScroller(window).Extent);

        window.Height = 600;
        Dispatcher.UIThread.RunJobs();
        Assert.InRange(GetPortal(window).Width, 393, 637);
        Assert.Equal(GetPortalScroller(window).Viewport, GetPortalScroller(window).Extent);
    });

    [AvaloniaFact]
    public Task ATooSmallPortal_MovesBelowTheFigures() => RunAsync(window =>
    {
        PutFirstCardOnPortal(window, SkylanderGame.SpyrosAdventure);
        var start = Center(window, GetEdge(window));
        window.MouseDown(start, MouseButton.Left);

        MoveTo(112);
        Assert.Equal((280, false), (GetPortal(window).Width, AreBelow(window)));
        MoveTo(172);
        Assert.Equal((280, false), (GetPortal(window).Width, AreBelow(window)));
        MoveTo(173);
        Assert.Equal((window.Width - 96, true), (GetPortal(window).Width, AreBelow(window)));
        Assert.Equal(7, CountCardsInFirstRow(window));

        MoveTo(100);
        Assert.Equal((292, false), (GetPortal(window).Width, AreBelow(window)));
        MoveTo(300);
        window.MouseUp(start + new Vector(300, 0), MouseButton.Left);
        MoveTo(100);

        Assert.True(AreBelow(window));
        Assert.Equal(Usual with { IsBelow = true }, ViewModel(window).PortalPlacement);
        Assert.Equal("0:0/0", _portal.Content);

        void MoveTo(double distance)
        {
            window.MouseMove(start + new Vector(distance, 0), RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
        }
    });

    [AvaloniaFact]
    public Task PlacesBelowTheFigures_CanBeResizedAsWell() => RunAsync(window =>
    {
        SetPlacement(window, Usual with { IsBelow = true });
        var height = GetPortal(window).Height;
        Assert.Equal((90, 122), (GetPlaces(window)[0].Bounds.Width, GetDistanceInRow()));

        DragEdge(window, 30, -50);
        Assert.Equal((140, 172), (GetPlaces(window)[0].Bounds.Width, GetDistanceInRow()));
        Assert.Equal(GetPortal(window).Center.X, GetCenterOfPlaces(window), tolerance: 1);
        Assert.Equal(height + 50, GetPortal(window).Height);
        Assert.Equal(window.GetVisualDescendants().OfType<PortalSplitPanel>().Single().Bounds.Height, GetPortal(window).Height + GetList(window).Bounds.Height);

        DragEdge(window, 0, -1000);
        Assert.Equal(new PortalPlacement(IsBelow: true, Width: 392, PlaceSize: 258), ViewModel(window).PortalPlacement);
        Assert.Equal(268, GetDistanceInRow());
        Assert.Equal(7, CountCardsInFirstRow(window));

        DragEdge(window, 0, 258 - 64 + 60);
        Assert.Equal((64, true), (GetPlaces(window)[0].Bounds.Width, AreBelow(window)));
        DragEdge(window, 0, 61);
        Assert.Equal((392, false), (GetPortal(window).Width, AreBelow(window)));

        double GetDistanceInRow() => Center(window, GetPlaces(window)[1]).X - Center(window, GetPlaces(window)[0]).X;
    });

    [AvaloniaFact]
    public Task LargePlacesBelowTheFigures_LeaveRoomForARowOfThem() => RunAsync(window =>
    {
        window.Height = 700;
        SetPlacement(window, Usual with { IsBelow = true });

        DragEdge(window, 0, -1000);

        Assert.InRange(GetPlaces(window)[0].Bounds.Width, 200, 230);
        Assert.True(GetBounds(window, GetCards(window)[0]).Bottom <= GetPortal(window).Top);
    });

    [AvaloniaFact]
    public Task EverySpot_RemembersItsSize() => RunAsync(window =>
    {
        DragEdge(window, -58);
        DragEdge(window, 500);
        Assert.Equal(90, GetPlaces(window)[0].Bounds.Width);

        DragEdge(window, 0, -30);
        DragEdge(window, 0, 200);
        Assert.Equal(450, GetPortal(window).Width);

        DragEdge(window, 500);
        Assert.Equal(120, GetPlaces(window)[0].Bounds.Width);
        Assert.Equal(new PortalPlacement(IsBelow: true, Width: 450, PlaceSize: 120), ViewModel(window).PortalPlacement);
    });

    [AvaloniaTheory]
    [InlineData(1190, false)]
    [InlineData(1190, true)]
    [InlineData(420, false)]
    public Task ADoubleClickOnTheEdge_BringsBackTheUsualSize(double windowWidth, bool isBelow) => RunAsync(window =>
    {
        window.Width = windowWidth;
        SetPlacement(window, new PortalPlacement(isBelow, Width: 300, PlaceSize: 70));
        var edge = Center(window, GetEdge(window));

        Click(window, edge);
        Assert.Equal(new PortalPlacement(isBelow, Width: 300, PlaceSize: 70), ViewModel(window).PortalPlacement);
        DragEdge(window, -2, 1);

        Assert.Equal(Usual, ViewModel(window).PortalPlacement);
        Assert.Equal(windowWidth == 420, AreBelow(window));
    });

    [AvaloniaFact]
    public Task DraggingTheEdgeTwiceInQuickSuccession_IsNoDoubleClick() => RunAsync(window =>
    {
        SetPlacement(window, Usual with { Width = 638 });

        DragEdge(window, -50);
        DragEdge(window, 0);
        DragEdge(window, 38);

        Assert.Equal(600, GetPortal(window).Width);
    });

    [AvaloniaFact]
    public Task TwoClicksOnDifferentPartsOfTheEdge_AreNoDoubleClick() => RunAsync(window =>
    {
        SetPlacement(window, Usual with { Width = 500 });
        var edge = Center(window, GetEdge(window));

        Click(window, edge);
        Click(window, edge + new Vector(0, 100));

        Assert.Equal(500, GetPortal(window).Width);
    });

    [AvaloniaFact]
    public Task InANarrowWindow_ThePlacesStayBelowTheFigures() => RunAsync(window =>
    {
        window.Width = 420;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(90, GetPlaces(window)[0].Bounds.Width);

        DragEdge(window, 0, -50);
        Assert.Equal(Usual, ViewModel(window).PortalPlacement);
        DragEdge(window, 0, 500);
        Assert.Equal((64, true), (GetPlaces(window)[0].Bounds.Width, AreBelow(window)));
        Assert.Equal(Usual with { PlaceSize = 64 }, ViewModel(window).PortalPlacement);

        window.Width = 1190;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((392, false), (GetPortal(window).Width, AreBelow(window)));
    });

    [AvaloniaFact]
    public Task ASmallerWindow_DoesNotForgetTheSize() => RunAsync(window =>
    {
        SetPlacement(window, Usual with { Width = 600 });
        window.Width = 1100;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(548, GetPortal(window).Width);

        DragEdge(window, -50);
        window.Width = 1190;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(600, GetPortal(window).Width);

        window.Width = 800;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(392, GetPortal(window).Width);
    });

    [AvaloniaFact]
    public Task OnlyTheEdge_CanBeDragged() => RunAsync(window =>
    {
        var emptyPart = GetPortal(window).BottomRight - new Vector(40, 40);

        window.MouseDown(emptyPart, MouseButton.Left);
        window.MouseMove(emptyPart - new Vector(50, 0), RawInputModifiers.LeftMouseButton);
        window.MouseUp(emptyPart - new Vector(50, 0), MouseButton.Left);

        Assert.Equal(Usual, ViewModel(window).PortalPlacement);
    });

    [AvaloniaFact]
    public Task OnlyTheLeftButtonOfTheMouse_DragsTheEdge() => RunAsync(window =>
    {
        var start = Center(window, GetEdge(window));
        var end = start - new Vector(50, 0);

        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        window.MouseDown(start, MouseButton.Right);
        window.MouseMove(end, RawInputModifiers.RightMouseButton);
        window.MouseUp(end, MouseButton.Right);
        Assert.Equal(Usual, ViewModel(window).PortalPlacement);

        window.MouseDown(end, MouseButton.Left);
        window.MouseMove(start, RawInputModifiers.LeftMouseButton);
        window.MouseUp(start, MouseButton.Left);
        Assert.Equal(Usual, ViewModel(window).PortalPlacement);
    });

    [AvaloniaFact]
    public Task AFingerDragsTheEdgeAsWell_AndAnotherOneDoesNotDisturbIt() => RunAsync(window =>
    {
        var (finger, otherFinger) = (CreateFinger(), CreateFinger());
        var (edge, start) = (GetEdge(window), Center(window, GetEdge(window)));

        Touch(window, InputElement.PointerPressedEvent, edge, finger, start);
        Touch(window, InputElement.PointerPressedEvent, edge, otherFinger, start);
        Touch(window, InputElement.PointerMovedEvent, edge, finger, start - new Vector(40, 0));
        Touch(window, InputElement.PointerMovedEvent, edge, otherFinger, start - new Vector(100, 0));
        otherFinger.Capture(null);
        Assert.Equal(432, ViewModel(window).PortalPlacement.Width);

        Touch(window, InputElement.PointerMovedEvent, edge, finger, start - new Vector(60, 0));
        finger.Capture(null);
        Touch(window, InputElement.PointerMovedEvent, edge, finger, start - new Vector(80, 0));
        Assert.Equal(452, ViewModel(window).PortalPlacement.Width);
    });

    [AvaloniaTheory]
    [InlineData(false, nameof(StandardCursorType.SizeWestEast))]
    [InlineData(true, nameof(StandardCursorType.SizeNorthSouth))]
    public Task TheCursor_ShowsWhereTheEdgeCanGo(bool isBelow, string cursor) => RunAsync(window =>
    {
        SetPlacement(window, Usual with { IsBelow = isBelow });
        Assert.Equal(cursor, HandCursorCheck.GetCursor(GetEdge(window), window));
        var panel = window.GetVisualDescendants().OfType<PortalSplitPanel>().Single();
        var start = Center(window, GetEdge(window));

        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Vector(200, 200), RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal((!isBelow, cursor, true), (AreBelow(window), panel.Cursor?.ToString(), panel.Classes.Contains("resizing")));

        window.MouseUp(start + new Vector(200, 200), MouseButton.Left);
        Assert.Equal((null, false), (panel.Cursor, panel.Classes.Contains("resizing")));
    });

    private static void SetPlacement(MainWindow window, PortalPlacement placement)
    {
        ViewModel(window).PortalPlacement = placement;
        Dispatcher.UIThread.RunJobs();
    }

    private static void DragEdge(MainWindow window, double x, double y = 0)
    {
        var start = Center(window, GetEdge(window));
        var end = start + new Vector(x, y);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        window.MouseUp(end, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static Border GetEdge(MainWindow window) => window.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("portal-edge"));

    private static Rect GetPortal(MainWindow window) => GetBounds(window, window.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("portal-side")));

    private static double GetCenterOfPlaces(MainWindow window) => GetPlaces(window).Average(place => Center(window, place).X);

    private static ScrollViewer GetPortalScroller(MainWindow window) => GetPlaces(window)[0].FindAncestorOfType<ScrollViewer>()!;

    /// <summary>Whether the places are in a row below the figures.</summary>
    private static bool AreBelow(MainWindow window)
        => GetPlaces(window).Select(place => Center(window, place).Y).Distinct().Count() == 1 && GetPortal(window).Top == GetBounds(window, GetList(window)).Bottom;

    private static int CountCardsInFirstRow(MainWindow window)
        => GetCards(window).GroupBy(card => Center(window, card).Y).First().Count();
}
