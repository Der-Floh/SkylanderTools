using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Chrome;
using Avalonia.Input;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>The bar at the top of the app. Where the app draws the title bar itself, this is the title bar: the window's
/// buttons take its height, and its free space moves the window.</summary>
public sealed class AppBar : Border
{
    public AppBar() => WindowDecorationProperties.SetElementRole(this, WindowDecorationsElementRole.TitleBar);

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        LayoutUpdated += OnLayoutUpdated;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        LayoutUpdated -= OnLayoutUpdated;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (TopLevel.GetTopLevel(this) is Window { ExtendClientAreaToDecorationsHint: true } window
            && this.TranslatePoint(new Point(0, Bounds.Height), window) is { } bottom)
            window.ExtendClientAreaTitleBarHeightHint = bottom.Y;
    }
}
