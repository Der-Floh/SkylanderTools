namespace SkylanderTools.Common.Avalonia.Data.Settings;

public sealed class UpdateSettings
{
    /// <summary>Whether the app looks for a newer release when it starts and tells about it.</summary>
    public bool CheckAtStart { get; set; } = true;

    /// <summary>Whether a copy installed with the Windows setup downloads a newer release and installs it when the app closes.</summary>
    public bool InstallAutomatically { get; set; } = true;
}
