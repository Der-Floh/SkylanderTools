using System.Text.RegularExpressions;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace VirtualSkylanderPortal.Service.FigureStoreServ;

/// <summary>The names of figure files. They consist of the name that the catalog has for the figure, and of a suffix if there is more than one of its kind.</summary>
internal static partial class FigureFileName
{
    /// <summary>Finds out what a file name tells beyond the name of the figure. Files that don't come from the app can be called in any way.</summary>
    /// <param name="entry">The figure in the file.</param>
    /// <param name="file">The name or the path of the file.</param>
    /// <returns>The suffix in brackets, or <see langword="null"/> if there is none.</returns>
    public static string? GetSuffix(SkyObjectEntry entry, string file)
    {
        var name = Path.GetFileNameWithoutExtension(file);
        var figureNames = new[] { GetFigureName(entry), entry.DisplayName, entry.BaseName }.OfType<string>();
        var length = figureNames.Concat(figureNames.Select(RemoveBrackets)).Where(known => name.StartsWith(known, StringComparison.OrdinalIgnoreCase)).Max(known => (int?)known.Length) ?? 0;
        var rest = name[length..].Trim(' ', '-', '_');
        return rest.Length == 0 ? null : rest.StartsWith('(') ? rest : $"({rest})";
    }

    /// <summary>Whether a suffix only counts the files, which means nothing to the user.</summary>
    public static bool IsNumber(string? suffix) => suffix is null || Number.IsMatch(suffix);

    /// <summary>Tells where a file belongs, relative to the folder of the app.</summary>
    /// <param name="entry">The figure in the file.</param>
    /// <param name="suffix">What tells the file apart from others of the same kind, or <see langword="null"/>.</param>
    /// <param name="number">How many files there are with this name, including this one.</param>
    public static string GetPath(SkyObjectEntry entry, string? suffix = null, int number = 1)
    {
        var parts = new[] { GetFigureName(entry), suffix, number > 1 ? $"({number})" : null }.OfType<string>();
        var name = string.Join('_', string.Join(' ', parts).Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(Path.GetDirectoryName(entry.SkyFilePath)!, name + SkyFile.FileExtension);
    }

    private static string GetFigureName(SkyObjectEntry entry) => Path.GetFileNameWithoutExtension(entry.FileName);

    private static string RemoveBrackets(string name) => name.Replace("(", string.Empty, StringComparison.Ordinal).Replace(")", string.Empty, StringComparison.Ordinal);

    [GeneratedRegex(@"^\(\d+\)$")]
    private static partial Regex Number { get; }
}
