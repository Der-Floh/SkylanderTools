using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class AppBarTests
{
    [AvaloniaTheory]
    [InlineData(true, 60)]
    [InlineData(false, -1)]
    public void TitleBar_TakesTheHeightOfTheBarWhereTheAppDrawsIt(bool isDrawnByTheApp, double expected)
    {
        var window = CreateWindow();
        window.ExtendClientAreaToDecorationsHint = isDrawnByTheApp;

        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(expected, window.ExtendClientAreaTitleBarHeightHint);
        window.Close();
    }

    [AvaloniaFact]
    public void TitleBar_DoesNotGrowInAWindowThatPushesItsContentDown()
    {
        var window = CreateWindow();
        window.ExtendClientAreaToDecorationsHint = true;
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == Window.ExtendClientAreaTitleBarHeightHintProperty)
                window.Padding = new Thickness(0, window.ExtendClientAreaTitleBarHeightHint, 0, 0);
        };

        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(60, window.ExtendClientAreaTitleBarHeightHint);
        window.Close();
    }

    private static Window CreateWindow()
    {
        var bar = new AppBar { Height = 60 };
        DockPanel.SetDock(bar, Dock.Top);
        return new Window { Width = 800, Height = 600, Content = new DockPanel { Children = { bar, new Border() } } };
    }
}
