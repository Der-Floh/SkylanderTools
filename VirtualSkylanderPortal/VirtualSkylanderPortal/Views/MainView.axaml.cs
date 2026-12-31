using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using Material3.Avalonia.Controls;

using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.ViewModels;

namespace VirtualSkylanderPortal.Views;

/// <summary>The app's content: the figures and the portal, or the editor of a figure. Figures can be dragged from both of the former, while a
/// picture of the figure follows the pointer, and Ctrl+E edits them.</summary>
public sealed partial class MainView : UserControl
{
    private const double DragThreshold = 5;
    private const string DraggingClass = "dragging";
    private const string DraggedClass = "dragged";
    private const string DropTargetClass = "drop-target";
    private const string TopDropTargetClass = "drop-top";
    private const string BottomDropTargetClass = "drop-bottom";
    private const string OverHalfClass = "over-half";
    private const string FocusVisibleClass = ":focus-visible";

    private static readonly KeyGesture EditGesture = new(Key.E, KeyModifiers.Control);

    private TopLevel? _topLevel;
    private InputElement? _focusedBeforeEditing;
    private IPointer? _pointer;
    private Point _pressPosition;
    private IFigureSource? _source;
    private ContentPresenter? _sourceContainer;
    private ContentPresenter? _target;
    private SwapForceHalf? _targetHalf;

    public MainView()
    {
        InitializeComponent();

        // The cards are buttons, which keep these events for themselves, so the view has to see them first.
        AddHandler(PointerPressedEvent, OnPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, OnMoved, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, OnReleased, RoutingStrategies.Tunnel);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        _topLevel?.AddHandler(KeyDownEvent, OnKeyDownAnywhere);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _topLevel?.RemoveHandler(KeyDownEvent, OnKeyDownAnywhere);
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Pointer == _pointer)
            EndDrag();
    }

    private void OnKeyDownAnywhere(object? sender, KeyEventArgs e)
    {
        if (!FiguresArea.IsVisible || !EditGesture.Matches(e))
            return;

        // The mouse can rest anywhere while somebody goes through the figures with the keyboard.
        var focused = _topLevel?.FocusManager?.GetFocusedElement() as InputElement;
        var hovered = this.GetVisualDescendants().OfType<ContentPresenter>().FirstOrDefault(container => container is { IsPointerOver: true, Content: IFigureSource });
        var container = focused?.Classes.Contains(FocusVisibleClass) == true ? FindContainer<IFigureSource>(focused) ?? hovered : hovered ?? FindContainer<IFigureSource>(focused);
        if (container?.Content is not IFigureSource source || !source.EditCommand.CanExecute(null))
            return;

        _focusedBeforeEditing = focused;
        source.EditCommand.Execute(null);
        e.Handled = true;
    }

    private void OnFiguresAreaPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != IsVisibleProperty || !FiguresArea.IsVisible)
            return;

        _focusedBeforeEditing?.Focus(NavigationMethod.Directional);
        _focusedBeforeEditing = null;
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

        var target = FindContainer<PortalPlaceViewModel>(this.InputHitTest(position));
        SetTarget(target, target is null ? null : FindTargetHalf(target, e.GetPosition(target)));

        // The full picture would hide which half it is about.
        DragPreview.Classes.Set(OverHalfClass, _targetHalf is not null);
        Canvas.SetLeft(DragPreview, position.X - (DragPreview.Width / 2));
        Canvas.SetTop(DragPreview, position.Y - (DragPreview.Height / 2));
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.Pointer != _pointer)
            return;

        if (DragPreview.IsVisible && _source is not null && DataContext is MainViewModel viewModel)
            _ = viewModel.Portal.DropAsync(_source, _target?.Content as PortalPlaceViewModel, _targetHalf);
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
        SetTarget(null, half: null);
        Classes.Remove(DraggingClass);
        _sourceContainer?.Classes.Remove(DraggedClass);
        _sourceContainer = null;
        _source = null;
        _pointer = null;
        DragPreview.IsVisible = false;
    }

    private SwapForceHalf? FindTargetHalf(ContentPresenter target, Point position)
        => _source is not null && target.Content is PortalPlaceViewModel place ? place.FindDropHalf(_source, isAboveCenter: position.Y < target.Bounds.Height / 2) : null;

    private void SetTarget(ContentPresenter? target, SwapForceHalf? half)
    {
        if (target == _target && half == _targetHalf)
            return;

        _target?.Classes.RemoveAll([DropTargetClass, TopDropTargetClass, BottomDropTargetClass]);
        (_target, _targetHalf) = (target, half);
        _target?.Classes.Add(half switch
        {
            SwapForceHalf.Top => TopDropTargetClass,
            SwapForceHalf.Bottom => BottomDropTargetClass,
            _ => DropTargetClass,
        });
    }

    private static ContentPresenter? FindContainer<T>(object? hit)
        => (hit as Visual)?.GetSelfAndVisualAncestors()
            .OfType<ContentPresenter>()
            .FirstOrDefault(container => container.Content is T);
}
