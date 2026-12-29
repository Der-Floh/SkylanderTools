using System.Diagnostics;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Common.Portal;

/// <inheritdoc cref="IPortalConnectionService"/>
public sealed class PortalConnectionService : IPortalConnectionService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    // Long enough for a write to get its turn between two figures.
    private static readonly TimeSpan ReadingInterval = TimeSpan.FromMilliseconds(20);

    private static readonly PortalFiguresChangedEventArgs Empty = new([], []);

    private readonly IPortalProtocolClient _protocol;
    private readonly SemaphoreSlim _deviceLock = new(1, 1);
    private readonly ILogger<PortalConnectionService>? _logger;
    private readonly List<TrackedFigure> _figures = [];
    private readonly List<UnreadPortalFigure> _unread = [];
    private CancellationTokenSource? _polling;
    private PortalFiguresChangedEventArgs _lastReportedFigures = Empty;
    private bool? _lastReportedConnected;

    // Written on the poll thread, read from the UI thread - volatile for cross-thread visibility.
    private volatile bool _isConnected;

    /// <inheritdoc/>
    public bool IsConnected => _isConnected;

    /// <inheritdoc/>
    public bool IsSupported { get; }

    /// <inheritdoc/>
    public event EventHandler<bool>? ConnectionChanged;

    /// <inheritdoc/>
    public event EventHandler<PortalFiguresChangedEventArgs>? FiguresChanged;

    /// <summary>Creates a service that tries each registered transport (driver) in order to reach the device.</summary>
    public PortalConnectionService(IEnumerable<IPortalDeviceTransport> transports, ILogger<PortalConnectionService>? logger = null)
        : this([.. transports], logger) { }

    private PortalConnectionService(IReadOnlyList<IPortalDeviceTransport> transports, ILogger<PortalConnectionService>? logger)
        : this(new PortalProtocolClient(new PortalDeviceTransportSelector(transports)), logger, transports.Count > 0) { }

    internal PortalConnectionService(IPortalProtocolClient protocol, ILogger<PortalConnectionService>? logger = null, bool isSupported = true)
    {
        _protocol = protocol;
        _logger = logger;
        IsSupported = isSupported;
    }

    /// <inheritdoc/>
    public void Start()
    {
        if (_polling is not null)
            return;

        _polling = new CancellationTokenSource();
        var token = _polling.Token;
        _ = Task.Run(() => PollLoopAsync(token));
    }

    /// <inheritdoc/>
    public async Task StopAsync()
    {
        using var polling = _polling;
        _polling = null;
        polling?.Cancel();

        // Holding the lock means no poll or write is running, so a write is never cut off.
        await _deviceLock.WaitAsync().ConfigureAwait(false);
        try
        {
            _protocol.Disconnect();
            ResetState();
        }
        finally
        {
            _deviceLock.Release();
        }
    }

    private void ResetState()
    {
        _figures.Clear();
        _unread.Clear();
        _lastReportedFigures = Empty;
        _lastReportedConnected = null;
        _isConnected = false;
    }

    private async Task PollLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var isReading = false;
            try
            {
                isReading = PollOnce(ct);
            }
            catch (Exception ex)
            {
                // An unexpected failure (e.g. a throwing event subscriber) must not kill the loop.
                _logger?.LogError(ex, "Unexpected error during portal poll; continuing.");
            }

            try
            {
                await Task.Delay(isReading ? ReadingInterval : PollInterval, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>Runs a single poll tick: (re)connects if needed, reads portal status, and raises
    /// figure/connection events. Internal so tests can drive one tick without the timer loop.</summary>
    /// <returns>Whether there are figures left to read.</returns>
    internal bool PollOnce(CancellationToken ct = default)
    {
        if (!_deviceLock.Wait(0))
            return false; // a write is in progress this tick - skip, the next tick will retry

        try
        {
            if (ct.IsCancellationRequested)
                return false; // stopped while this tick was starting - don't open the device again

            return EnsureConnected() && UpdateFigures();
        }
        catch (PortalIOException ex)
        {
            _logger?.LogWarning(ex, "Portal poll failed; will retry.");
            HandleLostConnection();
            return false;
        }
        finally
        {
            _deviceLock.Release();
        }
    }

    private bool EnsureConnected()
    {
        if (_protocol.IsOpen)
            return true;

        if (!_protocol.Connect())
        {
            HandleLostConnection();
            return false;
        }

        DistrustFigures();
        SetConnected(true);
        return true;
    }

    // Without a connection, the shown figures are no longer trustworthy - clear them like a normal removal.
    private void HandleLostConnection()
    {
        _figures.Clear();
        _unread.Clear();
        ReportFigures();
        SetConnected(false);
    }

    private void DistrustFigures()
    {
        foreach (var figure in _figures)
            figure.MayBeReplaced = true;
    }

    /// <returns>Whether there are figures left to read.</returns>
    private bool UpdateFigures()
    {
        var status = _protocol.PollStatus();
        if (status.State == PortalState.Asleep)
            _protocol.SendWakeHandshake();
        if (status.State != PortalState.Normal)
            return false; // asleep, leftover command replies or a read timeout - skip this tick, not a disconnect

        _figures.RemoveAll(figure => !status.Presence.IsPresent(figure.Slot));
        FindUnreadFigures(status.Presence);
        ReportFigures();

        // Reading a figure takes more than a second. With one figure per tick, a write never has to wait for all of them, and the first one
        // is shown while the others are read.
        if (_unread.Where(figure => figure.Header is not null).ToList().Exists(TryReadFigure))
            ReportFigures();
        return _unread.Count > 0;
    }

    // The headers of all new figures come first. They only take a moment and already tell which figures stand on the portal.
    private void FindUnreadFigures(PortalPresence presence)
    {
        var known = _unread.Where(figure => figure.Header is not null && !presence.IsJustAdded(figure.Slot)).ToDictionary(figure => figure.Slot);
        var unread = presence.Slots.Where(slot => IsNew(slot, presence))
            .Select(slot => known.GetValueOrDefault(slot) ?? new UnreadPortalFigure(slot, _protocol.ReadHeader(slot))).ToList();

        // Figures that were put down together become ready together, so if one of them wasn't ready before the others, it is now.
        if (unread.Exists(figure => figure.Header is not null))
            unread = [.. unread.Select(figure => figure.Header is null ? figure with { Header = _protocol.ReadHeader(figure.Slot) } : figure)];

        _unread.Clear();
        _unread.AddRange(unread);
    }

    // A figure that is swapped between two polls never looks absent, but the new one is marked as just added.
    private bool IsNew(int slot, PortalPresence presence)
    {
        if (_figures.Find(figure => figure.Slot == slot) is not { } known)
            return true;

        known.MayBeReplaced |= presence.IsJustAdded(slot);
        if (!known.MayBeReplaced || _protocol.ReadIdentity(slot) is not { } identity)
            return false;

        known.MayBeReplaced = !identity.SequenceEqual(known.Identity);
        return known.MayBeReplaced;
    }

    private bool TryReadFigure(UnreadPortalFigure figure)
    {
        _unread.Remove(figure);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var dump = _protocol.ReadDump(figure.Slot, figure.Header!);
            _logger?.LogInformation("Figure on slot {Slot} read in {Elapsed}ms.", figure.Slot, stopwatch.ElapsedMilliseconds);
            _figures.RemoveAll(known => known.Slot == figure.Slot);
            _figures.Add(new TrackedFigure(new PortalFigure(figure.Slot, dump)));
            return true;
        }
        catch (PortalIOException ex)
        {
            // Expected while a figure is moved or swapped - Debug, not Warning. The header may be that of another figure now.
            _logger?.LogDebug(ex, "Figure on slot {Slot} can't be read right now; retrying next tick.", figure.Slot);
            _unread.Add(figure with { Header = null });
            return false;
        }
    }

    private void ReportFigures()
    {
        var report = new PortalFiguresChangedEventArgs([.. _figures.Select(tracked => tracked.Figure)], [.. _unread]);
        if (report.Figures.SequenceEqual(_lastReportedFigures.Figures) && report.Unread.SequenceEqual(_lastReportedFigures.Unread))
            return;

        _lastReportedFigures = report;
        FiguresChanged?.Invoke(this, report);
    }

    /// <inheritdoc/>
    public async Task<PortalWriteResult> WriteFigureAsync(PortalFigure figure, byte[] dump, PortalWriteTiming? timing = null, CancellationToken cancellationToken = default)
    {
        await _deviceLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Only the poll thread changes the figures, and it needs the same lock, so the figure can't be
            // swapped out between this check and the write.
            if (!_figures.Exists(tracked => tracked.Figure == figure))
                return new PortalWriteResult(false, "The figure is no longer on the portal.");

            // The write also consumes the portal's marks for just added figures.
            DistrustFigures();
            var result = await Task.Run(() => _protocol.WriteDump(figure.Slot, dump, timing), cancellationToken).ConfigureAwait(false);
            _logger?.LogInformation(
                "Portal write succeeded in {Elapsed}ms ({Written} blocks written, {Rewritten} rewritten).",
                result.ElapsedMilliseconds, result.BlocksWritten, result.BlocksRewritten);
            return result;
        }
        catch (PortalIOException ex)
        {
            _logger?.LogWarning(ex, "Portal write failed.");
            return new PortalWriteResult(false, ex.Message);
        }
        finally
        {
            _deviceLock.Release();
        }
    }

    private void SetConnected(bool value)
    {
        // Compared against the last REPORTED value, not IsConnected's default, so the very first
        // "not connected" result still fires instead of looking like "no change".
        if (_lastReportedConnected == value)
            return;

        _lastReportedConnected = value;
        _isConnected = value;
        ConnectionChanged?.Invoke(this, value);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        StopAsync().GetAwaiter().GetResult();
        _protocol.Dispose();
    }

    /// <summary>A figure on the portal, as long as it stays there.</summary>
    private sealed class TrackedFigure(PortalFigure figure)
    {
        public PortalFigure Figure => figure;

        public int Slot => figure.Slot;

        public byte[] Identity { get; } = [.. figure.Dump.Take(MifareBlocks.Size)];

        /// <summary>Whether another figure could have taken the slot since the last check.</summary>
        public bool MayBeReplaced { get; set; }
    }
}
