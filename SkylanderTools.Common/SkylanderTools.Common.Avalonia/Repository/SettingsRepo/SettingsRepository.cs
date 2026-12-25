using System.Text.Json;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Repository.AppDataRepo;

namespace SkylanderTools.Common.Avalonia.Repository.SettingsRepo;

public sealed class SettingsRepository(IAppDataStore store) : ISettingsRepository
{
    public const string StorageKey = "settings.json";

    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default)
    {
        var content = await store.ReadAsync(StorageKey, cancellationToken).ConfigureAwait(false);
        return content is null ? new AppSettings() : Deserialize(content);
    }

    public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return store.WriteAsync(StorageKey, JsonSerializer.SerializeToUtf8Bytes(settings, SettingsJsonContext.Default.AppSettings), cancellationToken);
    }

    private static AppSettings Deserialize(byte[] content)
    {
        AppSettings? settings;
        try
        {
            settings = JsonSerializer.Deserialize(content, SettingsJsonContext.Default.AppSettings);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The stored settings are damaged.", ex);
        }

        return settings switch
        {
            null => throw new InvalidDataException("The stored settings are empty."),
            { SchemaVersion: > AppSettings.CurrentSchemaVersion } => throw new InvalidDataException("The stored settings were written by a newer version."),
            _ => settings,
        };
    }
}
