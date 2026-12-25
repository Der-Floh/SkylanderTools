using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

using SkylanderTools.Common.Avalonia.Accents;
using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Core.Data;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Views;

public sealed class ThemeTests : IDisposable
{
    private readonly AppearanceService _appearance = new();

    public void Dispose()
    {
        _appearance.Apply(new AppearanceSettings());
        TestApp.Theme.IsCompact = false;
    }

    [AvaloniaTheory]
    [InlineData(AppTheme.Light)]
    [InlineData(AppTheme.Dark)]
    public void Theme_IsAppliedAtOnce(AppTheme theme)
    {
        _appearance.Apply(new AppearanceSettings { Theme = theme });

        Assert.Equal(theme == AppTheme.Dark ? ThemeVariant.Dark : ThemeVariant.Light, Application.Current!.ActualThemeVariant);
    }

    [AvaloniaFact]
    public void Density_ChangesTheHeightOfFields()
    {
        var field = new TextBox();
        var window = new Window { Content = new StackPanel { Children = { field } } };
        window.Show();
        _appearance.Apply(new AppearanceSettings { Density = UiDensity.Roomy });
        Dispatcher.UIThread.RunJobs();
        var roomy = field.Bounds.Height;

        _appearance.Apply(new AppearanceSettings { Density = UiDensity.Compact });
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(40, field.Bounds.Height);
        Assert.True(roomy > 40);
        window.Close();
    }

    [AvaloniaFact]
    public void EveryElement_HasColoursOfItsOwn()
    {
        _appearance.Apply(new AppearanceSettings { Colors = AppColors.Element });
        var own = GetPrimaryColor();

        var colors = Enum.GetValues<SkylanderElement>().ToDictionary(element => element, element =>
        {
            _appearance.SetElement(element);
            return GetPrimaryColor();
        });

        Assert.Equal(colors.Count, colors.Values.Append(own).Distinct().Count() - 1);
        _appearance.SetElement(null);
        Assert.Equal(own, GetPrimaryColor());
    }

    [AvaloniaFact]
    public void ElementColours_AreOnlyTakenIfTheUserWantsThem()
    {
        _appearance.Apply(new AppearanceSettings { Colors = AppColors.Teal });
        var teal = GetPrimaryColor();

        _appearance.SetElement(SkylanderElement.Fire);

        Assert.Equal(teal, GetPrimaryColor());
    }

    [AvaloniaTheory]
    [InlineData("")]
    [InlineData("tonal")]
    [InlineData("outlined")]
    [InlineData("text")]
    public void DisabledButtons_StayReadable(string style)
    {
        var button = new Button { Content = "Save", IsEnabled = false };
        if (style.Length > 0)
            button.Classes.Add(style);
        var window = new Window { Content = button };
        window.Show();

        var label = button.GetVisualDescendants().OfType<ContentPresenter>().First();
        var opacity = label.GetSelfAndVisualAncestors().TakeWhile(visual => visual != button).Aggregate(1.0, (product, visual) => product * visual.Opacity);

        Assert.InRange(opacity, 0.3, 1);
        window.Close();
    }

    [AvaloniaFact]
    public void FieldLabel_IsNotCutOff()
    {
        var field = new LabeledField { Label = "Gold", Content = new TextBox() };
        var window = new Window { Content = new UserControl { Content = field, Margin = new Thickness(20) }, Width = 200, Height = 100 };
        window.Show();

        var label = field.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "PART_Label");
        Assert.All(label.GetVisualAncestors().TakeWhile(visual => visual != window).OfType<Control>().Where(control => control.ClipToBounds),
            control => Assert.True(new Rect(control.Bounds.Size).Contains(control.TransformToVisual(label)!.Value.Invert().Transform(new Point(0, 1)))));
        window.Close();
    }

    private static Color GetPrimaryColor()
        => Application.Current!.TryGetResource("Md3PrimaryBrush", ThemeVariant.Light, out var brush) && brush is ISolidColorBrush solid
            ? solid.Color
            : throw new InvalidOperationException("The theme has no primary colour.");
}
