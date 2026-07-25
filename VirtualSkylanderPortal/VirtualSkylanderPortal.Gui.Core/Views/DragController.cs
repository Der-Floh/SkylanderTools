using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Gui.Core.Converters;

namespace VirtualSkylanderPortal.Gui.Core.Views;

/// <summary>The per-view knobs the shared <see cref="DragController"/> calls into for the parts of a
/// figure drag that differ between the portal panel and a browser card.</summary>
internal interface IDragHost
{
    /// <summary>The figure to drag once the pointer passes the drag threshold, or null to cancel.</summary>
    SkyObject? ResolveDragged();

    /// <summary>The visual dimmed while its figure is being dragged, or null to dim nothing.</summary>
    Visual? DimTarget { get; }

    /// <summary>Maps the slot border hit-tested under the pointer to the one that should show the drop
    /// highlight (or null for no highlight).</summary>
    Border? ResolveHighlight(Border? hit);

    /// <summary>Applies the drop of <paramref name="dragged"/> onto <paramref name="targetBorder"/>
    /// (null when released off any slot).</summary>
    void CompleteDrop(SkyObject dragged, Border? targetBorder);

    /// <summary>Clears any source state captured on press once a drag ends or is abandoned before it starts.</summary>
    void OnPressReset();
}

/// <summary>The shared pointer-drag machinery for figure drag-and-drop: threshold detection, the overlay
/// preview, slot hit-testing, and highlight/cleanup. Per-view differences go through <see cref="IDragHost"/>.</summary>
internal sealed class DragController
{
    private readonly Control _owner;
    private readonly IDragHost _host;

    private Point? _dragStartPoint;
    private bool _isDragging;
    private SkyObject? _draggingSkylander;
    private Border? _highlightedSlot;
    private Image? _dragPreview;
    private Canvas? _dragPreviewCanvas;
    private OverlayLayer? _dragOverlayLayer;
    private TopLevel? _dragTopLevel;

    public DragController(Control owner, IDragHost host)
    {
        _owner = owner;
        _host = host;
    }

    /// <summary>Records the press position that a subsequent move may promote into a drag.</summary>
    public void ArmPress(Point startPoint) => _dragStartPoint = startPoint;

    /// <summary>Handles a pointer move: starts the drag once the threshold is crossed, then follows it.</summary>
    public void OnPointerMoved(PointerEventArgs e)
    {
        if (_isDragging || _dragStartPoint is null) return;

        if (!e.GetCurrentPoint(_owner).Properties.IsLeftButtonPressed)
        {
            _dragStartPoint = null;
            _host.OnPressReset();
            return;
        }

        var delta = e.GetPosition(_owner) - _dragStartPoint.Value;
        if (Math.Abs(delta.X) < DragDropConstants.DragThresholdPixels && Math.Abs(delta.Y) < DragDropConstants.DragThresholdPixels) return;

        if (_host.ResolveDragged() is not SkyObject group)
        {
            _dragStartPoint = null;
            _host.OnPressReset();
            return;
        }

        _dragStartPoint = null;
        _isDragging = true;
        _draggingSkylander = group;
        if (_host.DimTarget is { } dim)
            dim.Opacity = DragDropConstants.DragSourceOpacity;

        _dragTopLevel = TopLevel.GetTopLevel(_owner);
        _dragTopLevel?.AddHandler(InputElement.PointerMovedEvent, OnDragPointerMoved);
        _dragTopLevel?.AddHandler(InputElement.PointerReleasedEvent, OnDragPointerReleased);

        _dragOverlayLayer = OverlayLayer.GetOverlayLayer(_owner);
        var iconPath = SkyAssets.ResolveIconPath(group.CurrentVariant);
        if (_dragOverlayLayer is not null && iconPath is not null)
        {
            var bitmap = UriImageConverter.Load(iconPath);
            if (bitmap is not null)
            {
                _dragPreview = new Image { Source = bitmap, Width = DragDropConstants.DragPreviewSize, Height = DragDropConstants.DragPreviewSize, Opacity = DragDropConstants.DragPreviewOpacity, IsHitTestVisible = false };
                _dragPreviewCanvas = new Canvas { Width = 0, Height = 0, IsHitTestVisible = false };
                _dragPreviewCanvas.Children.Add(_dragPreview);
                _dragOverlayLayer.Children.Add(_dragPreviewCanvas);

                var startPos = e.GetPosition(_dragOverlayLayer);
                Canvas.SetLeft(_dragPreview, startPos.X - DragDropConstants.DragPreviewOffset);
                Canvas.SetTop(_dragPreview, startPos.Y - DragDropConstants.DragPreviewOffset);
            }
        }
    }

    /// <summary>Ends an in-flight drag without dropping (e.g. when the owning view unloads).</summary>
    public void CancelIfDragging()
    {
        if (_isDragging)
            EndDrag(drop: false);
    }

    private void OnDragPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_isDragging) return;

        if (!e.GetCurrentPoint(null).Properties.IsLeftButtonPressed)
        {
            EndDrag(drop: false);
            return;
        }

        if (_dragPreview is not null && _dragOverlayLayer is not null)
        {
            var pos = e.GetPosition(_dragOverlayLayer);
            Canvas.SetLeft(_dragPreview, pos.X - DragDropConstants.DragPreviewOffset);
            Canvas.SetTop(_dragPreview, pos.Y - DragDropConstants.DragPreviewOffset);
        }

        UpdateSlotHighlight(e);
    }

    private void OnDragPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_isDragging) return;
        UpdateSlotHighlight(e);
        EndDrag(drop: true);
    }

    private void EndDrag(bool drop)
    {
        _dragTopLevel?.RemoveHandler(InputElement.PointerMovedEvent, OnDragPointerMoved);
        _dragTopLevel?.RemoveHandler(InputElement.PointerReleasedEvent, OnDragPointerReleased);
        _dragTopLevel = null;

        if (_dragPreviewCanvas is not null)
        {
            _dragOverlayLayer?.Children.Remove(_dragPreviewCanvas);
            _dragPreview = null;
            _dragPreviewCanvas = null;
            _dragOverlayLayer = null;
        }

        var targetBorder = _highlightedSlot;
        _highlightedSlot = null;
        targetBorder?.Classes.Remove("drag-over");

        if (_host.DimTarget is { } dim)
            dim.Opacity = 1.0;

        if (drop && _draggingSkylander is not null)
            _host.CompleteDrop(_draggingSkylander, targetBorder);

        _draggingSkylander = null;
        _isDragging = false;
        _host.OnPressReset();
    }

    private void UpdateSlotHighlight(PointerEventArgs e)
    {
        var newSlot = _host.ResolveHighlight(FindSlotBorderAt(e));
        if (newSlot == _highlightedSlot) return;

        _highlightedSlot?.Classes.Remove("drag-over");
        _highlightedSlot = newSlot;
        _highlightedSlot?.Classes.Add("drag-over");
    }

    private Border? FindSlotBorderAt(PointerEventArgs e)
    {
        var topLevel = _dragTopLevel ?? TopLevel.GetTopLevel(_owner);
        if (topLevel is null) return null;

        var pos = e.GetPosition(topLevel);
        var hit = (topLevel as IInputElement)?.InputHitTest(pos) as Visual;

        while (hit is not null)
        {
            if (hit is Border border && border.DataContext is PortalSlot)
                return border;
            hit = hit.GetVisualParent();
        }
        return null;
    }
}
