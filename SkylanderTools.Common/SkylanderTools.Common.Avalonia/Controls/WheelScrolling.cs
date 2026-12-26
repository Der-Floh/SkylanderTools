using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Lets the mouse wheel scroll the page across a field. Avalonia's own fields change their value with it instead.</summary>
internal static class WheelScrolling
{
    public static void Enable()
    {
        ScrollAcross<ComboBox>(box => box.IsDropDownOpen);
        ScrollAcross<CalendarDatePicker>(picker => picker.IsDropDownOpen);
        ScrollAcross<NumericUpDown>(_ => false);
    }

    // A handled event is ignored by everything inside the field, but the page around it still needs it.
    private static void ScrollAcross<TField>(Func<TField, bool> isOpen) where TField : Control
    {
        InputElement.PointerWheelChangedEvent.AddClassHandler<TField>((field, e) => e.Handled |= !isOpen(field), RoutingStrategies.Tunnel);
        InputElement.PointerWheelChangedEvent.AddClassHandler<TField>((field, e) => e.Handled &= isOpen(field), RoutingStrategies.Bubble, handledEventsToo: true);
    }
}
