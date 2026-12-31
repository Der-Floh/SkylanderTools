namespace SkylanderTools.Common.Avalonia.Service.FileTypeServ;

/// <summary>Leaves the pictures to the file manager.</summary>
public sealed class NoFileIconService : IFileIconService
{
    public Task ShowAsync(string path) => Task.CompletedTask;
}
