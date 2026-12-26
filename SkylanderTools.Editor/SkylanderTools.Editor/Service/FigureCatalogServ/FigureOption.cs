using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <summary>A choice in one of the editor's dropdowns.</summary>
/// <param name="Id">The value that is stored on the figure.</param>
/// <param name="Name">The name shown to the user.</param>
/// <param name="Picture">The name of the picture, or <see langword="null"/> if there is none.</param>
/// <param name="Game">The game that a hat comes from.</param>
public sealed record FigureOption(int Id, string Name, string? Picture = null, SkylanderGame? Game = null);

/// <summary>The choices for the looks of a vehicle.</summary>
/// <param name="Decorations">The selectable decorations.</param>
/// <param name="Toppers">The selectable toppers.</param>
/// <param name="Neons">The selectable neons.</param>
/// <param name="Shouts">The selectable shouts.</param>
public sealed record VehicleOptions(
    IReadOnlyList<FigureOption> Decorations,
    IReadOnlyList<FigureOption> Toppers,
    IReadOnlyList<FigureOption> Neons,
    IReadOnlyList<FigureOption> Shouts);
