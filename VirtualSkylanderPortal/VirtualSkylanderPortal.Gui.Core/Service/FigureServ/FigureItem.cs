using SkylanderTools.Common.Core.Data.Catalog;

namespace VirtualSkylanderPortal.Gui.Core.Service.FigureServ;

/// <summary>What the app shows of a figure.</summary>
/// <param name="Entry">The figure's catalog entry, or <see langword="null"/> for an unknown figure.</param>
/// <param name="Name">The name shown to the user.</param>
/// <param name="IconPath">The path of the figure's picture.</param>
public sealed record FigureItem(SkyObjectEntry? Entry, string Name, string IconPath);

/// <summary>A character together with all of its variants, of which the user picks one.</summary>
/// <param name="Variants">The variants, in the order of their ids.</param>
/// <param name="DefaultVariant">The variant that is shown first.</param>
public sealed record FigureGroup(IReadOnlyList<FigureItem> Variants, FigureItem DefaultVariant);
