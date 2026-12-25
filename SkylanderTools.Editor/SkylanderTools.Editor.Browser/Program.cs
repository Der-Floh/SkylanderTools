using Avalonia;
using Avalonia.Browser;

namespace SkylanderTools.Editor.Browser;

internal sealed class Program
{
    // No USB drivers are registered: browsers have no access to the portal, so portal mode stays off.
    private static Task Main(string[] args)
        => BuildAvaloniaApp().StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .WithInterFont()
            .LogToTrace();
}
