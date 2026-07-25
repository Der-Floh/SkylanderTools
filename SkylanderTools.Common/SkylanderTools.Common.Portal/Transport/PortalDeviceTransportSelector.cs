namespace SkylanderTools.Common.Portal.Transport;

/// <summary>
/// Tries each registered <see cref="IPortalDeviceTransport"/> in order and delegates to whichever one
/// opens a device first. Adding a new driver is purely additive: register another
/// <see cref="IPortalDeviceTransport"/> implementation, no change needed here or in any caller.
/// </summary>
internal sealed class PortalDeviceTransportSelector(IEnumerable<IPortalDeviceTransport> candidates) : IPortalDeviceTransport
{
    private readonly IReadOnlyList<IPortalDeviceTransport> _candidates = [.. candidates];
    private IPortalDeviceTransport? _active;

    public string DriverName => _active?.DriverName ?? "None";

    public bool IsOpen => _active?.IsOpen ?? false;

    public bool TryOpen()
    {
        if (_active is { IsOpen: true })
            return true;

        foreach (var candidate in _candidates)
        {
            if (candidate.TryOpen())
            {
                _active = candidate;
                return true;
            }
        }

        return false;
    }

    public void Close() => _active?.Close();

    public void Write(byte[] report)
    {
        if (_active is not { } active)
            throw new PortalIOException("Cannot write - no portal device transport is open.");

        active.Write(report);
    }

    public bool TryRead(out byte[] report, int timeoutMilliseconds)
    {
        if (_active is not { } active)
            throw new PortalIOException("Cannot read - no portal device transport is open.");

        return active.TryRead(out report, timeoutMilliseconds);
    }

    public void Dispose()
    {
        foreach (var candidate in _candidates)
        {
            candidate.Dispose();
        }

        _active = null;
    }
}
