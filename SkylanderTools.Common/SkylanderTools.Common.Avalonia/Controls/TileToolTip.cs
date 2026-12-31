using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Makes tooltips suitable for tiles that are close together. They close when the pointer leaves their tile, although Avalonia
/// keeps them open while it is on them, because they cover other tiles. As a finger can't hover, they are also open as long as one is
/// held on their tile. Such a touch is no click. Keys and controllers can't hover either, so they open the tooltip of the tile they lead to.</summary>
public static class TileToolTip
{
    public static readonly AttachedProperty<bool> IsEnabledProperty = AvaloniaProperty.RegisterAttached<Control, bool>("IsEnabled", typeof(TileToolTip));

    private static readonly AttachedProperty<bool> IsHeldProperty = AvaloniaProperty.RegisterAttached<Control, bool>("IsHeld", typeof(TileToolTip));

    static TileToolTip()
    {
        InputElement.PointerExitedEvent.AddClassHandler<Control>(OnPointerExited);
        InputElement.HoldingEvent.AddClassHandler<Control>(OnHolding);
        InputElement.GotFocusEvent.AddClassHandler<Control>(OnGotFocus);
        InputElement.LostFocusEvent.AddClassHandler<Control>((control, _) => Close(control));
        InputElement.PointerCaptureLostEvent.AddClassHandler<Control>((control, _) => control.ClearValue(IsHeldProperty));
        IsHeldProperty.Changed.AddClassHandler<Control>((control, e) => ToolTip.SetIsOpen(control, e.GetNewValue<bool>()));
        Button.ClickEvent.AddClassHandler<Button>((button, e) => e.Handled |= button.GetValue(IsHeldProperty));
    }

    public static bool GetIsEnabled(Control control) => control.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(Control control, bool value) => control.SetValue(IsEnabledProperty, value);

    private static void OnPointerExited(Control control, PointerEventArgs e) => Close(control);

    private static void Close(Control control)
    {
        if (GetIsEnabled(control))
            ToolTip.SetIsOpen(control, false);
    }

    private static void OnGotFocus(Control control, FocusChangedEventArgs e)
    {
        if (GetIsEnabled(control) && e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional)
            ToolTip.SetIsOpen(control, true);
    }

    private static void OnHolding(Control control, HoldingRoutedEventArgs e)
    {
        if (GetIsEnabled(control) && e.HoldingState is HoldingState.Started)
            control.SetValue(IsHeldProperty, true);
    }
}
