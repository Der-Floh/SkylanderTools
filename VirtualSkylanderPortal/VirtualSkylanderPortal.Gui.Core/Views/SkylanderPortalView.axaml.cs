using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Gui.Core.ViewModels;

namespace VirtualSkylanderPortal.Gui.Core.Views;

/// <summary>The 2x2 portal panel; hosts drag-and-drop of figures between slots and off the portal.</summary>
public sealed partial class SkylanderPortalView : UserControl, IDragHost
{
    private readonly DragController _drag;
    private PortalSlot? _sourceSlot;
    private Border? _sourceBorder;
    private bool _isOverSourceSlot;

    /// <summary>Creates the view.</summary>
    public SkylanderPortalView()
    {
        InitializeComponent();
        _drag = new DragController(this, this);
        AddHandler(UnloadedEvent, OnUnloaded);
    }

    private void OnUnloaded(object? sender, RoutedEventArgs e) => _drag.CancelIfDragging();

    private void RemoveFromPortal_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { DataContext: PortalSlot slot })
            (DataContext as SkylanderPortalViewModel)?.RemoveSkylanderCommand.Execute(slot);
    }

    private void Slot_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        if (sender is not Border border || border.DataContext is not PortalSlot slot || slot.SkyObject is null)
            return;
        _sourceBorder = border;
        _sourceSlot = slot;
        _drag.ArmPress(e.GetPosition(this));
    }

    private void Slot_PointerMoved(object? sender, PointerEventArgs e) => _drag.OnPointerMoved(e);

    SkyObject? IDragHost.ResolveDragged() => _sourceSlot?.SkyObject;

    Visual? IDragHost.DimTarget => _sourceBorder;

    Border? IDragHost.ResolveHighlight(Border? hit)
    {
        _isOverSourceSlot = hit == _sourceBorder;
        return _isOverSourceSlot ? null : hit;
    }

    void IDragHost.CompleteDrop(SkyObject dragged, Border? targetBorder)
    {
        if (DataContext is not SkylanderPortalViewModel portalVm || _sourceSlot is null)
            return;

        if (targetBorder?.DataContext is PortalSlot targetSlot)
            portalVm.PlaceInSlot(dragged, targetSlot);
        else if (!_isOverSourceSlot)
            portalVm.RemoveSkylanderCommand.Execute(_sourceSlot);
    }

    void IDragHost.OnPressReset()
    {
        _sourceSlot = null;
        _sourceBorder = null;
        _isOverSourceSlot = false;
    }
}
