using System.Runtime.CompilerServices;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace SkylanderTools.Editor.Views;

/// <summary>The open figure and its pages, with the navigation between them.</summary>
public sealed partial class EditorPagesView : UserControl
{
    private readonly ConditionalWeakTable<object, StrongBox<Vector>> _pageOffsets = [];
    private decimal? _emptiedValue;

    public EditorPagesView()
    {
        InitializeComponent();
        AddHandler(NumericUpDown.ValueChangedEvent, OnNumberChanged);
        AddHandler(LostFocusEvent, OnFieldLeft, handledEventsToo: true);
    }

    /// <summary>Moves the focus to the first control of the page that isn't a text field. If the page has none, the panel of the figure takes it.</summary>
    public void FocusPage()
        => Dispatcher.UIThread.Post(() => (FindFirstControl(PageHost) ?? FindFirstControl(FigurePanel))?.Focus(NavigationMethod.Directional), DispatcherPriority.Loaded);

    /// <summary>Scrolls the page, wherever the focus is.</summary>
    /// <param name="distance">How far to scroll down, or up if it is negative.</param>
    public void ScrollPage(double distance)
    {
        var scroller = PageHost.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(scroller => scroller.Extent.Height > scroller.Viewport.Height) ?? Body;
        scroller.Offset += new Vector(0, distance);
    }

    private static InputElement? FindFirstControl(Visual area)
        => area.GetVisualDescendants().OfType<InputElement>()
            .FirstOrDefault(control => control is { Focusable: true, IsEffectivelyVisible: true, IsEffectivelyEnabled: true } and not TextBox && KeyboardNavigation.GetIsTabStop(control));

    // In the narrow layout, one scroll viewer is around all pages. Each page has its own place in it and starts at the top.
    private void OnPageHostPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != ContentProperty)
            return;

        if (e.OldValue is not null)
            _pageOffsets.AddOrUpdate(e.OldValue, new(Body.Offset));
        Body.Offset = default;
        if (e.NewValue is not null && _pageOffsets.TryGetValue(e.NewValue, out var offset))
            ScrollAfterLayout(offset.Value);
    }

    private void ScrollAfterLayout(Vector offset)
    {
        Body.LayoutUpdated += OnLayoutUpdated;

        void OnLayoutUpdated(object? sender, EventArgs e)
        {
            Body.LayoutUpdated -= OnLayoutUpdated;
            Body.Offset = offset;
        }
    }

    private void OnNumberChanged(object? sender, NumericUpDownValueChangedEventArgs e)
    {
        if (e.NewValue is null)
            _emptiedValue = e.OldValue;
    }

    // An empty number field doesn't change the figure, so it shows its value again once it is left.
    private void OnFieldLeft(object? sender, RoutedEventArgs e)
    {
        if ((e.Source as Visual)?.FindAncestorOfType<NumericUpDown>() is { Value: null } field)
            field.SetCurrentValue(NumericUpDown.ValueProperty, _emptiedValue);
    }
}
