using SkylanderTools.Common.Avalonia.Service.LifetimeServ;

namespace SkylanderTools.Common.Avalonia.Tests.Fakes;

internal sealed class FakeAppLifetimeService : IAppLifetimeService
{
    public int CloseCount { get; private set; }

    public void Close() => CloseCount++;
}
