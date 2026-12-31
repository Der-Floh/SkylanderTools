using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed partial class NumberSliderTests
{
    private readonly Counter _counter = new();

    [AvaloniaTheory]
    [InlineData(3_479_896_956u, "3,479,896,956")]
    [InlineData(1234u, "1,234")]
    public void Showing_NeverChangesTheValue(uint value, string expectedText)
    {
        _counter.Number = value;
        var changes = 0;
        _counter.PropertyChanged += (_, _) => changes++;

        var window = Show(new NumberSlider { Maximum = 1000 });
        GetInput(window).Focus();
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        GetInput(window).Focus();
        window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);

        Assert.Equal(expectedText, GetInput(window).Text);
        Assert.Equal(1, GetSlider(window).Value);
        Assert.Equal(0, changes);
    }

    [AvaloniaFact]
    public void Dragging_GivesWholeNumbersAndPutsTheHandleOnThem()
    {
        var window = Show(new NumberSlider { Maximum = 10 });

        window.MouseDown(GetPointOnSlider(window, 0.31), MouseButton.Left);
        Assert.Equal(3u, _counter.Number);
        Assert.Equal("3", GetInput(window).Text);
        Assert.Equal(0.3, GetSlider(window).Value);

        window.MouseMove(GetPointOnSlider(window, 0.34));
        Assert.Equal(3u, _counter.Number);
        Assert.Equal(0.3, GetSlider(window).Value);

        window.MouseMove(GetPointOnSlider(window, 2));
        window.MouseUp(GetPointOnSlider(window, 2), MouseButton.Left);
        Assert.Equal(10u, _counter.Number);

        window.MouseMove(GetPointOnSlider(window, 0.5));
        Assert.Equal(10u, _counter.Number);
    }

    [AvaloniaFact]
    public void Marks_AreEvenlySpread()
    {
        var window = Show(new NumberSlider { Marks = [0, 1000, 2200, 3800, 6000] });

        Click(window, GetPointOnSlider(window, 0.5));
        Assert.InRange(_counter.Number, 2150u, 2250u);

        _counter.Number = 1600;
        Assert.Equal(1.5, GetSlider(window).Value);
        Assert.Contains(window.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "6,000");
    }

    [AvaloniaFact]
    public void Typing_ChangesTheNumberRightAway()
    {
        var window = Show(new NumberSlider { Maximum = 65000 });
        Click(window, GetCenter(window, GetInput(window)));

        window.KeyTextInput("4x3-2.1");
        Assert.Equal(4321u, _counter.Number);
        Assert.Equal("4321", GetInput(window).Text);

        window.KeyTextInput("99");
        Assert.Equal(65000u, _counter.Number);
        Assert.Equal("432199", GetInput(window).Text);

        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        Assert.Equal(65000u, _counter.Number);
        Assert.Equal("65,000", GetInput(window).Text);
        Assert.False(GetInput(window).IsFocused);
    }

    [AvaloniaFact]
    public void ClickIntoTheNumber_SelectsAllOfIt()
    {
        _counter.Number = 5000;
        var window = Show(new NumberSlider { Maximum = 65000 });
        var center = GetCenter(window, GetInput(window));

        foreach (var number in new[] { 17u, 2300u })
        {
            window.MouseDown(center, MouseButton.Left);
            window.MouseMove(center + new Vector(6, 0));
            window.MouseUp(center + new Vector(6, 0), MouseButton.Left);
            window.KeyTextInput(number.ToString());
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);

            Assert.Equal(number, _counter.Number);
        }
    }

    [AvaloniaFact]
    public void ClearedNumber_IsShownAgainOnceTheFieldIsLeft()
    {
        _counter.Number = 77;
        var window = Show(new NumberSlider { Maximum = 100 });
        Click(window, GetCenter(window, GetInput(window)));

        window.KeyPressQwerty(PhysicalKey.Delete, RawInputModifiers.None);
        Assert.True(string.IsNullOrEmpty(GetInput(window).Text));

        window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
        Assert.Equal("77", GetInput(window).Text);
        Assert.Equal(77u, _counter.Number);
    }

    [AvaloniaFact]
    public void DraggingAfterTyping_ReplacesTheTypedNumber()
    {
        var window = Show(new NumberSlider { Maximum = 100 });
        Click(window, GetCenter(window, GetInput(window)));
        window.KeyTextInput("12");

        Click(window, GetPointOnSlider(window, 0.5));

        Assert.Equal(50u, _counter.Number);
        Assert.Equal("50", GetInput(window).Text);
    }

    [AvaloniaFact]
    public void Keys_MoveTheSlider()
    {
        _counter.Number = 1100;
        var window = Show(new NumberSlider { Marks = [0, 1000, 2000, 3000] });
        GetSlider(window).Focus();

        AssertKey(PhysicalKey.ArrowRight, 1101);
        AssertKey(PhysicalKey.ArrowLeft, 1100);
        AssertKey(PhysicalKey.PageUp, 2100);
        AssertKey(PhysicalKey.PageDown, 1100);
        AssertKey(PhysicalKey.End, 3000);
        AssertKey(PhysicalKey.ArrowUp, 3000);
        AssertKey(PhysicalKey.Home, 0);
        AssertKey(PhysicalKey.ArrowDown, 0);

        void AssertKey(PhysicalKey key, uint expected)
        {
            window.KeyPressQwerty(key, RawInputModifiers.None);
            Assert.Equal(expected, _counter.Number);
        }
    }

    [AvaloniaFact]
    public void AGamepad_GoesFromMarkToMark_AndLeavesTheSliderWithTheOtherKeys()
    {
        _counter.Number = 1100;
        var window = Show(new NumberSlider { Marks = [0, 1000, 2000, 3000] });
        var slider = GetSlider(window);
        slider.Focus();

        Assert.Equal([2000u, 1000u, 0u, 0u, 1000u], new[] { Key.Right, Key.Left, Key.Left, Key.Left, Key.Right }.Select(Press));
        Assert.Same(slider, window.FocusManager?.GetFocusedElement());
        Assert.Equal(1000u, Press(Key.Up));
        Assert.Same(GetInput(window), window.FocusManager?.GetFocusedElement());

        uint Press(Key key)
        {
            slider.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyDeviceType = KeyDeviceType.Gamepad, Source = slider });
            return _counter.Number;
        }
    }

    [AvaloniaFact]
    public void AFinger_CanScrollAcrossTheSlider()
    {
        _counter.Number = 20;
        var scroller = new ScrollViewer();
        var window = Show(new NumberSlider { Maximum = 100, Margin = new Thickness(0, 200, 0, 1000) }, scroller);
        var start = GetPointOnSlider(window, 0.5);

        var finger = window.TouchBegin(start);
        for (var distance = 5; distance <= 100; distance += 5)
            window.TouchMove(finger, start - new Vector(0, distance));
        window.TouchEnd(finger, start - new Vector(0, 100));

        Assert.InRange(scroller.Offset.Y, 50, 1000);
        Assert.Equal(20u, _counter.Number);

        scroller.Offset = default;
        Dispatcher.UIThread.RunJobs();
        finger = window.TouchBegin(start);
        window.TouchMove(finger, start + new Vector(0, 40));
        window.TouchEnd(finger, start + new Vector(0, 40));
        Assert.Equal(20u, _counter.Number);

        window.MouseMove(GetPointOnSlider(window, 0.9));
        Assert.Equal(20u, _counter.Number);
    }

    [AvaloniaFact]
    public void AFinger_MovesTheSliderSidewaysAndWithATap()
    {
        _counter.Number = 20;
        var scroller = new ScrollViewer();
        var window = Show(new NumberSlider { Maximum = 100, Margin = new Thickness(0, 200, 0, 1000) }, scroller);

        var start = GetPointOnSlider(window, 0.5);
        var finger = window.TouchBegin(start);
        window.TouchMove(finger, start + new Vector(3, 0));
        Assert.Equal(20u, _counter.Number);
        window.TouchMove(finger, GetPointOnSlider(window, 0.6));
        Assert.Equal(60u, _counter.Number);
        window.TouchMove(finger, GetPointOnSlider(window, 0.7) + new Vector(0, 80));
        Assert.Equal(70u, _counter.Number);
        window.TouchEnd(finger, GetPointOnSlider(window, 0.7) + new Vector(0, 80));

        finger = window.TouchBegin(GetPointOnSlider(window, 0.3));
        window.TouchEnd(finger, GetPointOnSlider(window, 0.3));

        Assert.Equal(30u, _counter.Number);
        Assert.Equal("30", GetInput(window).Text);
        Assert.Equal(0, scroller.Offset.Y);
    }

    private Window Show(NumberSlider slider, ContentControl? host = null)
    {
        slider.Bind(NumberSlider.ValueProperty, new Binding(nameof(Counter.Number)) { Source = _counter });
        Control content = slider;
        if (host is not null)
        {
            host.Content = slider;
            content = host;
        }

        var window = new Window { Width = 500, Height = 400, Content = content };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    private static TextBox GetInput(Window window) => window.GetVisualDescendants().OfType<TextBox>().Single();

    private static Slider GetSlider(Window window) => window.GetVisualDescendants().OfType<Slider>().Single();

    private static Point GetPointOnSlider(Window window, double share)
    {
        var slider = GetSlider(window);
        var handleWidth = slider.GetVisualDescendants().OfType<Thumb>().Single().Bounds.Width;
        return slider.TranslatePoint(new Point((handleWidth / 2) + (share * (slider.Bounds.Width - handleWidth)), slider.Bounds.Height / 2), window)!.Value;
    }

    private static Point GetCenter(Window window, Visual visual) => visual.TranslatePoint(new Rect(visual.Bounds.Size).Center, window)!.Value;

    private static void Click(Window window, Point point)
    {
        window.MouseDown(point, MouseButton.Left);
        window.MouseUp(point, MouseButton.Left);
    }

    private sealed partial class Counter : ObservableObject
    {
        [ObservableProperty]
        public partial uint Number { get; set; }
    }
}
