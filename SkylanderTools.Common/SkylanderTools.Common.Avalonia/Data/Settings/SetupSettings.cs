namespace SkylanderTools.Common.Avalonia.Data.Settings;

public sealed class SetupSettings
{
    /// <summary>Whether the app has offered to install itself, which it does only once until it is uninstalled.</summary>
    public bool WasOffered { get; set; }
}
