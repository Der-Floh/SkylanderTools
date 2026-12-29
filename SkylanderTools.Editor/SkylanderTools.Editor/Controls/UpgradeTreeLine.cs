using Avalonia;

namespace SkylanderTools.Editor.Controls;

/// <summary>A line of an upgrade tree.</summary>
/// <param name="Points">The ends of the line. If it leads to or from a path it has two corners in between, first the one where the line
/// of the other path branches off.</param>
/// <param name="IsLit">Whether the figure has bought what the line leads to.</param>
public sealed record UpgradeTreeLine(IReadOnlyList<Point> Points, bool IsLit);
