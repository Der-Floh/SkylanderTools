using SkylanderTools.Common.Core.Data;

namespace SkylanderTools.Editor.Service.FigureCatalogServ;

/// <summary>A choice in one of the editor's dropdowns.</summary>
/// <param name="Id">The value that is stored on the figure.</param>
/// <param name="Name">The name shown to the user.</param>
/// <param name="Picture">The name of the picture, or <see langword="null"/> if there is none.</param>
/// <param name="Game">The game that a hat comes from.</param>
/// <param name="Note">What is special about the choice, or <see langword="null"/> if there is nothing to tell.</param>
/// <param name="Color">The colour that the choice stands for, as an RGB code, or <see langword="null"/> if it is none.</param>
public sealed record FigureOption(int Id, string Name, string? Picture = null, SkylanderGame? Game = null, string? Note = null, string? Color = null)
{
    /// <summary>Returns the name, which screen readers read out and which typing in a dropdown looks for.</summary>
    public override string ToString() => Name;
}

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

/// <summary>The mods that fit on a vehicle.</summary>
/// <param name="Performance">The selectable performance mods.</param>
/// <param name="Specialty">The selectable specialty mods.</param>
/// <param name="Horns">The selectable horns.</param>
public sealed record VehicleModOptions(
    IReadOnlyList<FigureOption> Performance,
    IReadOnlyList<FigureOption> Specialty,
    IReadOnlyList<FigureOption> Horns);
