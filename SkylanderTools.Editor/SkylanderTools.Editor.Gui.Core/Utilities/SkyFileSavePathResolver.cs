using SkylanderTools.Editor.Gui.Core.Constants;

using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Editor.Gui.Core.Utilities;

/// <summary>Builds a fallback save path in the user's Downloads folder for a figure that has no
/// existing file path (e.g. loaded from the portal), avoiding collisions with existing files.</summary>
internal static class SkyFileSavePathResolver
{
    public static string BuildDownloadsSavePath(SkyFile figure)
    {
        var downloadsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
        Directory.CreateDirectory(downloadsFolder);

        var baseName = SanitizeFileName(BuildBaseName(figure));
        var path = Path.Combine(downloadsFolder, $"{baseName}{SupportedFileExtensions.RegularSkyFileExt}");

        for (var suffix = 2; File.Exists(path); suffix++)
        {
            path = Path.Combine(downloadsFolder, $"{baseName} ({suffix}){SupportedFileExtensions.RegularSkyFileExt}");
        }

        return path;
    }

    /// <summary>Builds a sanitized file name (with extension, no directory) for a figure that has no
    /// existing file - used wherever the platform, not this resolver, decides the save location.</summary>
    public static string BuildSuggestedFileName(SkyFile figure)
        => $"{SanitizeFileName(BuildBaseName(figure))}{SupportedFileExtensions.RegularSkyFileExt}";

    private static string BuildBaseName(SkyFile figure)
    {
        var nickname = figure switch
        {
            SkylanderFile s => s.Nickname,
            CreationCrystalFile c => c.Nickname,
            _ => null,
        };
        return nickname is { Length: > 0 } ? nickname : figure.Entry?.DisplayName ?? "Figure";
    }

    private static string SanitizeFileName(string name)
    {
        foreach (var invalidChar in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalidChar, '_');
        }
        return name;
    }
}
