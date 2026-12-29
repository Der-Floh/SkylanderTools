using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Common.Portal;

/// <inheritdoc cref="IPortalConnectionService"/>
public sealed class PortalConnectionService : IPortalConnectionService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    private static readonly PortalFiguresChangedEventArgs Empty = new([], IsReading: false);

    private readonly IPortalProtocolClient _protocol;
    private readonly SemaphoreSlim _deviceLock = new(1, 1);
    private readonly ILogger<PortalConnectionService>? _logger;
    private readonly List<TrackedFigure> _figures = [];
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
        _lastReportedFigures = Empty;
        _lastReportedConnected = null;
        _isConnected = false;
    }

    private async Task PollLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                PollOnce(ct);
            }
            catch (Exception ex)
            {
                // An unexpected failure (e.g. a throwing event subscriber) must not kill the loop.
                _logger?.LogError(ex, "Unexpected error during portal poll; continuing.");
            }

            try
            {
                await Task.Delay(PollInterval, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>Runs a single poll tick: (re)connects if needed, reads portal status, and raises
    /// figure/connection events. Internal so tests can drive one tick without the timer loop.</summary>
    internal void PollOnce(CancellationToken ct = default)
    {
        if (!_deviceLock.Wait(0))
            return; // a write is in progress this tick - skip, the next tick will retry

        try
        {
            if (ct.IsCancellationRequested)
                return; // stopped while this tick was starting - don't open the device again

            if (EnsureConnected())
                UpdateFigures();
        }
        catch (PortalIOException ex)
        {
            _logger?.LogWarning(ex, "Portal poll failed; will retry.");
            HandleLostConnection();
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
        ReportFigures(isReading: false);
        SetConnected(false);
    }

    private void DistrustFigures()
    {
        foreach (var figure in _figures)
            figure.MayBeReplaced = true;
    }

    private void UpdateFigures()
    {
        var status = _protocol.PollStatus();
        if (status.State == PortalState.Asleep)
            _protocol.SendWakeHandshake();
        if (status.State != PortalState.Normal)
            return; // asleep, leftover command replies or a read timeout - skip this tick, not a disconnect

        _figures.RemoveAll(figure => !status.Presence.IsPresent(figure.Slot));
        var newSlots = status.Presence.Slots.Where(slot => IsNew(slot, status.Presence)).ToList();

        // Reading a figure takes about a second. With one figure per tick, a write never has to wait for all of them, and the first one
        // is shown while the others are read.
        if (newSlots.Select(TryReadFigure).FirstOrDefault(figure => figure is not null) is { } figure)
        {
            _figures.RemoveAll(known => known.Slot == figure.Slot);
            _figures.Add(figure);
            newSlots.Remove(figure.Slot);
        }
        ReportFigures(isReading: newSlots.Count > 0);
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

    private TrackedFigure? TryReadFigure(int slot)
    {
        try
        {
            return new TrackedFigure(new PortalFigure(slot, _protocol.ReadFullDump(slot)));
        }
        catch (PortalIOException)
        {
            // Expected for ~1-2s after placement while the NFC read settles - Debug, not Warning.
            _logger?.LogDebug("Figure on slot {Slot} detected but not ready to read yet; retrying next tick.", slot);
            return null;
        }
    }

    private void ReportFigures(bool isReading)
    {
        var report = new PortalFiguresChangedEventArgs([.. _figures.Select(tracked => tracked.Figure)], isReading);
        if (report.IsReading == _lastReportedFigures.IsReading && report.Figures.SequenceEqual(_lastReportedFigures.Figures))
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
