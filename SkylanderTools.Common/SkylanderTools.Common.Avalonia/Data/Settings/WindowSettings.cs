namespace SkylanderTools.Common.Avalonia.Data.Settings;

public sealed class WindowSettings
{
    /// <summary>Whether the window opens where and as large as it was closed.</summary>
    public bool RememberPlacement { get; set; } = true;

    public WindowPlacement? Placement { get; set; }
}
