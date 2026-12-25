namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <summary>What the editor shows about a Heroic Challenge.</summary>
/// <param name="Name">The name of the challenge.</param>
/// <param name="Picture">The name of the picture of the figure that unlocks the challenge.</param>
/// <param name="Bit">The position of the challenge in a figure's completion mask.</param>
public sealed record HeroicChallengeInfo(string Name, string Picture, int Bit);
