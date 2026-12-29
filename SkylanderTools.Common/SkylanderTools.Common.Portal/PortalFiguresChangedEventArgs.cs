namespace SkylanderTools.Common.Portal;

/// <summary>What stands on the portal after figures were put on it or taken off.</summary>
/// <param name="Figures">The figures that could be read, in the order they were put on the portal. A figure that stays on the portal keeps
/// its instance.</param>
/// <param name="IsReading">Whether there are more figures on the portal that couldn't be read yet.</param>
public sealed record PortalFiguresChangedEventArgs(IReadOnlyList<PortalFigure> Figures, bool IsReading);
