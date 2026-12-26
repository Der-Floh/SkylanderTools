using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.LifetimeServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Avalonia.Tests.Fakes;

namespace SkylanderTools.Common.Avalonia.Tests;

/// <summary>The services that both apps share, except for those that reach out of the test.</summary>
internal static class TestServices
{
    public static AppInfo App { get; } = new() { Name = "Test App", PackageName = "Test.App", HasElementColors = true };

    public static ServiceProvider Create(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection()
            .AddCommonAvaloniaServices()
            .AddSingleton(App)
            .AddSingleton<IAppDataStore, MemoryAppDataStore>()
            .AddSingleton<IPictureStore, EmptyPictureStore>()
            .AddSingleton<ILauncherService, FakeLauncherService>()
            .AddSingleton<IAppLifetimeService, FakeAppLifetimeService>();
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }
}
