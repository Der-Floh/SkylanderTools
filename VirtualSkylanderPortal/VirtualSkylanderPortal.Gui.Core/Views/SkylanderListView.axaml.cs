using System.ComponentModel;

using Avalonia.Controls;
using Avalonia.VisualTree;

using VirtualSkylanderPortal.Gui.Core.ViewModels;

namespace VirtualSkylanderPortal.Gui.Core.Views;

/// <summary>The figure browser: filter bars plus the wrapping grid of figure cards, with controller-driven
/// highlight and column tracking.</summary>
public sealed partial class SkylanderListView : UserControl
{
    private SkylanderListViewModel? _viewModel;
    private SkylanderItemView? _selectedItemView;

    /// <summary>Creates the view.</summary>
    public SkylanderListView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => UpdateColumnCount();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;

        _viewModel = DataContext as SkylanderListViewModel;

        if (_viewModel is not null)
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SkylanderListViewModel.ControllerSelectedIndex)
            or nameof(SkylanderListViewModel.IsControllerNavigating))
        {
            UpdateControllerSelection();
        }
    }

    // The grid wraps, so derive the column count from how many items share the first row's Y.
    private void UpdateColumnCount()
    {
        var wrapPanel = SkylandersItemsControl.FindDescendantOfType<WrapPanel>();
        if (wrapPanel is null || wrapPanel.Children.Count == 0)
            return;

        var firstY = wrapPanel.Children[0].Bounds.Y;
        var columns = Math.Max(1, wrapPanel.Children.Count(c => Math.Abs(c.Bounds.Y - firstY) < 1.0));

        if (_viewModel is not null)
            _viewModel.ColumnCount = columns;
    }

    private void UpdateControllerSelection()
    {
        _selectedItemView?.SetControllerSelected(false);
        _selectedItemView = null;

        if (_viewModel is null || !_viewModel.IsControllerNavigating)
            return;

        // Containers are realised lazily, so the highlight is applied once the container exists.
        var container = SkylandersItemsControl.ContainerFromIndex(_viewModel.ControllerSelectedIndex);
        _selectedItemView = container?.FindDescendantOfType<SkylanderItemView>();

        if (_selectedItemView is null)
            return;

        _selectedItemView.SetControllerSelected(true);
        _selectedItemView.BringIntoView();
    }
}
