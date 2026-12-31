using System.Runtime.CompilerServices;
using System.Runtime.InteropServices.JavaScript;

using Avalonia;
using Avalonia.Browser;
using Avalonia.Controls;

using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Extensions;
using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Editor.Browser.Repository;

namespace SkylanderTools.Editor.Browser;

internal static partial class Program
{
    private static App? _app;

    /// <param name="args">The address of the page, which main.js passes on.</param>
    private static Task Main(string[] args)
    {
        // Compiled for the web, this class isn't ready before its first entry was created, which then never looks selected.
        RuntimeHelpers.RunClassConstructor(typeof(ListBoxItem).TypeHandle);

        return AppBuilder.Configure(() => _app = new App(services => AddPlatformServices(services, new Uri(args[0]))))
            .UseSkyDefaults()
            .StartBrowserAppAsync("out");
    }

    [JSExport]
    internal static bool HasUnsavedChanges() => _app?.HasUnsavedChanges == true;

    /// <summary>Called when the page is hidden, since a closed page never gets to the delayed save.</summary>
    [JSExport]
    internal static Task FlushSettingsAsync() => _app?.FlushSettingsAsync() ?? Task.CompletedTask;

    // No USB drivers: browsers have no access to a portal, so portal mode isn't offered.
    private static void AddPlatformServices(IServiceCollection services, Uri page)
    {
        services.AddSingleton<IAppDataStore, LocalStorageAppDataStore>();
        services.AddSingleton<IPictureStore>(new WebPictureStore(new HttpClient { BaseAddress = new Uri(page, "pictures/") }));
    }
}
