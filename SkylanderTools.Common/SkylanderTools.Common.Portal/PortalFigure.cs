namespace SkylanderTools.Common.Portal;

/// <summary>A figure that stands on a physical portal. Both halves of a SWAP Force figure have a chip of their own, so the portal sees two
/// figures.</summary>
/// <param name="Slot">The zero-based slot that the portal gave the figure.</param>
/// <param name="Dump">The 1024 bytes that were read from the figure when it was put on the portal.</param>
public sealed record PortalFigure(int Slot, byte[] Dump);
