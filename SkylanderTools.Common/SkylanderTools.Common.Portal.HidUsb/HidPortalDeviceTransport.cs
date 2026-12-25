using System.Runtime.InteropServices;

using HidSharp;

using Microsoft.Win32.SafeHandles;

using SkylanderTools.Common.Portal.Transport;

namespace SkylanderTools.Common.Portal.HidUsb;

/// <summary>
/// Talks to a portal device over HID, cross-platform via HidSharp for enumeration, opening and
/// reading (interrupt IN works everywhere). The write is the only platform-specific part: this
/// device has no interrupt OUT endpoint, so the report must go over the control endpoint as a
/// SET_REPORT transfer. On Windows a raw <c>WriteFile</c> (what HidSharp's <see cref="Stream.Write(byte[], int, int)"/>
/// uses) times out indefinitely, so writes go through a direct <c>HidD_SetOutputReport</c> P/Invoke.
/// On Linux/macOS the kernel's hidraw <c>write()</c> already falls back to SET_REPORT for
/// endpoint-less devices, so HidSharp's stream write is exactly right there.
/// </summary>
public sealed partial class HidPortalDeviceTransport : IPortalDeviceTransport
{
    private const uint GenericRead = 0x80000000;
    private const uint GenericWrite = 0x40000000;
    private const uint FileShareReadWrite = 0x00000003;
    private const uint OpenExisting = 3;

    private const int ReportLength = 33;

    private HidStream? _stream;
    private SafeFileHandle? _writeHandle;

    /// <inheritdoc/>
    public string DriverName => "HidUsb";

    /// <inheritdoc/>
    public bool IsOpen => _stream is not null;

    /// <inheritdoc/>
    public bool TryOpen()
    {
        if (IsOpen)
            return true;

        var device = DeviceList.Local.GetHidDevices()
            .FirstOrDefault(d => PortalDeviceIdentity.Matches(d.VendorID, d.ProductID));

        if (device is null || !device.TryOpen(out var stream))
            return false;

        // Windows needs a separate control-endpoint handle for HidD_SetOutputReport writes; other
        // platforms write straight through HidSharp's stream (hidraw handles the SET_REPORT fallback).
        if (OperatingSystem.IsWindows())
        {
            var writeHandle = CreateFile(device.DevicePath, GenericRead | GenericWrite, FileShareReadWrite, 0, OpenExisting, 0, 0);
            if (writeHandle.IsInvalid)
            {
                stream.Dispose();
                return false;
            }

            _writeHandle = writeHandle;
        }

        _stream = stream;
        return true;
    }

    /// <inheritdoc/>
    public void Close()
    {
        _stream?.Dispose();
        _stream = null;
        _writeHandle?.Dispose();
        _writeHandle = null;
    }

    /// <inheritdoc/>
    public void Write(byte[] report)
    {
        if (OperatingSystem.IsWindows())
        {
            WriteViaSetOutputReport(report);
            return;
        }

        if (_stream is not { } stream)
            throw new PortalIOException("Cannot write - the HID portal device is not open.");

        try
        {
            stream.Write(report, 0, report.Length);
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            Close();
            throw new PortalIOException("Failed to write to the HID portal device.", ex);
        }
    }

    private void WriteViaSetOutputReport(byte[] report)
    {
        if (_writeHandle is not { IsInvalid: false } handle)
            throw new PortalIOException("Cannot write - the HID portal device is not open.");

        if (!HidD_SetOutputReport(handle, report, (uint)report.Length))
        {
            var error = Marshal.GetLastPInvokeError();
            Close();
            throw new PortalIOException($"Failed to write to the HID portal device (Win32 error {error}).");
        }
    }

    /// <inheritdoc/>
    public bool TryRead(out byte[] report, int timeoutMilliseconds)
    {
        if (_stream is not { } stream)
            throw new PortalIOException("Cannot read - the HID portal device is not open.");

        stream.ReadTimeout = timeoutMilliseconds;
        var buffer = new byte[ReportLength];
        try
        {
            var bytesRead = stream.Read(buffer, 0, buffer.Length);
            if (bytesRead > 0)
            {
                report = buffer;
                return true;
            }
        }
        catch (TimeoutException)
        {
            // No report within the window - the caller uses this to detect "caught up" while draining.
        }
        catch (Exception ex) when (ex is IOException or ObjectDisposedException)
        {
            Close();
            throw new PortalIOException("Failed to read from the HID portal device.", ex);
        }

        report = [];
        return false;
    }

    /// <inheritdoc/>
    public void Dispose() => Close();

    [LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial SafeFileHandle CreateFile(
        string fileName, uint desiredAccess, uint shareMode, nint securityAttributes,
        uint creationDisposition, uint flagsAndAttributes, nint templateFile);

    // Returns the one byte wide BOOLEAN instead of the usual BOOL.
    [LibraryImport("hid.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.U1)]
    private static partial bool HidD_SetOutputReport(SafeFileHandle device, byte[] report, uint length);
}
