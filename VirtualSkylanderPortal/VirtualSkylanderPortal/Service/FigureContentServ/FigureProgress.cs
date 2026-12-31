namespace VirtualSkylanderPortal.Service.FigureContentServ;

/// <summary>What the file of a figure tells.</summary>
/// <param name="Content">Who is inside a trap or a Creation Crystal, or <see langword="null"/> if nobody is.</param>
/// <param name="Level">The level of a Skylander or a vehicle, or <see langword="null"/> for a figure that has none of its own.</param>
/// <param name="Nickname">The name that the user has given a Skylander, or <see langword="null"/> if there is none.</param>
public sealed record FigureProgress(FigureContent? Content = null, int? Level = null, string? Nickname = null);
