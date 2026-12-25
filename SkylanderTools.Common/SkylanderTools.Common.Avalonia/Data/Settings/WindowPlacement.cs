namespace SkylanderTools.Common.Avalonia.Data.Settings;

/// <summary>Where the window was and how large, while it was neither maximized nor minimized.</summary>
public sealed record WindowPlacement
{
    public int X { get; init; }
    public int Y { get; init; }
    public double Width { get; init; }
    public double Height { get; init; }
    public bool IsMaximized { get; init; }
}
