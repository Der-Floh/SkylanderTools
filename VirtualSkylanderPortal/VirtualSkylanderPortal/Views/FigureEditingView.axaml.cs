using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace VirtualSkylanderPortal.Views;

/// <summary>The pages of the Editor with a way back to the figures. Its styles only apply here, so that they don't get in the way of the app's own.</summary>
public sealed partial class FigureEditingView : UserControl
{
    public FigureEditingView() => InitializeComponent();

    // The keys only work while something in the view has the focus.
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Dispatcher.UIThread.Post(() => Focus(), DispatcherPriority.Loaded);
    }
}
