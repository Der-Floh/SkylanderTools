using Avalonia.Platform.Storage;

using SkylanderTools.Editor.Gui.Core.Service.FigureFileServ;

namespace SkylanderTools.Editor.Tests.Fakes;

/// <summary>Keeps files in memory.</summary>
internal sealed class FakeFigureFileService : IFigureFileService
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public string? PickedPath { get; set; }

    public Func<Task> BeforeSaving { get; set; } = () => Task.CompletedTask;

    public bool IsFigureFile(string fileName) => fileName.EndsWith(".sky", StringComparison.Ordinal);

    public async Task<FigureFile?> PickAsync() => PickedPath is null ? null : await ReadAsync(PickedPath);

    public Task<FigureFile> ReadAsync(string path) => Files.TryGetValue(path, out var dump)
        ? Task.FromResult(new FigureFile(dump, new FigureLocation(path, path, File: null)))
        : throw new FileNotFoundException($"File not found: {path}", path);

    public Task<FigureFile> ReadAsync(IStorageFile file) => ReadAsync(file.Name);

    public async Task<FigureLocation?> SaveAsync(byte[] dump, FigureLocation? location, string suggestedName)
    {
        await BeforeSaving();
        var path = location?.LocalPath ?? $"{suggestedName}.sky";
        Files[path] = dump;
        return new FigureLocation(path, path, File: null);
    }
}
