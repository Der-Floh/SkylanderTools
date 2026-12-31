namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>What Windows itself knows about file types.</summary>
internal interface IWindowsShell
{
    /// <summary>Whether Explorer ignores libraries that are only registered for the user. That is so for an administrator without User Account Control.</summary>
    bool IgnoresLibrariesOfUser { get; }

    /// <summary>Finds the registered name of the type that the files with an extension have for Windows. The user may have chosen it.</summary>
    string? FindFileType(string extension);

    /// <summary>Lets Windows Explorer read the registered types again and load the icons anew.</summary>
    void NotifyFileTypesChanged();
}
