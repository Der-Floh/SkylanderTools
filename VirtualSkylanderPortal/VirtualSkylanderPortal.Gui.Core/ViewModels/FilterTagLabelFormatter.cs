using System.Text.RegularExpressions;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>Turns PascalCase enum names (e.g. "TrapMaster", "CreationCrystal") into readable
/// filter-tag labels ("Trap Master", "Creation Crystal").</summary>
internal static class FilterTagLabelFormatter
{
    private static readonly Regex PascalBoundary = new("(?<!^)([A-Z])", RegexOptions.Compiled);

    public static string SplitPascalCase(string value) => PascalBoundary.Replace(value, " $1");
}
