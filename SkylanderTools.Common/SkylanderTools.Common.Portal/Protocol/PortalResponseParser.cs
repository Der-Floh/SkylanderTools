using System.Buffers.Binary;

namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>Parses the 33-byte input reports the portal sends back, per the reversed protocol.</summary>
internal static class PortalResponseParser
{
    private const int PresenceOffset = 2;

    public static PortalStatus ParseStatus(byte[] response)
    {
        if (response.Length < PresenceOffset + sizeof(uint))
            return new PortalStatus(PortalState.Unknown, default);

        // 0x51 (block-query reply) and other non-status opcodes parse as Unknown so the poll loop
        // can drain leftover replies instead of treating them as a fault.
        var state = response[1] switch
        {
            0x53 => PortalState.Normal,
            0x5A => PortalState.Asleep,
            _ => PortalState.Unknown,
        };

        return new PortalStatus(state, new PortalPresence(BinaryPrimitives.ReadUInt32LittleEndian(response.AsSpan(PresenceOffset))));
    }

    // The response always echoes +0x10 in byte[2], even for page 0 (whose request used +0x20) -
    // this asymmetry is real, not a bug to normalize away.
    public static bool TryParseReadBlock(byte[] response, int slotZeroBased, int pageIndex, out byte[] payload)
    {
        payload = [];

        if (response.Length < 20)
            return false;

        if (response[1] != 0x51 || response[3] != (byte)pageIndex || response[2] != (byte)(slotZeroBased + 0x10))
            return false;

        payload = new byte[16];
        Array.Copy(response, 4, payload, 0, 16);
        return true;
    }
}
