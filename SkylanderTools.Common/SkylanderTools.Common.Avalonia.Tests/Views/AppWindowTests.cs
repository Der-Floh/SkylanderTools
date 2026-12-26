using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Views;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Views;

public sealed class AppWindowTests : IDisposable
{
    private static readonly WindowPlacement LastPlacement = new() { X = 40, Y = 50, Width = 900, Height = 700, IsMaximized = false };

    private readonly ServiceProvider _services = TestServices.Create();

    private ISettingsService Settings => _services.GetRequiredService<ISettingsService>();

    public void Dispose() => _services.Dispose();

    [AvaloniaFact]
    public void Window_OpensWhereItWasClosed()
    {
        Settings.Current.Window.Placement = LastPlacement;

        var window = new TestWindow(Settings);

        Assert.Equal(new Size(LastPlacement.Width, LastPlacement.Height), new Size(window.Width, window.Height));
        Assert.Equal(new PixelPoint(LastPlacement.X, LastPlacement.Y), window.Position);
        Assert.Equal(WindowStartupLocation.Manual, window.WindowStartupLocation);
    }

    [AvaloniaFact]
    public void Window_KeepsItsDefaultPlaceWhenItIsNotRemembered()
    {
        Settings.Current.Window.Placement = LastPlacement;
        Settings.Current.Window.RememberPlacement = false;

        var window = new TestWindow(Settings);

        Assert.Equal(TestWindow.DefaultSize, new Size(window.Width, window.Height));
        Assert.Equal(WindowStartupLocation.CenterScreen, window.WindowStartupLocation);
    }

    [AvaloniaTheory]
    [InlineData(null)]
    [InlineData(5000.0)]
    public void Window_IsNeverLargerThanTheScreen(double? lastSize)
    {
        if (lastSize is { } size)
            Settings.Current.Window.Placement = LastPlacement with { Width = size, Height = size };

        var window = new TestWindow(Settings, new Size(5000, 5000));

        var room = window.Screens.Primary!.WorkingArea;
        Assert.Equal(room.Width, window.Width);
        Assert.InRange(window.Height, room.Height - 50, room.Height);
    }

    [AvaloniaFact]
    public void Window_IsRememberedWhenItCloses()
    {
        var window = new TestWindow(Settings);
        window.Show();
        window.Width = 800;
        Dispatcher.UIThread.RunJobs();

        window.Close();

        Assert.Equal(800, Settings.Current.Window.Placement!.Width);
    }

    private sealed class TestWindow : AppWindow
    {
        public static readonly Size DefaultSize = new(1000, 600);

        public TestWindow(ISettingsService settings, Size? defaultSize = null) : base(settings)
        {
            (Width, Height) = defaultSize ?? DefaultSize;
            MinWidth = 300;
            MinHeight = 200;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            RestorePlacement();
        }
    }
}
