namespace SkylanderTools.Common.Avalonia.Repository.AppDataRepo;

/// <summary>Private storage of the user for small named documents, such as the settings.</summary>
public interface IAppDataStore
{
    /// <summary>Returns the stored content, or <see langword="null"/> when nothing is stored under <paramref name="key"/>.</summary>
    Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken = default);

    Task WriteAsync(string key, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default);
}
