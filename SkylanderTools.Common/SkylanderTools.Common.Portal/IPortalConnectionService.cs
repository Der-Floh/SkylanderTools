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

    /// <summary>Whether any USB driver was registered for this platform - false disables portal
    /// support entirely (e.g. the browser build, which has no USB access at all).</summary>
    bool IsSupported { get; }

    /// <summary>Starts looking for a portal and watching its figures in the background. The first result is
    /// always reported, even if it is "not connected". Does nothing if already started.</summary>
    void Start();

    /// <summary>Stops watching and releases the portal, so that other programs can use it again. Waits for a
    /// running write to finish. Does nothing if not started.</summary>
    Task StopAsync();

    /// <summary>
    /// Raised when the connection is established or lost. Fires on the poll thread - marshal to the
    /// UI thread yourself.
    /// </summary>
    event EventHandler<bool>? ConnectionChanged;

    /// <summary>Raised when figures were put on the portal or taken off. Fires on the poll thread - marshal to the UI thread yourself.</summary>
    event EventHandler<PortalFiguresChangedEventArgs>? FiguresChanged;

    /// <summary>Writes a 1024-byte dump back onto a figure that is still on the portal.</summary>
    /// <param name="figure">The figure, as <see cref="FiguresChanged"/> reported it.</param>
    /// <param name="dump">The 1024-byte figure dump to write.</param>
    /// <param name="timing">Timing for this write, or null to use the service's configured timing.</param>
    /// <param name="cancellationToken">Cancels waiting for the device lock.</param>
    /// <returns>The outcome, which is a failure when the figure is gone or the portal is unplugged during the write.</returns>
    Task<PortalWriteResult> WriteFigureAsync(PortalFigure figure, byte[] dump, PortalWriteTiming? timing = null, CancellationToken cancellationToken = default);
}
