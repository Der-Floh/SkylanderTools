using Avalonia.Controls;

using VirtualSkylanderPortal.Gui.Core.ViewModels;

namespace VirtualSkylanderPortal.Gui.Core.Views;

/// <summary>The figures of a game as cards, with filters and a search.</summary>
public sealed partial class SkylanderListView : UserControl
{
    /// <summary>The width of a card. All cards are equally wide, so that every row has as many as the others.</summary>
    public const double CardWidth = 156;

    /// <summary>Creates the view.</summary>
    public SkylanderListView()
    {
        InitializeComponent();
    }

    private void OnCardsSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (DataContext is SkylanderListViewModel viewModel)
            viewModel.ColumnCount = Math.Max(1, (int)(e.NewSize.Width / CardWidth));
    }
}
