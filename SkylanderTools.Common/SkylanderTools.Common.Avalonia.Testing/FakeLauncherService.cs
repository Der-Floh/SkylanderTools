using SkylanderTools.Common.Avalonia.Service.LauncherServ;

namespace SkylanderTools.Common.Avalonia.Testing;

public sealed class FakeLauncherService : ILauncherService
{
    public List<string> OpenedUrls { get; } = [];

    public List<string> RevealedFiles { get; } = [];

    public Task OpenUrlAsync(string url)
    {
        OpenedUrls.Add(url);
        return Task.CompletedTask;
    }

    public Task RevealFileAsync(string path)
    {
        RevealedFiles.Add(path);
        return Task.CompletedTask;
    }
}
