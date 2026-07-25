namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>The portal's own reported operating state, from a status poll response.</summary>
/// <remarks>
/// Per RPCS3's sky_portal model (Emu/Io/Skylander.cpp), a status report always starts with 0x53
/// (<see cref="Normal"/>) - there is no dedicated "error" status. A read that starts with anything
/// else (0x51 block-query reply, 0x57 write reply, 0x41 activate reply, 0x52 shutdown reply, or a
/// 0x5A asleep marker) is <see cref="Unknown"/> here so the poll loop drains it and keeps reading
/// for a real status rather than misinterpreting a leftover command reply as a device fault.
/// </remarks>
internal enum PortalState
{
    Unknown,
    Normal,
    Asleep,
}
