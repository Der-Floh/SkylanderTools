using SkylanderTools.Common.Avalonia.Service.FileTypeServ;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Remembers which files show their figures.</summary>
public sealed class FakeFileIconService : IFileIconService
{
    public List<string> Files { get; } = [];

    public Task ShowAsync(string path)
    {
        Files.Add(path);
        return Task.CompletedTask;
    }
}
