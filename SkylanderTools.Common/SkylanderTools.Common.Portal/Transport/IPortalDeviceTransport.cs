namespace SkylanderTools.Common.Portal.Transport;

/// <summary>
/// A single USB driver's connection to a physical portal device. The extension point for supporting
/// additional drivers alongside the shipped ones (HID class driver via HidSharp; WinUSB/libusbK/
/// libusb-win32/libusb via LibUsbDotNet).
/// </summary>
public interface IPortalDeviceTransport : IDisposable
{
    /// <summary>A short, human-readable name for this driver (e.g. "HidUsb"), surfaced in logs/diagnostics.</summary>
    string DriverName { get; }

    /// <summary>Whether a device is currently open for I/O.</summary>
    bool IsOpen { get; }

    /// <summary>Attempts to find and open a matching portal device. Returns <see langword="false"/> if none was found.</summary>
    bool TryOpen();

    /// <summary>Closes the currently open device, if any.</summary>
    void Close();

    /// <summary>Sends a 33-byte output report to the device.</summary>
    void Write(byte[] report);

    /// <summary>
    /// Reads one 33-byte input report, waiting at most <paramref name="timeoutMilliseconds"/> for
    /// data. Returns <see langword="false"/> on timeout. The portal streams status reports
    /// continuously (~22 ms apart), so callers drain to "caught up" by reading with a short timeout
    /// until this returns <see langword="false"/>; a longer timeout lets a caller wait for a specific
    /// command reply.
    /// </summary>
    bool TryRead(out byte[] report, int timeoutMilliseconds);
}
