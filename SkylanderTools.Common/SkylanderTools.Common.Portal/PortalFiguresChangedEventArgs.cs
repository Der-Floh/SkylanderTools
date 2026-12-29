namespace SkylanderTools.Common.Portal;

/// <summary>What stands on the portal after figures were put on it or taken off.</summary>
/// <param name="Figures">The figures that were read, in the order they were put on the portal. A figure that stays on the portal keeps its
/// instance.</param>
/// <param name="Unread">The figures on the portal that are still being read.</param>
public sealed record PortalFiguresChangedEventArgs(IReadOnlyList<PortalFigure> Figures, IReadOnlyList<UnreadPortalFigure> Unread);
