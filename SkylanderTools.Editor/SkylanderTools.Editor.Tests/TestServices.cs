using Microsoft.Extensions.DependencyInjection;

using SkylanderTools.Common.Avalonia.DependencyInjection;
using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.AppearanceServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Extensions;
using SkylanderTools.Editor.Service.FigureFileServ;
using SkylanderTools.Editor.Tests.Fakes;

namespace SkylanderTools.Editor.Tests;

/// <summary>The services of the real app, except for those that reach out of the test.</summary>
internal static class TestServices
{
    public static ServiceProvider Create(IFigureFileService files)
        => new ServiceCollection()
            .AddCommonAvaloniaServices()
            .AddEditorServices()
            .AddSingleton(files)
            .AddSingleton<IAppDataStore, MemoryAppDataStore>()
            .AddSingleton<IAppearanceService, FakeAppearanceService>()
            .AddSingleton<INotificationService, FakeNotificationService>()
            .AddSingleton<IPortalConnectionService, FakePortalConnectionService>()
            .AddSingleton<IPictureStore, SinglePixelPictureStore>()
            .BuildServiceProvider();
}
