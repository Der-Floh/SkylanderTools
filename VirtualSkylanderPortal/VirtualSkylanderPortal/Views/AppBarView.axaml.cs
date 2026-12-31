using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace VirtualSkylanderPortal.Views;

/// <summary>The app's title bar with the search, which Ctrl+F leads to from everywhere.</summary>
public sealed partial class AppBarView : UserControl
{
    private static readonly KeyGesture SearchGesture = new(Key.F, KeyModifiers.Control);

    private TopLevel? _topLevel;

    public AppBarView() => InitializeComponent();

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

    private void OnKeyDownAnywhere(object? sender, KeyEventArgs e)
    {
        if (!IsEffectivelyVisible || !SearchGesture.Matches(e))
            return;

        SearchBox.Focus();
        SearchBox.SelectAll();
        e.Handled = true;
    }
}
