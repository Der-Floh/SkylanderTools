using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Keeps the documents of an app in memory, so that tests never touch the user's own.</summary>
public sealed class MemoryAppDataStore : IAppDataStore
{
    public Dictionary<string, byte[]> Documents { get; } = [];

    public Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult(Documents.GetValueOrDefault(key));

    public Task WriteAsync(string key, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
    {
        Documents[key] = content.ToArray();
        return Task.CompletedTask;
    }
}
