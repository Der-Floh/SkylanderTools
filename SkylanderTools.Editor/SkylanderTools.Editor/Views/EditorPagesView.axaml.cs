using System.Runtime.CompilerServices;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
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
