using SkylanderTools.Common.Avalonia.Desktop.FileTypes;

namespace SkylanderTools.Common.Avalonia.Tests.Fakes;

/// <summary>Remembers which tools would run, and gives the answers it was told.</summary>
internal sealed class FakeSystemTools : ISystemTools
{
    public List<string> Runs { get; } = [];

    public Dictionary<string, string> Answers { get; } = [];

    public bool AreMissing { get; set; }

    public string? Run(string tool, params IReadOnlyList<string> arguments)
    {
        var run = string.Join(' ', arguments.Prepend(tool));
        Runs.Add(run);
        return AreMissing ? null : Answers.GetValueOrDefault(run, string.Empty);
    }
}
