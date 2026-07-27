using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Gui.Core.ViewModels;

namespace VirtualSkylanderPortal.Gui.Core.Views;

/// <summary>One figure card in the browser grid; the drag source for placing a figure on the portal.</summary>
public sealed partial class SkylanderItemView : UserControl, IDragHost
{
    private readonly DragController _drag;

    /// <summary>Creates the view.</summary>
    public SkylanderItemView()
    {
        InitializeComponent();
        _drag = new DragController(this, this);
        DataContextChanged += OnDataContextChanged;
        AddHandler(UnloadedEvent, OnUnloaded);
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
        => VariantButton.IsVisible = DataContext is SkyObject group && group.Variants.Count > 1;

    /// <summary>Highlights this card as the controller's current selection.</summary>
    public void SetControllerSelected(bool selected) => ItemCard.Classes.Set("controller-selected", selected);

    private void OnUnloaded(object? sender, RoutedEventArgs e) => _drag.CancelIfDragging();

    private void AddToPortal_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not SkyObject skylander)
            return;
        var listVm = this.FindAncestorOfType<SkylanderListView>()?.DataContext as SkylanderListViewModel;
        listVm?.AddToPortalCommand.Execute(skylander);
    }

    private void VariantButton_Click(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (DataContext is not SkyObject group || sender is not Control control)
            return;

        var menu = new ContextMenu();
        foreach (var variant in group.Variants)
        {
            var captured = variant;
            var item = new MenuItem { Header = VariantLabel(variant), IsEnabled = variant != group.CurrentVariant };
            item.Click += (_, _) => group.SelectVariant(captured);
            menu.Items.Add(item);
        }
        menu.Open(control);
    }

    private static string VariantLabel(SkyObjectEntry variant)
        => variant.Variants.Count > 0 ? string.Join(" ", variant.Variants) : "Base";

    private void Border_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            _drag.ArmPress(e.GetPosition(this));
    }

    private void Border_PointerMoved(object? sender, PointerEventArgs e) => _drag.OnPointerMoved(e);

    SkyObject? IDragHost.ResolveDragged() => DataContext as SkyObject;

    Visual? IDragHost.DimTarget => this;

    Border? IDragHost.ResolveHighlight(Border? hit)
        => hit is not null && IsValidDrop(hit) ? hit : null;

    void IDragHost.CompleteDrop(SkyObject dragged, Border? targetBorder)
    {
        if (targetBorder?.DataContext is not PortalSlot slot)
            return;
        if (targetBorder.FindAncestorOfType<SkylanderPortalView>()?.DataContext is SkylanderPortalViewModel portalVm)
            portalVm.PlaceInSlot(dragged, slot);
    }

    void IDragHost.OnPressReset() { }

    private static bool IsValidDrop(Border slotBorder)
        => slotBorder.DataContext is PortalSlot
            && slotBorder.FindAncestorOfType<SkylanderPortalView>()?.DataContext is SkylanderPortalViewModel;
}
