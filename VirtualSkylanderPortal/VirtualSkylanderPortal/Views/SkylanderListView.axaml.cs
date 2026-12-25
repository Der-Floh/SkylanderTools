using Avalonia.Controls;

using SkylanderTools.Common.Avalonia.Controls;

using VirtualSkylanderPortal.ViewModels;

namespace VirtualSkylanderPortal.Views;

/// <summary>The figures of a game as cards, with filters.</summary>
public sealed partial class SkylanderListView : UserControl
{
    public SkylanderListView() => InitializeComponent();

    private void OnCardsSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (DataContext is SkylanderListViewModel viewModel && Cards.ItemsPanelRoot is TilePanel panel)
            viewModel.ColumnCount = panel.ColumnCount;
    }
}
