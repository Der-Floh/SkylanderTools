namespace VirtualSkylanderPortal.Service.FigureContentServ;

/// <summary>Who is inside a figure: the villain in a trap, or the self-made Imaginator in a Creation Crystal.</summary>
/// <param name="Name">The name of the villain or the Imaginator.</param>
/// <param name="Picture">The name of its picture, or <see langword="null"/> if there is none.</param>
/// <param name="Details">The element and the level of an Imaginator, or <see langword="null"/> for a villain.</param>
public sealed record FigureContent(string Name, string? Picture, string? Details = null);
