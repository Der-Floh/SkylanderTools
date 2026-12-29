using SkylanderTools.Common.Portal;
using SkylanderTools.Common.Portal.Protocol;

namespace SkylanderTools.Editor.Tests.Fakes;

/// <summary>A portal whose figures are placed by the test.</summary>
internal sealed class FakePortalConnectionService : IPortalConnectionService
{
    public event EventHandler<bool>? ConnectionChanged;

    private readonly List<PortalFigure> _figures = [];

    public event EventHandler<PortalFiguresChangedEventArgs>? FiguresChanged;

    public bool IsConnected => IsStarted;

    public bool IsSupported => true;

    public bool IsStarted { get; private set; }

    /// <summary>What was written, by the slot of the figure.</summary>
    public Dictionary<int, byte[]> Written { get; } = [];

    public PortalWriteResult WriteResult { get; set; } = new(true, null);

    public void Start() => IsStarted = true;

    public Task StopAsync()
    {
        IsStarted = false;
        return Task.CompletedTask;
    }

    public Task<PortalWriteResult> WriteFigureAsync(PortalFigure figure, byte[] dump, PortalWriteTiming? timing = null, CancellationToken cancellationToken = default)
    {
        Written[figure.Slot] = dump;
        return Task.FromResult(WriteResult);
    }

    public void Connect(bool isConnected) => ConnectionChanged?.Invoke(this, isConnected);

    /// <summary>Puts a figure on the next slot.</summary>
    /// <param name="dump">The content of the figure.</param>
    /// <param name="isReading">Whether there is another figure that can't be read yet.</param>
    public void Put(byte[] dump, bool isReading = false)
    {
        _figures.Add(new PortalFigure(_figures.Select(figure => figure.Slot + 1).DefaultIfEmpty().Max(), dump));
        Report(isReading);
    }

    /// <summary>Takes figures off, by their slots.</summary>
    public void TakeOff(params int[] slots)
    {
        _figures.RemoveAll(figure => slots.Contains(figure.Slot));
        Report(isReading: false);
    }

    private void Report(bool isReading) => FiguresChanged?.Invoke(this, new PortalFiguresChangedEventArgs([.. _figures], isReading));

    public void Dispose() { }
}
