namespace SkylanderTools.Editor.Gui.Core.Constants;

/// <summary>The Skylander figure file extensions the editor can open.</summary>
public static class SupportedFileExtensions
{
    /// <summary>Regular NFC dump extension.</summary>
    public const string RegularSkyFileExt = ".sky";
    /// <summary>Encrypted figure dump extension.</summary>
    public const string EncryptedSkyFileExt = ".ske";
    /// <summary>Decrypted figure dump extension.</summary>
    public const string DecryptedSkyFileExt = ".skd";
    /// <summary>Raw memory-dump extension.</summary>
    public const string DumpSkyFileExt = ".dmp";

    /// <summary>All accepted figure file extensions.</summary>
    public static readonly IReadOnlyList<string> All = [RegularSkyFileExt, EncryptedSkyFileExt, DecryptedSkyFileExt, DumpSkyFileExt];

    /// <summary>Whether <paramref name="fileName"/> has a supported figure extension (case-insensitive).</summary>
    public static bool IsAccepted(string fileName)
        => All.Contains(Path.GetExtension(fileName), StringComparer.OrdinalIgnoreCase);
}
