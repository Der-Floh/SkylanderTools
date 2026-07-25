using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;

using SkylanderTools.Editor.Gui.CrossPlatform;

internal sealed partial class Program
{
    // No USB transports are registered: portal access and local-file saving are desktop-only, so in
    // the browser the editor UI runs but those hardware/filesystem features are inert.
    private static Task Main(string[] args) => BuildAvaloniaApp()
        .StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp()
        => AppBootstrap.Configure();
}
