using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using Material3.Avalonia.Controls;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Checks that the hand cursor shows what the user can click or grab.</summary>
public static class HandCursorCheck
{
    /// <summary>Finds the visible controls of a window that can be clicked, but have another cursor. Scroll bars keep the arrow.</summary>
    public static IReadOnlyList<string> FindOtherCursors(TopLevel window)
    {
        Render();
        return [.. window.GetVisualDescendants().OfType<Control>()
            .Where(control => control is Button or ComboBox or Slider or Thumb or ListBoxItem or NavigationRailItem or NavigationBarItem)
            .Where(control => control.IsEffectivelyVisible && control.IsEffectivelyEnabled && control.FindAncestorOfType<ScrollBar>() is null)
            .Select(control => (Control: control, Cursor: FindCursor(control, window)))
            .Where(found => found.Cursor is not null && found.Cursor != nameof(StandardCursorType.Hand))
            .Select(found => $"{found.Control.GetType().Name} '{AutomationProperties.GetName(found.Control) ?? found.Control.Name}' has {found.Cursor}")];
    }

    /// <summary>Finds the cursor in the middle of a control.</summary>
    /// <returns>Its name, or <see langword="null"/> if something else is in front of the control.</returns>
    public static string? GetCursor(Control control, TopLevel window)
    {
        Render();
        return FindCursor(control, window);
    }

    // Only what was rendered can be hit.
    private static void Render()
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
    }

    private static string? FindCursor(Control control, TopLevel window)
    {
        var center = control.TranslatePoint(new Rect(control.Bounds.Size).Center, window);
        return center is not null && window.InputHitTest(center.Value) is InputElement hit && (hit == control || control.IsVisualAncestorOf(hit))
            ? hit.Cursor?.ToString() ?? nameof(StandardCursorType.Arrow)
            : null;
    }
}
