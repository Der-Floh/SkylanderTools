namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>Builds the 33-byte output reports for each portal command, byte-for-byte per the reversed protocol.</summary>
internal static class PortalCommandBuilder
{
    private const int ReportLength = 33;

    public static byte[] BuildWake() => CreateReport(0x52);

    public static byte[] BuildActivate()
    {
        var report = CreateReport(0x41);
        report[2] = 0x01;
        return report;
    }

    public static byte[] BuildStatusPoll() => CreateReport(0x53);

    // Block 0's request uses +0x20 instead of +0x10 - a real asymmetry versus the response, which
    // always echoes +0x10 regardless of page (see PortalResponseParser.TryParseReadBlock).
    public static byte[] BuildReadBlock(int slotZeroBased, int pageIndex)
    {
        var report = CreateReport(0x51);
        report[2] = (byte)(slotZeroBased + (pageIndex == 0 ? 0x20 : 0x10));
        report[3] = (byte)pageIndex;
        return report;
    }

    public static byte[] BuildWriteBlock(int slotZeroBased, int pageIndex, ReadOnlySpan<byte> payload)
    {
        if (payload.Length != 16)
            throw new ArgumentException("Payload must be exactly 16 bytes.", nameof(payload));

        var report = CreateReport(0x57);
        report[2] = (byte)(slotZeroBased + 0x10);
        report[3] = (byte)pageIndex;
        payload.CopyTo(report.AsSpan(4, 16));
        return report;
    }

    public static byte[] BuildSetColor(byte r, byte g, byte b)
    {
        var report = CreateReport(0x43);
        report[2] = r;
        report[3] = g;
        report[4] = b;
        return report;
    }

    private static byte[] CreateReport(byte commandByte)
    {
        var report = new byte[ReportLength];
        report[1] = commandByte;
        return report;
    }
}
