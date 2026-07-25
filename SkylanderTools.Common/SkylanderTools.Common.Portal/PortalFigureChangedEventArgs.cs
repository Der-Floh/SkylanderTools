namespace SkylanderTools.Common.Portal;

/// <summary>Raised when the figure detected on the portal changes. <see cref="Dump"/> is <see langword="null"/> when no figure is present.</summary>
public sealed record PortalFigureChangedEventArgs(byte[]? Dump);
