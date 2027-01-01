using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.VisualTree;

using SkylanderTools.Common.Avalonia.Data.Settings;

namespace VirtualSkylanderPortal.Controls;

/// <summary>Shows the portal beside the figures, or only its places below them. Dragging the edge in between makes the portal larger or smaller,
/// and moves it to the other spot once it is too small. A double-click on the edge brings back how it was at first.</summary>
/// <remarks>The children are the portal, the figures and the edge, in this order. The classes "below" and "resizing" are for styles.</remarks>
public sealed class PortalSplitPanel : Panel
{
    public static readonly StyledProperty<PortalPlacement> PlacementProperty =
        AvaloniaProperty.Register<PortalSplitPanel, PortalPlacement>(nameof(Placement), new PortalPlacement(), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<bool> HasRoomBesideProperty = AvaloniaProperty.Register<PortalSplitPanel, bool>(nameof(HasRoomBeside), defaultValue: true);

    public static readonly DirectProperty<PortalSplitPanel, double> PlaceSizeProperty =
        AvaloniaProperty.RegisterDirect<PortalSplitPanel, double>(nameof(PlaceSize), panel => panel.PlaceSize);

    private const string BelowClass = "below";
    private const string ResizingClass = "resizing";

    private const double MinPortalWidth = 280;
    private const double MinPlaceSize = 64;

    // How far beyond the smallest size the portal moves to the other spot.
    private const double SwitchDistance = 60;

    // A hand isn't perfectly still while it clicks.
    private const double DragThreshold = 3;

    // A larger portal leaves enough room for three figures next to each other, for one row of them, and for its own title and hint.
    private const double FiguresWidth = 456;
    private const double FiguresHeight = 400;
    private const double TextHeight = 108;

    private static readonly PortalPlacement Initial = new();

    private Resizing? _resizing;
    private bool _wasClicked;

    static PortalSplitPanel() => AffectsMeasure<PortalSplitPanel>(PlacementProperty, HasRoomBesideProperty);

    /// <summary>Where the user wants the portal, and how large.</summary>
    public PortalPlacement Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    /// <summary>Whether the portal can be beside the figures. Otherwise, it is always below them.</summary>
    public bool HasRoomBeside
    {
        get => GetValue(HasRoomBesideProperty);
        set => SetValue(HasRoomBesideProperty, value);
    }

    /// <summary>How large the places below the figures can be right now.</summary>
    public double PlaceSize
    {
        get;
        private set => SetAndRaise(PlaceSizeProperty, ref field, value);
    }

    private bool IsBelow => Placement.IsBelow || !HasRoomBeside;

    private Control Portal => Children[0];

    private Control Figures => Children[1];

    private Control Edge => Children[2];

    protected override Size MeasureOverride(Size availableSize)
    {
        if (IsBelow)
        {
            PlaceSize = Fit(Placement.PlaceSize, MinPlaceSize, GetMaxPlaceSize(availableSize));
            Portal.Measure(availableSize);
            Figures.Measure(availableSize.WithHeight(Math.Max(0, availableSize.Height - Portal.DesiredSize.Height)));
        }
        else
        {
            var width = GetPortalWidth(availableSize);
            Portal.Measure(availableSize.WithWidth(width));
            Figures.Measure(availableSize.WithWidth(Math.Max(0, availableSize.Width - width)));
        }
        Edge.Measure(availableSize);
        return availableSize;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var bounds = new Rect(finalSize);
        if (IsBelow)
        {
            var portal = bounds.WithY(Math.Max(0, finalSize.Height - Portal.DesiredSize.Height));
            Portal.Arrange(portal.WithHeight(finalSize.Height - portal.Y));
            Figures.Arrange(bounds.WithHeight(portal.Y));
            Edge.Arrange(portal.WithHeight(Edge.DesiredSize.Height));
        }
        else
        {
            var portal = bounds.WithX(Math.Max(0, finalSize.Width - GetPortalWidth(finalSize)));
            Portal.Arrange(portal.WithWidth(finalSize.Width - portal.X));
            Figures.Arrange(bounds.WithWidth(portal.X));
            Edge.Arrange(portal.WithWidth(Edge.DesiredSize.Width));
        }
        return finalSize;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PlacementProperty || change.Property == HasRoomBesideProperty)
            Classes.Set(BelowClass, IsBelow);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (_resizing is not null || e.Source is not Visual source || !IsEdge(source) || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        e.Handled = true;

        // The count only tells how quickly the button was pressed, and not whether the edge was dragged in between.
        BeginResizing(e.Pointer, e.GetPosition(this), isDoubleClick: _wasClicked && e.ClickCount == 2);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_resizing is not { } resizing || e.Pointer != resizing.Pointer)
            return;

        var position = e.GetPosition(this);
        resizing.HasMoved |= Point.Distance(position, resizing.Start) >= DragThreshold;
        if (resizing.HasMoved)
            SetCurrentValue(PlacementProperty, Resize(resizing, resizing.Start - position));
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_resizing is { } resizing && e.Pointer == resizing.Pointer)
            EndResizing(resizing);
    }

    private bool IsEdge(Visual source) => source == Edge || Edge.IsVisualAncestorOf(source);

    private void BeginResizing(IPointer pointer, Point position, bool isDoubleClick)
    {
        var (size, maxSize) = IsBelow ? GetPlaceSizes() : (Portal.Bounds.Width, GetMaxPortalWidth(Bounds.Size));
        _resizing = new Resizing(pointer, position, isDoubleClick, Placement, IsBelow, size, maxSize);
        Cursor = Edge.Cursor;
        Classes.Add(ResizingClass);
        pointer.Capture(this);
    }

    private void EndResizing(Resizing resizing)
    {
        _resizing = null;
        Classes.Remove(ResizingClass);
        ClearValue(CursorProperty);

        if (resizing is { IsDoubleClick: true, HasMoved: false })
            SetCurrentValue(PlacementProperty, Initial);
        _wasClicked = resizing is { IsDoubleClick: false, HasMoved: false };
    }

    // Everything follows from where it began, so the portal also comes back from the other spot while the user still holds the edge.
    private PortalPlacement Resize(Resizing resizing, Vector growth)
    {
        var minSize = resizing.IsBelow ? MinPlaceSize : MinPortalWidth;
        var wantedSize = resizing.Size + (resizing.IsBelow ? growth.Y : growth.X);
        if (HasRoomBeside && wantedSize < minSize - SwitchDistance)
            return resizing.Placement with { IsBelow = !resizing.IsBelow };

        // A size that doesn't fit into the window right now is still the one that the user has chosen.
        var size = Fit(wantedSize, minSize, resizing.MaxSize);
        if (size == resizing.Size)
            return resizing.Placement;

        return resizing.IsBelow
            ? resizing.Placement with { PlaceSize = Math.Round(size) }
            : resizing.Placement with { Width = Math.Round(size) };
    }

    // In a narrow window, the row of the places can't be as large as its height allows.
    private (double Size, double MaxSize) GetPlaceSizes()
    {
        var maxSize = Portal.GetVisualDescendants().OfType<PlacesPanel>().First().MaxPlaceSize;
        return (Math.Min(PlaceSize, maxSize), Math.Min(GetMaxPlaceSize(Bounds.Size), maxSize));
    }

    private double GetPortalWidth(Size size) => Fit(Placement.Width, MinPortalWidth, GetMaxPortalWidth(size));

    private static double GetMaxPortalWidth(Size size) => Math.Max(Initial.Width, Math.Min(size.Width - FiguresWidth, size.Height - TextHeight));

    private static double GetMaxPlaceSize(Size size) => Math.Max(Initial.PlaceSize, size.Height - FiguresHeight);

    private static double Fit(double size, double min, double max) => Math.Min(Math.Max(size, min), max);

    /// <summary>A drag of the edge, or a click on it as long as it hasn't moved.</summary>
    /// <param name="Pointer">The mouse or finger that holds the edge.</param>
    /// <param name="Start">Where it began.</param>
    /// <param name="IsDoubleClick">Whether the edge was clicked right before.</param>
    /// <param name="Placement">What the user had chosen before.</param>
    /// <param name="IsBelow">Whether it began below the figures.</param>
    /// <param name="Size">How wide the portal or how large its places were.</param>
    /// <param name="MaxSize">How large they can become.</param>
    private sealed record Resizing(IPointer Pointer, Point Start, bool IsDoubleClick, PortalPlacement Placement, bool IsBelow, double Size, double MaxSize)
    {
        public bool HasMoved { get; set; }
    }
}
