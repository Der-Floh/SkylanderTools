namespace SkylanderTools.Common.Avalonia.Repository.AppDataRepo;

/// <summary>Keeps every document as a file of one folder.</summary>
public sealed class FileSystemAppDataStore : IAppDataStore
{
    private const string TemporaryExtension = ".tmp";

    private readonly string _folder;

    public FileSystemAppDataStore(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        _folder = folder;
    }

    /// <summary>Keeps the documents of an app in the user's application data.</summary>
    // Without DoNotVerify, a folder that doesn't exist yet comes back as an empty path.
    public static FileSystemAppDataStore CreateFor(string packageName)
        => new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify), packageName));

    public async Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken = default)
    {
        var path = GetPath(key);
        return File.Exists(path) ? await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false) : null;
    }

    public async Task WriteAsync(string key, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
    {
        var path = GetPath(key);
        var temporaryPath = $"{path}.{Guid.NewGuid():N}{TemporaryExtension}";
        Directory.CreateDirectory(_folder);
        try
        {
            // Moving a complete file into place never leaves half a document behind, even when the app is killed.
            await File.WriteAllBytesAsync(temporaryPath, content, cancellationToken).ConfigureAwait(false);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private string GetPath(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return Path.GetFileName(key) == key
            ? Path.Combine(_folder, key)
            : throw new ArgumentException($"The key '{key}' must be a plain file name.", nameof(key));
    }
}
