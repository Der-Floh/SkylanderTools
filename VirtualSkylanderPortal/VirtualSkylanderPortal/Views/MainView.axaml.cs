using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using Material3.Avalonia.Controls;

using VirtualSkylanderPortal.ViewModels;

namespace VirtualSkylanderPortal.Views;

/// <summary>The app's content: the figures and the portal. Figures can be dragged from both of them, while a
/// picture of the figure follows the pointer.</summary>
public sealed partial class MainView : UserControl
{
    private const double DragThreshold = 5;
    private const string DraggingClass = "dragging";
    private const string DraggedClass = "dragged";
    private const string DropTargetClass = "drop-target";

    private IPointer? _pointer;
    private Point _pressPosition;
    private IFigureSource? _source;
    private ContentPresenter? _sourceContainer;
    private ContentPresenter? _target;

    public MainView()
    {
        InitializeComponent();

        // The cards are buttons, which keep these events for themselves, so the view has to see them first.
        AddHandler(PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer == _pointer)
            EndDrag();
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DragPreview.IsVisible || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        // The small buttons on a figure are for clicks only.
        if ((e.Source as Visual)?.FindAncestorOfType<IconButton>(includeSelf: true) is not null)
            return;

        _pointer = e.Pointer;
        _pressPosition = e.GetPosition(this);
        _sourceContainer = FindContainer<IFigureSource>(e.Source);
        _source = _sourceContainer?.Content as IFigureSource;
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        if (e.Pointer != _pointer || _source?.Figure is not { } figure)
            return;

        var position = e.GetPosition(this);
        if (!DragPreview.IsVisible)
        {
            if (Point.Distance(position, _pressPosition) < DragThreshold)
                return;
            BeginDrag(figure, e.Pointer);
        }

        Canvas.SetLeft(DragPreview, position.X - (DragPreview.Width / 2));
        Canvas.SetTop(DragPreview, position.Y - (DragPreview.Height / 2));
        SetTarget(FindContainer<PortalSlotViewModel>(this.InputHitTest(position)));
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != _pointer)
            return;

        if (DragPreview.IsVisible && _source is not null && DataContext is MainViewModel viewModel)
            _ = viewModel.Portal.DropAsync(_source, _target?.Content as PortalSlotViewModel);
        EndDrag();
    }

    private void BeginDrag(object figure, IPointer pointer)
    {
        // Taking the pointer away from the card keeps the end of the drag from counting as a click.
        pointer.Capture(this);
        Classes.Add(DraggingClass);
        _sourceContainer?.Classes.Add(DraggedClass);
        DragPreview.DataContext = figure;
        DragPreview.IsVisible = true;
    }

    private void EndDrag()
    {
        SetTarget(null);
        Classes.Remove(DraggingClass);
        _sourceContainer?.Classes.Remove(DraggedClass);
        _sourceContainer = null;
        _source = null;
        _pointer = null;
        DragPreview.IsVisible = false;
    }

    private void SetTarget(ContentPresenter? target)
    {
        _target?.Classes.Remove(DropTargetClass);
        _target = target;
        _target?.Classes.Add(DropTargetClass);
    }

    private static ContentPresenter? FindContainer<T>(object? hit)
        => (hit as Visual)?.GetSelfAndVisualAncestors()
            .OfType<ContentPresenter>()
            .FirstOrDefault(container => container.Content is T);
}
