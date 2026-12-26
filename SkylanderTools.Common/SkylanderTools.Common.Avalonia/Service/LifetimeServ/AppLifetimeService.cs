using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace SkylanderTools.Common.Avalonia.Service.LifetimeServ;

public sealed class AppLifetimeService : IAppLifetimeService
{
    public void Close() => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.TryShutdown();
}
