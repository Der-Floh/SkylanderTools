using SkylanderTools.Common.Avalonia.Desktop.FileTypes;

namespace SkylanderTools.Common.Avalonia.Tests.Fakes;

/// <summary>A Windows on which the files have the type that the test wants.</summary>
internal sealed class FakeWindowsShell : IWindowsShell
{
    public string? FileType { get; set; }

    public bool IgnoresLibrariesOfUser { get; set; }

    /// <summary>How often Explorer had to load everything anew.</summary>
    public int ReloadCount { get; private set; }

    public string? FindFileType(string extension) => FileType;

    public void NotifyFileTypesChanged() => ReloadCount++;
}
