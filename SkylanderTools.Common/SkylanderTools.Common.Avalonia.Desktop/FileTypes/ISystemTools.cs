namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>Runs the small tools that come with a Linux desktop.</summary>
internal interface ISystemTools
{
    /// <summary>Runs a tool and waits for it.</summary>
    /// <returns>What it has written, or <see langword="null"/> if it isn't there or has failed.</returns>
    string? Run(string tool, params IReadOnlyList<string> arguments);
}
