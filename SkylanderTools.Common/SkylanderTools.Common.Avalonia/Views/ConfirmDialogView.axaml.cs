using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SkylanderTools.Common.Avalonia.Views;

/// <summary>A question over the whole app. It takes the focus and gives it back afterwards.</summary>
public sealed partial class ConfirmDialogView : UserControl
{
    private const string FocusVisibleClass = ":focus-visible";

    private InputElement? _focusedBefore;
    private NavigationMethod _navigation;

    public ConfirmDialogView() => InitializeComponent();

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        _focusedBefore = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as InputElement;
        _navigation = _focusedBefore?.Classes.Contains(FocusVisibleClass) == true ? NavigationMethod.Directional : NavigationMethod.Unspecified;
        CancelButton.Focus(_navigation);
    }

    // The arrow keys would lead to whatever is behind the question.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || e.Key is not (Key.Left or Key.Right or Key.Up or Key.Down))
            return;

        TopLevel.GetTopLevel(this)?.FocusManager?.TryMoveFocus(e.Key is Key.Left or Key.Up ? NavigationDirection.Previous : NavigationDirection.Next);
        e.Handled = true;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _focusedBefore?.Focus(_navigation);
    }
}
