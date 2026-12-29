using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Common.Portal.Tests.Fakes;

/// <summary>A portal that sends one status report after the other, as real ones do, with its replies in between.</summary>
/// <param name="respond">Creates the reply to a command, or null if the portal doesn't reply.</param>
internal sealed class StreamingPortalDeviceTransport(Func<byte[], byte[]?> respond) : IPortalDeviceTransport
{
    private readonly Queue<byte[]> _replies = new();

    public string DriverName => "Streaming";

    public bool IsOpen => true;

    /// <summary>How many reports were read. A real portal sends one every 22 ms.</summary>
    public int ReportCount { get; private set; }

    public bool TryOpen() => true;

    public void Close() { }

    public void Write(byte[] report)
    {
        if (respond(report) is { } reply)
            _replies.Enqueue(reply);
    }

    public bool TryRead(out byte[] report, int timeoutMilliseconds)
    {
        ReportCount++;
        report = _replies.TryDequeue(out var reply) ? reply : [0x00, 0x53, .. new byte[31]];
        return true;
    }

    public void Dispose() { }
}
