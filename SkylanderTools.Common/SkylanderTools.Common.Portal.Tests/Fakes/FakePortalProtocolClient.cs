using System.Collections.Concurrent;

using SkylanderTools.Common.Portal.Protocol;

namespace SkylanderTools.Common.Portal.Tests.Fakes;

internal sealed class FakePortalProtocolClient : IPortalProtocolClient
{
    private readonly Queue<PortalStatus> _statuses = new();
    private readonly ConcurrentQueue<string> _calls = new();

    public bool ConnectSucceeds { get; set; } = true;
    public bool IsOpen { get; private set; }
    public IReadOnlyCollection<string> Calls => _calls;

    /// <summary>The slots that were written to.</summary>
    public List<int> WrittenSlots { get; } = [];

    /// <summary>When set, the next <see cref="PollStatus"/> call throws this instead of returning a
    /// status, simulating a genuine I/O failure (e.g. the device being physically unplugged).</summary>
    public PortalIOException? PollStatusThrows { get; set; }

    /// <summary>When set, <see cref="WriteDump"/> throws this instead of returning a result.</summary>
    public PortalIOException? WriteDumpThrows { get; set; }

    /// <summary>Whether a failing <see cref="WriteDump"/> also closes the device, like an unplugged portal.</summary>
    public bool ClosesOnWriteFailure { get; set; }

    /// <summary>The figures that can be read, by their slot. The others aren't ready yet.</summary>
    public Dictionary<int, byte[]> Figures { get; } = [];

    /// <summary>Runs while <see cref="Connect"/> is in progress.</summary>
    public Action? OnConnect { get; init; }

    /// <summary>Runs while <see cref="WriteDump"/> is in progress.</summary>
    public Action? OnWrite { get; init; }

    /// <summary>Runs while <see cref="ReadDump"/> is in progress.</summary>
    public Action? OnReadDump { get; set; }

    public void EnqueueStatus(PortalStatus status) => _statuses.Enqueue(status);

    public void EnqueuePresence(uint bits) => EnqueueStatus(new PortalStatus(PortalState.Normal, new PortalPresence(bits)));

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
        return _statuses.Count > 0 ? _statuses.Dequeue() : new PortalStatus(PortalState.Unknown, default);
    }

    public byte[]? ReadIdentity(int slotZeroBased) => Figures.TryGetValue(slotZeroBased, out var dump) ? [.. dump.Take(16)] : null;

    public byte[]? ReadHeader(int slotZeroBased) => Figures.TryGetValue(slotZeroBased, out var dump) ? [.. dump.Take(32)] : null;

    public byte[] ReadDump(int slotZeroBased, byte[] header)
    {
        _calls.Enqueue(nameof(ReadDump));
        OnReadDump?.Invoke();
        return Figures.TryGetValue(slotZeroBased, out var dump) && dump.AsSpan(0, 16).SequenceEqual(header.AsSpan(0, 16))
            ? dump
            : throw new PortalIOException("Simulated: the figure can't be read right now or is another one.");
    }

    public PortalWriteResult WriteDump(int slotZeroBased, byte[] dump, PortalWriteTiming? timingOverride = null)
    {
        _calls.Enqueue(nameof(WriteDump));
        WrittenSlots.Add(slotZeroBased);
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
