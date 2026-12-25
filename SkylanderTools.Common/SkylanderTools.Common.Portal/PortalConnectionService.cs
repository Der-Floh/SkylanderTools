using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Portal.Protocol;
using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Common.Portal;

/// <inheritdoc cref="IPortalConnectionService"/>
public sealed class PortalConnectionService : IPortalConnectionService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(250);

    private readonly IPortalProtocolClient _protocol;
    private readonly SemaphoreSlim _deviceLock = new(1, 1);
    private readonly ILogger<PortalConnectionService>? _logger;
    private CancellationTokenSource? _polling;
    private int? _lastSlot;
    private byte[] _lastIdentity = [];
    private bool _mayBeReplaced;
    private bool? _lastReportedConnected;

    // Written on the poll thread, read from the UI thread - volatile for cross-thread visibility.
    private volatile bool _isConnected;
    private volatile bool _isFigurePresent;

    /// <inheritdoc/>
    public bool IsConnected => _isConnected;

    /// <inheritdoc/>
    public bool IsFigurePresent => _isFigurePresent;

    /// <inheritdoc/>
    public bool IsSupported { get; }

    /// <inheritdoc/>
    public event EventHandler<bool>? ConnectionChanged;

    /// <inheritdoc/>
    public event EventHandler<PortalFigureChangedEventArgs>? FigureChanged;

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
        if (_polling is not { } polling)
            return;

        _polling = null;
        polling.Cancel();

        // Holding the lock means no poll or write is running, so a figure is never left half written.
        await _deviceLock.WaitAsync().ConfigureAwait(false);
        try
        {
            _protocol.Disconnect();
            ResetState();
        }
        finally
        {
            _deviceLock.Release();
            polling.Dispose();
        }
    }

    private void ResetState()
    {
        _lastSlot = null;
        _lastReportedConnected = null;
        _isConnected = false;
        _isFigurePresent = false;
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

            if (!_protocol.IsOpen)
            {
                if (!_protocol.Connect())
                {
                    SetConnected(false);
                    return;
                }
                _lastSlot = null; // fresh connection - re-detect whatever is on the portal from scratch
                SetConnected(true);
            }

            var status = _protocol.PollStatus();
            switch (status.State)
            {
                case PortalState.Asleep:
                    _protocol.SendWakeHandshake();
                    return;
                case PortalState.Unknown:
                    // Only leftover command replies or a read timeout - skip this tick, not a disconnect.
                    return;
            }

            var slot = PortalSlotResolver.Resolve(status.PresenceMask);
            if (slot == _lastSlot && !IsReplaced(status))
                return;

            if (slot is null)
            {
                _lastSlot = null;
                _isFigurePresent = false;
                FigureChanged?.Invoke(this, new PortalFigureChangedEventArgs(null));
                return;
            }

            // Commit _lastSlot only after the dump actually reads, so a failed read right after
            // placement gets retried next tick instead of being latched as already handled.
            try
            {
                var dump = _protocol.ReadFullDump(slot.Value);
                _lastSlot = slot;
                _lastIdentity = [.. dump.Take(MifareBlocks.Size)];
                _mayBeReplaced = false;
                _isFigurePresent = true;
                FigureChanged?.Invoke(this, new PortalFigureChangedEventArgs(dump));
            }
            catch (PortalIOException)
            {
                // Expected for ~1-2s after placement while the NFC read settles - Debug, not Warning.
                _logger?.LogDebug("Figure detected but not ready to read yet; retrying next tick.");
            }
        }
        catch (PortalIOException ex)
        {
            _logger?.LogWarning(ex, "Portal poll failed; will retry.");

            // A genuine I/O failure means the shown figure is no longer trustworthy - clear it like
            // a normal removal instead of leaving it displayed.
            if (_lastSlot is not null)
            {
                _lastSlot = null;
                _isFigurePresent = false;
                FigureChanged?.Invoke(this, new PortalFigureChangedEventArgs(null));
            }

            SetConnected(false);
        }
        finally
        {
            _deviceLock.Release();
        }
    }

    // A figure that is swapped between two polls never looks absent, but the new one is marked as just added.
    private bool IsReplaced(PortalStatus status)
    {
        if (_lastSlot is not { } slot)
            return false;

        _mayBeReplaced |= PortalSlotResolver.IsJustAdded(status.PresenceMask, slot);
        if (!_mayBeReplaced || _protocol.ReadIdentity(slot) is not { } identity)
            return false;

        _mayBeReplaced = !identity.SequenceEqual(_lastIdentity);
        return _mayBeReplaced;
    }

    /// <inheritdoc/>
    public async Task<PortalWriteResult> WriteCurrentFigureAsync(byte[] dump, PortalWriteTiming? timing = null, CancellationToken cancellationToken = default)
    {
        await _deviceLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Read _lastSlot inside the lock the poll thread also writes it under, so the figure
            // can't be swapped out between the presence check and the write.
            if (_lastSlot is not { } slot)
                return new PortalWriteResult(false, "No figure is currently present on the portal.");

            var result = await Task.Run(() => _protocol.TryWriteFullDump(slot, dump, timing), cancellationToken).ConfigureAwait(false);
            _logger?.LogInformation(
                "Portal write {Outcome} in {Elapsed}ms ({Passes} verify passes, {Rewritten} blocks rewritten).",
                result.Success ? "succeeded" : "failed", result.ElapsedMilliseconds, result.VerifyPasses, result.BlocksRewritten);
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
}
