using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.VisualTree;

using VirtualSkylanderPortal.Gui.Core.ViewModels;

namespace VirtualSkylanderPortal.Gui.Core.Views;

/// <summary>The app's content: the figures and the portal. Figures can be dragged from both of them, while a
/// picture of the figure follows the pointer.</summary>
public sealed partial class MainView : UserControl
{
    private const double DragThreshold = 5;
    private const string DraggedClass = "dragged";
    private const string DropTargetClass = "dropTarget";

    private Point _pressPosition;
    private ContentPresenter? _source;
    private ContentPresenter? _target;

    /// <summary>Creates the view.</summary>
    public MainView()
    {
        InitializeComponent();
    }

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        _pressPosition = e.GetPosition(this);
        _source = FindContainer<IFigureSource>(e.Source);
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_source?.Content is not IFigureSource { Figure: { } figure })
            return;

        var position = e.GetPosition(this);
        if (!DragPreview.IsVisible && Point.Distance(position, _pressPosition) < DragThreshold)
            return;

        _source.Classes.Set(DraggedClass, true);
        DragPreview.DataContext = figure;
        DragPreview.IsVisible = true;
        Canvas.SetLeft(DragPreview, position.X - (DragPreview.Width / 2));
        Canvas.SetTop(DragPreview, position.Y - (DragPreview.Height / 2));
        SetTarget(FindContainer<PortalSlotViewModel>(this.InputHitTest(position)));
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (DragPreview.IsVisible && _source?.Content is IFigureSource source && DataContext is MainViewModel viewModel)
            _ = viewModel.Portal.DropAsync(source, _target?.Content as PortalSlotViewModel);
        EndDrag();
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        EndDrag();
    }

    private void EndDrag()
    {
        SetTarget(null);
        _source?.Classes.Set(DraggedClass, false);
        _source = null;
        DragPreview.IsVisible = false;
    }

    private void SetTarget(ContentPresenter? target)
    {
        _target?.Classes.Set(DropTargetClass, false);
        _target = target;
        _target?.Classes.Set(DropTargetClass, true);
    }

    private static ContentPresenter? FindContainer<T>(object? hit)
        => (hit as Visual)?.GetSelfAndVisualAncestors()
            .OfType<ContentPresenter>()
            .FirstOrDefault(container => container.Content is T);
}
