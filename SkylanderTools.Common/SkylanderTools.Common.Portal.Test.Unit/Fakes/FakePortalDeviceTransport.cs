using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Common.Portal.Test.Unit.Fakes;

/// <summary>
/// Records every written report and either replays scripted reads (<see cref="EnqueueRead"/>) or, if
/// <see cref="Responder"/> is set, synthesizes a response for each write automatically.
/// </summary>
internal sealed class FakePortalDeviceTransport : IPortalDeviceTransport
{
    private readonly Queue<byte[]> _scriptedReads = new();

    public string DriverName { get; init; } = "Fake";
    public bool OpenSucceeds { get; init; } = true;
    public Func<byte[], byte[]?>? Responder { get; init; }
    public List<byte[]> WrittenReports { get; } = [];

    public bool IsOpen { get; private set; }

    public void EnqueueRead(byte[] report) => _scriptedReads.Enqueue(report);

    public bool TryOpen()
    {
        if (!OpenSucceeds)
            return false;

        IsOpen = true;
        return true;
    }

    public void Close() => IsOpen = false;

    public void Write(byte[] report)
    {
        WrittenReports.Add(report);
        if (Responder?.Invoke(report) is { } response)
            _scriptedReads.Enqueue(response);
    }

    public bool TryRead(out byte[] report, int timeoutMilliseconds)
    {
        if (_scriptedReads.Count == 0)
        {
            report = [];
            return false;
        }

        report = _scriptedReads.Dequeue();
        return true;
    }

    public void Dispose() => Close();
}
