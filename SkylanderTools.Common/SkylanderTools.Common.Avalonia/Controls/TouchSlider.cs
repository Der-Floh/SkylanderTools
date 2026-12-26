using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>A slider that a finger can scroll the page across: it only follows a finger that moves sideways, and jumps to where it
/// is tapped. Avalonia's own slider jumps as soon as it is touched.</summary>
public sealed class TouchSlider : Slider
{
    private const double DragStartDistance = 5;

    private TouchState _touch;
    private Point _touchStart;

    public TouchSlider()
    {
        AddHandler(PointerPressedEvent, OnTouched, RoutingStrategies.Tunnel);
        AddHandler(PointerMovedEvent, OnTouchMoved, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, OnTouchEnded, RoutingStrategies.Tunnel);
    }

    private enum TouchState
    {
        None,
        Undecided,
        Dragging,
    }

    protected override Type StyleKeyOverride => typeof(Slider);

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _touch = TouchState.None;
    }

    private void OnTouched(object? sender, PointerPressedEventArgs e)
    {
        if (e.Pointer.Type == PointerType.Mouse)
            return;

        _touch = TouchState.Undecided;
        _touchStart = e.GetPosition(this);
        e.Handled = true;
    }

    private void OnTouchMoved(object? sender, PointerEventArgs e)
    {
        if (_touch == TouchState.Undecided)
        {
            var distance = e.GetPosition(this) - _touchStart;
            if (Math.Abs(distance.X) >= DragStartDistance)
            {
                _touch = TouchState.Dragging;
                e.PreventGestureRecognition();
            }
            else if (Math.Abs(distance.Y) >= DragStartDistance)
            {
                _touch = TouchState.None;
            }
        }

        if (_touch == TouchState.Dragging)
            MoveTo(e);
    }

    private void OnTouchEnded(object? sender, PointerReleasedEventArgs e)
    {
        if (_touch == TouchState.Undecided)
            MoveTo(e);
        _touch = TouchState.None;
    }

    private void MoveTo(PointerEventArgs e)
    {
        if (Track is not { Thumb: { } thumb } track)
            return;

        Focus(NavigationMethod.Pointer);
        var share = (e.GetPosition(track).X - (thumb.Bounds.Width / 2)) / (track.Bounds.Width - thumb.Bounds.Width);
        SetCurrentValue(ValueProperty, Minimum + (Math.Clamp(share, 0, 1) * (Maximum - Minimum)));
    }
}
