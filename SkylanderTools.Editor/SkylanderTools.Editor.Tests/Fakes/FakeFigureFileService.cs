using Avalonia.Platform.Storage;

using SkylanderTools.Editor.Service.FigureFileServ;

namespace SkylanderTools.Editor.Tests.Fakes;

/// <summary>Keeps files in memory.</summary>
internal sealed class FakeFigureFileService : IFigureFileService
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public IReadOnlyList<string> PickedPaths { get; set; } = [];

    public Func<Task> BeforeSaving { get; set; } = () => Task.CompletedTask;

    /// <summary>The folder that the user picks for a copy, or <see langword="null"/> to cancel.</summary>
    public string? ExportFolder { get; set; } = "copies";

    public bool IsFigureFile(string fileName) => fileName.EndsWith(".sky", StringComparison.Ordinal);

    public async Task<IReadOnlyList<FigureFile>> PickAsync(bool allowMultiple) => await Task.WhenAll(PickedPaths.Select(ReadAsync));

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

    public async Task<FigureLocation?> ExportAsync(byte[] dump, FigureLocation? location, string suggestedName)
    {
        await BeforeSaving();
        if (ExportFolder is null)
            return null;

        var name = location?.Name ?? $"{suggestedName}.sky";
        var path = $"{ExportFolder}/{name}";
        Files[path] = dump;
        return new FigureLocation(name, path, File: null);
    }
}
