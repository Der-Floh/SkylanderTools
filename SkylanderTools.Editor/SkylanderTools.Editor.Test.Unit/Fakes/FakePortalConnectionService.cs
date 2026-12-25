using SkylanderTools.Common.Portal;
using SkylanderTools.Common.Portal.Protocol;

namespace SkylanderTools.Editor.Tests.Fakes;

/// <summary>A portal whose figures are placed by the test.</summary>
internal sealed class FakePortalConnectionService : IPortalConnectionService
{
    public event EventHandler<bool>? ConnectionChanged;

    public event EventHandler<PortalFigureChangedEventArgs>? FigureChanged;

    public bool IsConnected => IsStarted;

    public bool IsFigurePresent => Written is not null;

    public bool IsSupported => true;

    public bool IsStarted { get; private set; }

    public byte[]? Written { get; private set; }

    public PortalWriteResult WriteResult { get; set; } = new(true, null);

    public void Start() => IsStarted = true;

    public Task StopAsync()
    {
        IsStarted = false;
        return Task.CompletedTask;
    }

    public Task<PortalWriteResult> WriteCurrentFigureAsync(byte[] dump, PortalWriteTiming? timing = null, CancellationToken cancellationToken = default)
    {
        Written = dump;
        return Task.FromResult(WriteResult);
    }

    public void Connect(bool isConnected) => ConnectionChanged?.Invoke(this, isConnected);

    public void Place(byte[]? dump) => FigureChanged?.Invoke(this, new PortalFigureChangedEventArgs(dump));

    public void Dispose() { }
}
