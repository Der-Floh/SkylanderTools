using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>A whole number from zero to a known maximum: a slider to drag, and the number itself as a field to type an exact one.
/// A value above the maximum is shown as it is and stays untouched until the user changes it.</summary>
[TemplatePart(SliderPart, typeof(Slider), IsRequired = true)]
[TemplatePart(InputPart, typeof(TextBox), IsRequired = true)]
public sealed class NumberSlider : TemplatedControl
{
    public static readonly StyledProperty<string?> LabelProperty = AvaloniaProperty.Register<NumberSlider, string?>(nameof(Label));

    public static readonly StyledProperty<double> ValueProperty = AvaloniaProperty.Register<NumberSlider, double>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<double> MaximumProperty = AvaloniaProperty.Register<NumberSlider, double>(nameof(Maximum), DefaultMaximum);

    public static readonly StyledProperty<IReadOnlyList<double>?> MarksProperty = AvaloniaProperty.Register<NumberSlider, IReadOnlyList<double>?>(nameof(Marks));

    public static readonly DirectProperty<NumberSlider, string> MaximumTextProperty =
        AvaloniaProperty.RegisterDirect<NumberSlider, string>(nameof(MaximumText), control => control.MaximumText);

    private const string SliderPart = "PART_Slider";
    private const string InputPart = "PART_Input";
    private const double DefaultMaximum = 100;
    private const double PageShare = 0.1;

    private SliderScale _scale = new([0, DefaultMaximum]);
    private Slider? _slider;
    private TextBox? _input;
    private bool _isShowingValue;
    private bool _isTyping;
    private bool _isInputEntered;

    public NumberSlider()
    {
        AddHandler(RangeBase.ValueChangedEvent, OnSliderMoved);
        AddHandler(TextBox.TextChangedEvent, OnInputChanged);
        AddHandler(TextInputEvent, OnTextTyped, RoutingStrategies.Tunnel);
        AddHandler(KeyDownEvent, OnKeyPressed, RoutingStrategies.Tunnel);
        AddHandler(PointerReleasedEvent, OnClicked, handledEventsToo: true);
    }

    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>Values from zero to the maximum that are evenly spread over the slider, such as the start of every level. Without
    /// them, all numbers are.</summary>
    public IReadOnlyList<double>? Marks
    {
        get => GetValue(MarksProperty);
        set => SetValue(MarksProperty, value);
    }

    public string MaximumText
    {
        get;
        private set => SetAndRaise(MaximumTextProperty, ref field, value);
    } = Format(DefaultMaximum);

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _slider = e.NameScope.Get<Slider>(SliderPart);
        _input = e.NameScope.Get<TextBox>(InputPart);
        ShowOnSlider();
        ShowInInput();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty)
        {
            ShowOnSlider();
            if (!_isTyping)
                ShowInInput();
        }
        else if (change.Property == MaximumProperty || change.Property == MarksProperty)
        {
            _scale = new SliderScale(Marks ?? [0, Maximum]);
            MaximumText = Format(_scale.Maximum);
            ShowOnSlider();
        }
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        _isInputEntered = e.Source == _input && e.NavigationMethod == NavigationMethod.Pointer;
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        if (e.Source != _input)
            return;

        ReadInput();
        ShowInInput();
    }

    // Moving the slider without reaching the next number puts its handle back.
    private void OnSliderMoved(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (_isShowingValue)
            return;

        Change(_scale.GetValue(e.NewValue));
        ShowOnSlider();
    }

    private void OnKeyPressed(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.None)
            return;

        if (e.Source == _slider && (e.KeyDeviceType == KeyDeviceType.Gamepad ? GetNextStop(e.Key) : GetSteppedValue(e.Key)) is { } value)
        {
            Change(value);
            e.Handled = true;
        }
        else if (e.Source == _input && e.Key == Key.Enter)
        {
            _slider?.Focus();
            e.Handled = true;
        }
    }

    private double? GetSteppedValue(Key key)
    {
        var page = _scale.Length > 1 ? 1 : PageShare;
        return key switch
        {
            Key.Left or Key.Down => Value - 1,
            Key.Right or Key.Up => Value + 1,
            Key.PageDown => _scale.GetValue(_scale.GetPosition(Value) - page),
            Key.PageUp => _scale.GetValue(_scale.GetPosition(Value) + page),
            Key.Home => _scale.Minimum,
            Key.End => _scale.Maximum,
            _ => null,
        };
    }

    // A gamepad has no keys for larger steps, and leaves the slider with the others.
    private double? GetNextStop(Key key) => key switch
    {
        Key.Left => _scale.GetStopBelow(Value),
        Key.Right => _scale.GetStopAbove(Value),
        _ => null,
    };

    private void OnTextTyped(object? sender, TextInputEventArgs e) => e.Text = GetDigits(e.Text);

    private void OnInputChanged(object? sender, TextChangedEventArgs e) => ReadInput();

    // The first click selects the whole number, so that typing replaces it.
    private void OnClicked(object? sender, PointerReleasedEventArgs e)
    {
        if (_isInputEntered)
            _input?.SelectAll();
        _isInputEntered = false;
    }

    private void ReadInput()
    {
        if (_input is null || _input.Text == Format(Value) || Parse(_input.Text) is not { } value)
            return;

        _isTyping = true;
        Change(value);
        _isTyping = false;
    }

    private void Change(double value) => SetCurrentValue(ValueProperty, Math.Clamp(value, _scale.Minimum, _scale.Maximum));

    private void ShowOnSlider()
    {
        if (_slider is null)
            return;

        _isShowingValue = true;
        _slider.Maximum = _scale.Length;
        _slider.Value = _scale.GetPosition(Value);
        _isShowingValue = false;
    }

    private void ShowInInput()
    {
        if (_input is not null)
            _input.Text = Format(Value);
    }

    private static string Format(double value) => value.ToString("N0", CultureInfo.InvariantCulture);

    // Every country has its own separators, and a pasted number can have any of them.
    private static string GetDigits(string? text) => string.Concat((text ?? string.Empty).Where(char.IsAsciiDigit));

    private static double? Parse(string? text)
        => double.TryParse(GetDigits(text), NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
}
