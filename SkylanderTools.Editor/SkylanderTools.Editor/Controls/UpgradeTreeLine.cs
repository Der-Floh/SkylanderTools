using Avalonia;

namespace SkylanderTools.Editor.Controls;

/// <summary>A line of an upgrade tree.</summary>
/// <param name="Points">Both ends of a straight line. A line to a path has two corners in between, first the one where the line to the
/// other path branches off.</param>
/// <param name="IsLit">Whether the figure has bought what the line leads to.</param>
public sealed record UpgradeTreeLine(IReadOnlyList<Point> Points, bool IsLit);
