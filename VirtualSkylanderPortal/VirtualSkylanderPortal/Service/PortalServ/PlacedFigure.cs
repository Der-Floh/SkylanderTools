using VirtualSkylanderPortal.Core;

namespace VirtualSkylanderPortal.Service.PortalServ;

/// <summary>A figure on the portal.</summary>
/// <param name="Place">The zero-based place that the app shows it on.</param>
/// <param name="Chips">What the emulator calls figures: one, or the halves of a SWAP Force figure that are there, starting with the top.</param>
/// <param name="IsFromApp">Whether all of it was loaded from the files of the app.</param>
public sealed record PlacedFigure(int Place, IReadOnlyList<LoadedFigure> Chips, bool IsFromApp = false);
