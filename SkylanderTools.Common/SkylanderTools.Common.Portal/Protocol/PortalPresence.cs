namespace SkylanderTools.Common.Portal.Protocol;

/// <summary>Which slots of the portal hold a figure, as a status report tells it with two bits per slot.</summary>
/// <remarks>The low bit is set while there is a figure, the high bit marks a change. So 0 means empty, 1 present, 2 just removed and 3 just
/// added. A portal gives every new figure the next slot and remembers it, so that even the only figure can be on any slot. Portals from
/// before SWAP Force have four slots and RPCS3's emulation has eight, which leaves the bits of the others empty.</remarks>
/// <param name="Bits">The bits of all slots, starting with the lowest ones.</param>
internal readonly record struct PortalPresence(uint Bits)
{
    private const int SlotCount = 16;
    private const uint ChangeMarks = 0xAAAA_AAAA;

    /// <summary>The zero-based slots with a figure.</summary>
    public IEnumerable<int> Slots => Enumerable.Range(0, SlotCount).Where(IsPresent);

    public bool IsPresent(int slot) => (Bits >> (slot * 2) & 0b01) != 0;

    public bool IsJustAdded(int slot) => (Bits >> (slot * 2) & 0b11) == 0b11;

    /// <summary>Adds the marks for changes from an earlier report, since every change is only reported once.</summary>
    public PortalPresence WithChangesOf(PortalPresence earlier) => new(Bits | (earlier.Bits & ChangeMarks));
}
