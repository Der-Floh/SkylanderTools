namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>Resolves a status-poll presence byte to a zero-based "current" slot.</summary>
/// <remarks>
/// Validated against RPCS3's sky_portal emulation (Emu/Io/Skylander.cpp get_status/query_block),
/// which models this exact hardware (VID 0x1430 / PID 0x0150) byte-for-byte. The portal reports an
/// 8-slot presence word, two bits per slot, little-endian; the low byte parsed here therefore
/// covers slots 0-3. Each slot's 2-bit value is 0 = absent, 1 = present, 2 = just-removed,
/// 3 = just-added. A figure counts as on the portal exactly when the low bit is set - matching
/// RPCS3's <c>status &amp; 1</c> gate - so both 1 (settled) and 3 (just placed) resolve to a present
/// slot, while 2 (being lifted off) does not. This device has a single physical slot, but the
/// decode is written generally. The lowest present slot wins.
/// </remarks>
internal static class PortalSlotResolver
{
    private const int SlotsInLowByte = 4;

    public static int? Resolve(byte presenceMask)
    {
        for (var slot = 0; slot < SlotsInLowByte; slot++)
        {
            if (IsPresent(presenceMask, slot))
                return slot;
        }
        return null;
    }

    public static bool IsPresent(byte presenceMask, int slot) => ((presenceMask >> (slot * 2)) & 0b01) != 0;

    public static bool IsJustAdded(byte presenceMask, int slot) => ((presenceMask >> (slot * 2)) & 0b11) == 0b11;
}
