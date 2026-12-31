using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;

using SkylanderTools.Common.Avalonia.Controls;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class TileToolTipTests
{
    private static readonly Point Center = new(200, 100);

    private int _clicks;

    [AvaloniaFact]
    public void ThePointer_ReachesTheNextTileThroughTheToolTip()
    {
        var (upper, lower) = (CreateTile("Fire Shield"), CreateTile("Stun Charge"));
        var window = Show(new StackPanel { Children = { upper, lower } });
        var (onUpper, onLower) = (new Point(Center.X, 50), new Point(Center.X, 150));

        window.MouseMove(onLower);
        Dispatcher.UIThread.RunJobs();
        Assert.True(ToolTip.GetIsOpen(lower));

        window.MouseMove(onUpper);
        window.MouseMove(onUpper + new Point(1, 0));
        Assert.Equal((true, false), (ToolTip.GetIsOpen(upper), ToolTip.GetIsOpen(lower)));
    }

    [AvaloniaFact]
    public async Task AFinger_OpensTheToolTipInsteadOfClickingIfItIsHeld()
    {
        var tile = CreateTile("Fireslam!");
        var window = Show(tile);

        var finger = await Hold(window);
        Assert.True(ToolTip.GetIsOpen(tile));
        window.TouchEnd(finger, Center);
        Assert.Equal((false, 0), (ToolTip.GetIsOpen(tile), _clicks));

        finger = window.TouchBegin(Center);
        window.TouchEnd(finger, Center);
        Assert.Equal((false, 1), (ToolTip.GetIsOpen(tile), _clicks));
    }

    [AvaloniaFact]
    public async Task AFinger_MayTrembleWhileItIsHeld_ButClosesTheToolTipWhenItScrolls()
    {
        var tile = CreateTile("Fireslam!");
        tile.Height = 2000;
        var scroller = new ScrollViewer { Content = tile };
        var window = Show(scroller);

        var finger = await Hold(window);
        window.TouchMove(finger, Center - new Vector(0, 4.5));
        Assert.True(ToolTip.GetIsOpen(tile));

        for (var distance = 10; distance <= 60; distance += 10)
            window.TouchMove(finger, Center - new Vector(0, distance));
        Assert.NotEqual(0, scroller.Offset.Y);
        Assert.False(ToolTip.GetIsOpen(tile));

        window.TouchEnd(finger, Center - new Vector(0, 60));
        Assert.Equal(0, _clicks);
    }

    [AvaloniaFact]
    public void TheToolTip_FollowsTheFocusOfTheKeysOnly()
    {
        var (upper, lower) = (CreateTile("Fire Shield"), CreateTile("Stun Charge"));
        Show(new StackPanel { Children = { upper, lower } });

        upper.Focus(NavigationMethod.Tab);
        Assert.Equal((true, false), (ToolTip.GetIsOpen(upper), ToolTip.GetIsOpen(lower)));
        lower.Focus(NavigationMethod.Directional);
        Assert.Equal((false, true), (ToolTip.GetIsOpen(upper), ToolTip.GetIsOpen(lower)));
        upper.Focus(NavigationMethod.Pointer);
        Assert.Equal((false, false), (ToolTip.GetIsOpen(upper), ToolTip.GetIsOpen(lower)));
    }

    private Button CreateTile(string name)
    {
        var tile = new Button { Content = name, Width = 2 * Center.X, Height = Center.Y };
        tile.Click += (_, _) => _clicks++;
        ToolTip.SetTip(tile, new Border { Width = 300, Height = 80 });
        ToolTip.SetPlacement(tile, PlacementMode.Top);
        ToolTip.SetVerticalOffset(tile, 0);
        ToolTip.SetShowDelay(tile, 0);
        TileToolTip.SetIsEnabled(tile, true);
        return tile;
    }

    private static Window Show(Control content)
    {
        var window = new Window { Width = 2 * Center.X, Height = 2 * Center.Y, Content = content };
        window.Show();
        return window;
    }

    private static async Task<IHeadlessTouchPointer> Hold(Window window)
    {
        var finger = window.TouchBegin(Center);
        await Task.Delay(TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);
        return finger;
    }
}
