using System.Collections.Concurrent;

using SkylanderTools.Common.Portal.Protocol;

namespace SkylanderTools.Common.Portal.Tests.Fakes;

internal sealed class FakePortalProtocolClient : IPortalProtocolClient
{
    private readonly Queue<PortalStatus> _statuses = new();
    private readonly Queue<byte[]> _dumps = new();
    private readonly ConcurrentQueue<string> _calls = new();

    public bool ConnectSucceeds { get; set; } = true;
    public bool IsOpen { get; private set; }
    public IReadOnlyCollection<string> Calls => _calls;

    /// <summary>Number of leading <see cref="ReadFullDump"/> calls that throw before one succeeds,
    /// simulating a figure whose NFC read hasn't settled right after placement.</summary>
    public int ReadFullDumpFailuresBeforeSuccess { get; set; }

    /// <summary>When set, the next <see cref="PollStatus"/> call throws this instead of returning a
    /// status, simulating a genuine I/O failure (e.g. the device being physically unplugged).</summary>
    public PortalIOException? PollStatusThrows { get; set; }

    /// <summary>When set, <see cref="WriteDump"/> throws this instead of returning a result.</summary>
    public PortalIOException? WriteDumpThrows { get; set; }

    /// <summary>Whether a failing <see cref="WriteDump"/> also closes the device, like an unplugged portal.</summary>
    public bool ClosesOnWriteFailure { get; init; }

    /// <summary>What <see cref="ReadIdentity"/> returns, or null while the figure can't be read.</summary>
    public byte[]? Identity { get; set; }

    /// <summary>Runs while <see cref="Connect"/> is in progress.</summary>
    public Action? OnConnect { get; init; }

    /// <summary>Runs while <see cref="WriteDump"/> is in progress.</summary>
    public Action? OnWrite { get; init; }

    public void EnqueueStatus(PortalStatus status) => _statuses.Enqueue(status);

    public void EnqueueDump(byte[] dump) => _dumps.Enqueue(dump);

    public bool Connect()
    {
        _calls.Enqueue(nameof(Connect));
        OnConnect?.Invoke();
        IsOpen = ConnectSucceeds;
        return ConnectSucceeds;
    }

    public void Disconnect()
    {
        _calls.Enqueue(nameof(Disconnect));
        IsOpen = false;
    }

    public void SendWakeHandshake() => _calls.Enqueue(nameof(SendWakeHandshake));

    public PortalStatus PollStatus()
    {
        _calls.Enqueue(nameof(PollStatus));
        if (PollStatusThrows is { } ex)
        {
            PollStatusThrows = null;
            throw ex;
        }
        return _statuses.Count > 0 ? _statuses.Dequeue() : new PortalStatus(PortalState.Unknown, 0);
    }

    public byte[]? ReadIdentity(int slotZeroBased) => Identity;

    public byte[] ReadFullDump(int slotZeroBased)
    {
        _calls.Enqueue(nameof(ReadFullDump));
        if (ReadFullDumpFailuresBeforeSuccess > 0)
        {
            ReadFullDumpFailuresBeforeSuccess--;
            throw new PortalIOException("Simulated: figure not ready to read yet.");
        }
        return _dumps.Count > 0 ? _dumps.Dequeue() : new byte[1024];
    }

    public PortalWriteResult WriteDump(int slotZeroBased, byte[] dump, PortalWriteTiming? timingOverride = null)
    {
        _calls.Enqueue(nameof(WriteDump));
        OnWrite?.Invoke();
        if (WriteDumpThrows is { } ex)
        {
            IsOpen = !ClosesOnWriteFailure;
            throw ex;
        }
        return new PortalWriteResult(true, null);
    }

    public void SetColor(byte r, byte g, byte b) => _calls.Enqueue(nameof(SetColor));

    public void Dispose() => _calls.Enqueue(nameof(Dispose));
}
