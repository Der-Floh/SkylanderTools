using SkylanderTools.Common.Portal.Protocol;

namespace SkylanderTools.Common.Portal;

/// <summary>
/// Live connection to a physical Portal of Power. Deals purely in raw 1024-byte figure dumps - the
/// caller is responsible for interpreting/producing those bytes (e.g. via ISkyFileSerializer).
/// </summary>
public interface IPortalConnectionService : IDisposable
{
    /// <summary>Whether the HID device is currently open and the wake handshake has completed.</summary>
    bool IsConnected { get; }

    /// <summary>Whether a figure is currently resolved as present in the tracked slot.</summary>
    bool IsFigurePresent { get; }

    /// <summary>Whether any USB driver was registered for this platform - false disables portal
    /// support entirely (e.g. the browser build, which has no USB access at all).</summary>
    bool IsSupported { get; }

    /// <summary>Starts the background poll loop. Idempotent - a no-op if already started.</summary>
    void Start();

    /// <summary>Stops the poll loop and closes the device. Idempotent.</summary>
    void Stop();

    /// <summary>
    /// Forces the next poll tick to re-report whatever figure and connection state the portal
    /// currently has, even if it matches what was last reported. The poll loop keeps running (and
    /// tracking state) regardless of whether a consumer is currently listening to
    /// <see cref="FigureChanged"/> or <see cref="ConnectionChanged"/> - call this when such a
    /// consumer starts listening again (e.g. a repeated "try to use the portal" attempt), so it gets
    /// a fresh evaluation instead of silence because nothing changed from the service's own
    /// perspective.
    /// </summary>
    void Resync();

    /// <summary>
    /// Raised when the connection is established or lost. Fires on the poll thread - marshal to the
    /// UI thread yourself. Always fires at least once for the very first evaluation (even if that
    /// result is "not connected"), so a consumer can detect "no portal was ever found" rather than
    /// only detecting transitions away from a prior connected state.
    /// </summary>
    event EventHandler<bool>? ConnectionChanged;

    /// <summary>Raised when the figure on the portal changes. Fires on the poll thread - marshal to the UI thread yourself.</summary>
    event EventHandler<PortalFigureChangedEventArgs>? FigureChanged;

    /// <summary>Writes a 1024-byte dump back onto whichever figure is currently present.</summary>
    /// <param name="dump">The 1024-byte figure dump to write.</param>
    /// <param name="timing">Timing for this write, or null to use the service's configured timing.</param>
    /// <param name="cancellationToken">Cancels waiting for the device lock.</param>
    Task<PortalWriteResult> WriteCurrentFigureAsync(byte[] dump, PortalWriteTiming? timing = null, CancellationToken cancellationToken = default);
}
