using SkylanderTools.Common.Portal.Protocol;

namespace SkylanderTools.Common.Portal.Test.Unit.Fakes;

internal sealed class FakePortalProtocolClient : IPortalProtocolClient
{
    private readonly Queue<PortalStatus> _statuses = new();
    private readonly Queue<byte[]> _dumps = new();

    public bool ConnectSucceeds { get; init; } = true;
    public bool IsOpen { get; private set; }
    public List<string> Calls { get; } = [];

    /// <summary>Number of leading <see cref="ReadFullDump"/> calls that throw before one succeeds,
    /// simulating a figure whose NFC read hasn't settled right after placement.</summary>
    public int ReadFullDumpFailuresBeforeSuccess { get; set; }

    /// <summary>When set, the next <see cref="PollStatus"/> call throws this instead of returning a
    /// status, simulating a genuine I/O failure (e.g. the device being physically unplugged).</summary>
    public PortalIOException? PollStatusThrows { get; set; }

    /// <summary>When set, <see cref="TryWriteFullDump"/> throws this instead of returning a result.</summary>
    public PortalIOException? TryWriteFullDumpThrows { get; set; }

    /// <summary>Overrides <see cref="TryWriteFullDump"/>'s default always-succeeds result.</summary>
    public PortalWriteResult? TryWriteFullDumpResult { get; set; }

    public void EnqueueStatus(PortalStatus status) => _statuses.Enqueue(status);

    public void EnqueueDump(byte[] dump) => _dumps.Enqueue(dump);

    public bool Connect()
    {
        Calls.Add(nameof(Connect));
        IsOpen = ConnectSucceeds;
        return ConnectSucceeds;
    }

    public void Disconnect()
    {
        Calls.Add(nameof(Disconnect));
        IsOpen = false;
    }

    public void SendWakeHandshake() => Calls.Add(nameof(SendWakeHandshake));

    public PortalStatus PollStatus()
    {
        Calls.Add(nameof(PollStatus));
        if (PollStatusThrows is { } ex)
        {
            PollStatusThrows = null;
            throw ex;
        }
        return _statuses.Count > 0 ? _statuses.Dequeue() : new PortalStatus(PortalState.Unknown, 0);
    }

    public byte[] ReadFullDump(int slotZeroBased)
    {
        Calls.Add(nameof(ReadFullDump));
        if (ReadFullDumpFailuresBeforeSuccess > 0)
        {
            ReadFullDumpFailuresBeforeSuccess--;
            throw new PortalIOException("Simulated: figure not ready to read yet.");
        }
        return _dumps.Count > 0 ? _dumps.Dequeue() : new byte[1024];
    }

    public PortalWriteResult TryWriteFullDump(int slotZeroBased, byte[] desiredDump, PortalWriteTiming? timingOverride = null)
    {
        Calls.Add(nameof(TryWriteFullDump));
        if (TryWriteFullDumpThrows is { } ex)
            throw ex;
        return TryWriteFullDumpResult ?? new PortalWriteResult(true, null);
    }

    public void SetColor(byte r, byte g, byte b) => Calls.Add(nameof(SetColor));

    public void Dispose() => Calls.Add(nameof(Dispose));
}
