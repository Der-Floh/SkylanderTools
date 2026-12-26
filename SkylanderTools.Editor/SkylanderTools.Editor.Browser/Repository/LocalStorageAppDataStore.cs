using System.Runtime.InteropServices.JavaScript;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;
using SkylanderTools.Editor.Browser.Interop;

namespace SkylanderTools.Editor.Browser.Repository;

/// <summary>Keeps the documents in the browser. Every call finishes at once, as the app can't wait for its settings while it starts.</summary>
internal sealed class LocalStorageAppDataStore(AppInfo app) : IAppDataStore
{
    public Task<byte[]?> ReadAsync(string key, CancellationToken cancellationToken = default)
        => Run(() => LocalStorage.GetItem(GetStorageKey(key)) is { } content ? Convert.FromBase64String(content) : null);

    public Task WriteAsync(string key, ReadOnlyMemory<byte> content, CancellationToken cancellationToken = default)
        => Run<object?>(() =>
        {
            LocalStorage.SetItem(GetStorageKey(key), Convert.ToBase64String(content.Span));
            return null;
        });

    // Websites of the same address share one storage.
    private string GetStorageKey(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        return $"{app.PackageName}/{key}";
    }

    private static Task<T> Run<T>(Func<T> access)
    {
        try
        {
            return Task.FromResult(access());
        }
        catch (JSException ex)
        {
            return Task.FromException<T>(new IOException($"The browser's storage is not available: {ex.Message}", ex));
        }
        catch (FormatException ex)
        {
            return Task.FromException<T>(new InvalidDataException("The document in the browser's storage is damaged.", ex));
        }
    }
}
