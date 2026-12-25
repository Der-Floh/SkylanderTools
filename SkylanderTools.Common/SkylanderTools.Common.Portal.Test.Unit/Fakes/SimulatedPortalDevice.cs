namespace SkylanderTools.Common.Portal.Test.Unit.Fakes;

/// <summary>
/// A minimal in-memory stand-in for a real portal's 1024-byte figure storage, driving a
/// <see cref="FakePortalDeviceTransport.Responder"/> so read/write commands round-trip realistically
/// without hand-scripting every 33-byte response.
/// </summary>
internal sealed class SimulatedPortalDevice(int slotZeroBased = 0)
{
    // A real portal needs more than a second until it can talk to a new figure.
    private const int CommandsUntilFigureIsReady = 12;

    private readonly Dictionary<int, int> _writeCounts = [];
    private int _reads;
    private int _writes;
    private int _commandsSinceSwap;

    /// <summary>The content of the figure on the portal.</summary>
    public byte[] Data { get; private set; } = new byte[1024];

    /// <summary>Pages that silently fail to persist a write, to simulate a verify-mismatch failure.</summary>
    public HashSet<int> StuckPages { get; } = [];

    /// <summary>Pages that drop only their first write and persist every write after it, to simulate a
    /// block that needs one rewrite before it takes.</summary>
    public HashSet<int> FailFirstWritePages { get; } = [];

    /// <summary>After how many writes the figure is taken off, or null to leave it on the portal.</summary>
    public int? TakenOffAfterWrites { get; init; }

    /// <summary>After how many writes <see cref="NextFigure"/> takes the place of the figure.</summary>
    public int? SwappedAfterWrites { get; init; }

    /// <summary>After how many reads <see cref="NextFigure"/> takes the place of the figure.</summary>
    public int? SwappedAfterReads { get; init; }

    /// <summary>The figure that is put on the portal next.</summary>
    public byte[]? NextFigure { get; init; }

    private bool IsTakenOff => _writes > TakenOffAfterWrites;

    private bool IsSettling => ReferenceEquals(Data, NextFigure) && _commandsSinceSwap <= CommandsUntilFigureIsReady;

    public byte[]? HandleWrite(byte[] report)
    {
        SwapIfDue();
        return report[1] switch
        {
            0x51 => HandleRead(report),
            0x53 => HandleStatus(),
            0x57 => HandleWriteCommand(report),
            _ => null,
        };
    }

    private void SwapIfDue()
    {
        if (ReferenceEquals(Data, NextFigure))
            _commandsSinceSwap++;
        else if (NextFigure is not null && (_writes > SwappedAfterWrites || _reads > SwappedAfterReads))
            Data = NextFigure;
    }

    private byte[] HandleStatus()
    {
        var response = new byte[33];
        response[1] = 0x53;
        response[2] = (byte)(IsTakenOff ? 0 : 1 << (slotZeroBased * 2));
        return response;
    }

    private byte[]? HandleRead(byte[] report)
    {
        _reads++;
        if (IsTakenOff || IsSettling)
            return null;

        var page = report[3];
        var response = new byte[33];
        response[1] = 0x51;
        response[2] = (byte)(slotZeroBased + 0x10); // response always echoes +0x10, regardless of the request's page-0 +0x20 quirk
        response[3] = page;
        Array.Copy(Data, page * 16, response, 4, 16);
        return response;
    }

    private byte[]? HandleWriteCommand(byte[] report)
    {
        int page = report[3];
        var priorWrites = _writeCounts.TryGetValue(page, out var count) ? count : 0;
        _writeCounts[page] = priorWrites + 1;
        _writes++;

        var dropWrite = IsTakenOff || IsSettling || StuckPages.Contains(page) || (FailFirstWritePages.Contains(page) && priorWrites == 0);
        if (!dropWrite)
            Array.Copy(report, 4, Data, page * 16, 16);

        return null; // the write command itself has no response read - verification is a separate read
    }
}
