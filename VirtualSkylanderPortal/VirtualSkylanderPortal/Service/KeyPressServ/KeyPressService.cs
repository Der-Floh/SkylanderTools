using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;

using SkylanderTools.Common.Avalonia.Service.TopLevelServ;

namespace VirtualSkylanderPortal.Service.KeyPressServ;

/// <inheritdoc cref="IKeyPressService"/>
/// <summary>Creates the service.</summary>
/// <param name="topLevels">Provides the window that has the focus.</param>
public sealed class KeyPressService(ITopLevelProvider topLevels) : IKeyPressService
{
    private const string FocusVisibleClass = ":focus-visible";

    /// <inheritdoc/>
    public void Press(Key key)
    {
        var topLevel = topLevels.GetTopLevel();
        var target = FindTarget(topLevel);
        var press = CreateEvent(InputElement.KeyDownEvent, key, target);
        TryShortcuts(target, press);
        if (!press.Handled)
            target.RaiseEvent(press);
        target.RaiseEvent(CreateEvent(InputElement.KeyUpEvent, key, target));
        Dispatcher.UIThread.Post(() => ShowFocus(topLevel), DispatcherPriority.Background);
    }

    private static InputElement FindTarget(TopLevel topLevel)
    {
        if (topLevel.FocusManager?.GetFocusedElement() is null)
            topLevel.FocusManager?.TryMoveFocus(NavigationDirection.Next);
        return topLevel.FocusManager?.GetFocusedElement() as InputElement ?? topLevel;
    }

    // A dropdown that closes and a question that opens move the focus without showing it.
    private static void ShowFocus(TopLevel topLevel)
    {
        if (topLevel.FocusManager?.GetFocusedElement() is not InputElement focused
            || focused.Classes.Contains(FocusVisibleClass) || focused.GetLogicalAncestors().OfType<Popup>().Any())
            return;

        topLevel.FocusManager.Focus(null);
        focused.Focus(NavigationMethod.Directional);
    }

    // Avalonia looks for shortcuts before it raises the event of a real key.
    private static void TryShortcuts(InputElement target, KeyEventArgs press)
    {
        foreach (var shortcut in target.GetSelfAndVisualAncestors().OfType<InputElement>().SelectMany(element => element.KeyBindings).ToList())
        {
            if (press.Handled)
                return;
            shortcut.TryHandle(press);
        }
    }

    private static KeyEventArgs CreateEvent(RoutedEvent routedEvent, Key key, InputElement source)
        => new() { RoutedEvent = routedEvent, Key = key, KeyDeviceType = KeyDeviceType.Gamepad, Source = source };
}
