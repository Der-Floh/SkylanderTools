namespace SkylanderTools.Common.Avalonia.Data.Settings;

public sealed class SetupSettings
{
    /// <summary>Whether the app has offered to install itself, which it does only once until it is uninstalled.</summary>
    public bool WasOffered { get; set; }

    /// <summary>Whether .sky files open in the app, or <see langword="null"/> while the user hasn't decided about it.</summary>
    public bool? OpensFigureFiles { get; set; }
}
