namespace SkylanderTools.Common.Portal.Test.Unit.Fakes;

/// <summary>
/// A minimal in-memory stand-in for a real portal's 1024-byte figure storage, driving a
/// <see cref="FakePortalDeviceTransport.Responder"/> so read/write commands round-trip realistically
/// without hand-scripting every 33-byte response.
/// </summary>
internal sealed class SimulatedPortalDevice(int slotZeroBased = 0)
{
    public byte[] Data { get; } = new byte[1024];

    /// <summary>Pages that silently fail to persist a write, to simulate a verify-mismatch failure.</summary>
    public HashSet<int> StuckPages { get; } = [];

    /// <summary>Pages that drop only their first write and persist every write after it, to simulate a
    /// block that needs one rewrite before it takes.</summary>
    public HashSet<int> FailFirstWritePages { get; } = [];

    /// <summary>After how many writes the figure is taken off, or null to leave it on the portal.</summary>
    public int? TakenOffAfterWrites { get; init; }

    private readonly Dictionary<int, int> _writeCounts = [];

    private bool IsTakenOff => _writeCounts.Values.Sum() > TakenOffAfterWrites;

    public byte[]? HandleWrite(byte[] report)
    {
        var command = report[1];
        return command switch
        {
            0x51 => HandleRead(report),
            0x53 => HandleStatus(),
            0x57 => HandleWriteCommand(report),
            _ => null,
        };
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
        if (IsTakenOff)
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

        var dropWrite = IsTakenOff || StuckPages.Contains(page) || (FailFirstWritePages.Contains(page) && priorWrites == 0);
        if (!dropWrite)
            Array.Copy(report, 4, Data, page * 16, 16);

        return null; // the write command itself has no response read - verification is a separate read
    }
}
