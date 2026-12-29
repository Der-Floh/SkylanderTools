namespace SkylanderTools.Common.Portal;

/// <summary>A figure on a physical portal that is still being read.</summary>
/// <param name="Slot">The zero-based slot that the portal gave the figure.</param>
/// <param name="Header">The first 32 bytes, which tell what figure it is, or <see langword="null"/> while not even they could be read.</param>
public sealed record UnreadPortalFigure(int Slot, byte[]? Header);
