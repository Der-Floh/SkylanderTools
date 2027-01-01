namespace SkylanderTools.Common.Avalonia.Data.Settings;

public sealed class FigureSettings
{
    /// <summary>Whether every game also lists the figures of the games before it.</summary>
    public bool ShowOlder { get; set; }

    /// <summary>The folder that the user has chosen for the files of the figures, or <see langword="null"/> for that of the app.</summary>
    public string? Folder { get; set; }
}
