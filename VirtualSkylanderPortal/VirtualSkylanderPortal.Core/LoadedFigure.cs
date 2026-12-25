namespace VirtualSkylanderPortal.Core;

/// <summary>A figure that is on a virtual portal.</summary>
/// <param name="Slot">The zero-based slot the figure is on.</param>
/// <param name="CharacterId">The figure's character id.</param>
/// <param name="Variant">The figure's variant id.</param>
public sealed record LoadedFigure(int Slot, ushort CharacterId, ushort Variant);
