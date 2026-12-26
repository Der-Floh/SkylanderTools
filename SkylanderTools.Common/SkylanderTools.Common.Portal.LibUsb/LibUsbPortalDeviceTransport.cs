using LibUsbDotNet;
using LibUsbDotNet.LibUsb;
using LibUsbDotNet.Main;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Common.Portal.LibUsb;

/// <summary>
/// Talks to a portal device through libusb (via LibUsbDotNet), covering every generic USB driver the
/// portal can be rebound to with Zadig - WinUSB, libusbK and libusb-win32 on Windows - and libusb/usbfs
/// on Linux and macOS, from one code path. Writes go via a HID SET_REPORT control transfer
/// (bmRequestType 0x21 / bRequest 0x09), the same request <c>HidD_SetOutputReport</c> issues and the
/// exact shape RPCS3's sky_portal emulation receives, since this device has no usable interrupt-OUT
/// endpoint. Reads use the interrupt-IN endpoint (0x81).
/// </summary>
/// <remarks>
/// Like the raw-USB path on Windows, libusb moves the 32-byte USB payload with no leading report-ID
/// byte - unlike the HID API, which synthesizes one. This transport normalizes at its own boundary:
/// <see cref="Write"/> strips the shared 33-byte format's synthetic byte[0] before sending;
/// <see cref="TryRead"/> prepends a synthetic 0x00, so the Protocol layer never needs to know which
/// driver is in use. Needs the native libusb-1.0 library, which comes with the app on Windows and with the
/// system on Linux. Where it is missing, the transport finds no portal.
/// </remarks>
public sealed class LibUsbPortalDeviceTransport(ILogger<LibUsbPortalDeviceTransport> logger) : IPortalDeviceTransport
{
    private const int ReportLength = 33;
    private const int RawPayloadLength = 32;

    // SET_REPORT setup packet: host-to-device/class/interface, report type Output, report id 0, interface 0.
    private static readonly UsbSetupPacket SetReportSetupPacket =
        new(0x21, 0x09, 0x0200, 0x0000, RawPayloadLength);

    private readonly object _closeLock = new();

    private UsbContext? _context;
    private IUsbDevice? _device;
    private UsbEndpointReader? _reader;
    private int _claimedInterface = -1;
    private bool _isLibraryMissing;

    /// <inheritdoc/>
    public string DriverName => "LibUsb";

    /// <inheritdoc/>
    public bool IsOpen => _device is not null;

    /// <inheritdoc/>
    public bool TryOpen()
    {
        if (IsOpen)
            return true;

        if (CreateContext() is not { } context)
            return false;

        IUsbDevice? device = null;
        try
        {
            device = FindAndDetachPortal(context);
            if (device is null)
            {
                context.Dispose();
                return false;
            }

            device.Open();

            var interfaceNumber = device.Configs[0].Interfaces[0].Number;
            if (!device.ClaimInterface(interfaceNumber))
            {
                device.Dispose();
                context.Dispose();
                return false;
            }

            _reader = device.OpenEndpointReader(ReadEndpointID.Ep01);
            _device = device;
            _context = context;
            _claimedInterface = interfaceNumber;
            return true;
        }
        catch
        {
            device?.Dispose();
            context.Dispose();
            return false;
        }
    }

    private UsbContext? CreateContext()
    {
        if (_isLibraryMissing)
            return null;

        try
        {
            return new UsbContext();
        }
        catch (Exception ex) when (ex is DllNotFoundException or TypeInitializationException)
        {
            _isLibraryMissing = true;
            logger.LogWarning(ex, "Portals can't be found through libusb, as libusb-1.0 is not installed");
            return null;
        }
    }

    // context.List() hands back a collection whose Dispose() disposes EVERY device in it, so we can't
    // just keep one and dispose the rest via the collection. Detach the match and dispose the others.
    private static IUsbDevice? FindAndDetachPortal(UsbContext context)
    {
        IUsbDevice? match = null;
        foreach (var device in context.List())
        {
            if (match is null && PortalDeviceIdentity.Matches(device.VendorId, device.ProductId))
                match = device;
            else
                device.Dispose();
        }
        return match;
    }

    /// <inheritdoc/>
    public void Close()
    {
        lock (_closeLock)
        {
            _reader = null;

            if (_device is { } device)
            {
                if (_claimedInterface >= 0)
                    device.ReleaseInterface(_claimedInterface);
                device.Dispose();
            }

            _device = null;
            _claimedInterface = -1;

            _context?.Dispose();
            _context = null;
        }
    }

    /// <inheritdoc/>
    public void Write(byte[] report)
    {
        if (report.Length != ReportLength)
            throw new ArgumentException($"Report must be exactly {ReportLength} bytes.", nameof(report));

        if (_device is not { } device)
            throw new PortalIOException("Cannot write - the LibUsb portal device is not open.");

        var payload = new byte[RawPayloadLength];
        Array.Copy(report, 1, payload, 0, RawPayloadLength);

        try
        {
            var transferred = device.ControlTransfer(SetReportSetupPacket, payload, 0, RawPayloadLength);
            if (transferred != RawPayloadLength)
            {
                Close();
                throw new PortalIOException($"Failed to write to the LibUsb portal device (transferred {transferred} of {RawPayloadLength} bytes).");
            }
        }
        catch (Exception ex) when (ex is not PortalIOException)
        {
            Close();
            throw new PortalIOException("Failed to write to the LibUsb portal device.", ex);
        }
    }

    /// <inheritdoc/>
    public bool TryRead(out byte[] report, int timeoutMilliseconds)
    {
        if (_reader is not { } reader)
            throw new PortalIOException("Cannot read - the LibUsb portal device is not open.");

        var buffer = new byte[RawPayloadLength];
        Error result;
        int transferred;
        try
        {
            result = reader.Read(buffer, timeoutMilliseconds, out transferred);
        }
        catch (Exception ex)
        {
            Close();
            throw new PortalIOException("Failed to read from the LibUsb portal device.", ex);
        }

        switch (result)
        {
            case Error.Success:
                report = BuildReport(buffer, transferred);
                return true;
            case Error.Timeout:
                report = [];
                return false;
            default:
                Close();
                throw new PortalIOException($"Failed to read from the LibUsb portal device (libusb error {result}).");
        }
    }

    private static byte[] BuildReport(byte[] payload, int transferred)
    {
        var report = new byte[ReportLength];
        Array.Copy(payload, 0, report, 1, Math.Min(transferred, RawPayloadLength));
        return report;
    }

    /// <inheritdoc/>
    public void Dispose() => Close();
}
