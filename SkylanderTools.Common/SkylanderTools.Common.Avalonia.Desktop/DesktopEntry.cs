using System.Text.RegularExpressions;

namespace SkylanderTools.Common.Avalonia.Desktop;

/// <summary>An entry in the app menu of a Linux desktop, as freedesktop.org describes it.</summary>
internal static partial class DesktopEntry
{
    public const string Extension = ".desktop";

    private const string ProgramKey = "Exec";
    private const string ProgramCheckKey = "TryExec";
    private const string IconKey = "Icon";
    private const string FileTypesKey = "MimeType";
    private const string FilesArgument = " %F";

    // The comment of an AppImage only repeats its name and version, which an update would not change in the menu.
    private static readonly string[] ReplacedKeys = [ProgramKey, ProgramCheckKey, IconKey, "Comment", "X-AppImage-Version"];

    /// <summary>Points the entry that comes with an AppImage to where the app is installed.</summary>
    /// <param name="entry">The entry inside the AppImage.</param>
    /// <param name="programPath">The installed AppImage. Without it, the menu hides the entry.</param>
    /// <param name="iconPath">The installed icon.</param>
    /// <param name="opensFiles">Whether the app opens files that it is started with.</param>
    public static string Create(IEnumerable<string> entry, string programPath, string iconPath, bool opensFiles)
        => string.Join('\n',
        [
            .. entry.Where(line => line.Length > 0 && !ReplacedKeys.Contains(GetKey(line))),
            $"{ProgramKey}={Quote(programPath)}{(opensFiles ? FilesArgument : string.Empty)}",
            $"{ProgramCheckKey}={Escape(programPath)}",
            $"{IconKey}={Escape(iconPath)}",
            string.Empty,
        ]);

    /// <summary>Adds a file type to those that the app opens, or removes them all.</summary>
    /// <param name="entry">The entry in the app menu.</param>
    /// <param name="fileType">The file type, or <see langword="null"/> for none.</param>
    public static string SetFileType(IEnumerable<string> entry, string? fileType)
        => string.Join('\n',
        [
            .. entry.Where(line => line.Length > 0 && GetKey(line) != FileTypesKey),
            .. fileType is null ? Array.Empty<string>() : [$"{FileTypesKey}={fileType};"],
            string.Empty,
        ]);

    /// <summary>Whether an entry starts a program.</summary>
    public static bool Starts(IEnumerable<string> entry, string programPath)
        => entry.Any(line => GetKey(line) == ProgramKey && (line.Contains(programPath, StringComparison.Ordinal) || line.Contains(Quote(programPath), StringComparison.Ordinal)));

    private static string GetKey(string line) => line.Split('=')[0].TrimEnd();

    /// <summary>Quotes a path for a command line in such a file.</summary>
    public static string Quote(string argument) => $"\"{Escape(QuotedCharacters.Replace(argument, @"\$0")).Replace("%", "%%", StringComparison.Ordinal)}\"";

    /// <summary>Escapes a path for a value in such a file.</summary>
    public static string Escape(string value) => value.Replace(@"\", @"\\", StringComparison.Ordinal);

    [GeneratedRegex("""["`$\\]""")]
    private static partial Regex QuotedCharacters { get; }
}
