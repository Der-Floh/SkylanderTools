using SkylanderTools.Common.Avalonia.Data.Settings;

namespace SkylanderTools.Common.Avalonia.Repository.SettingsRepo;

public interface ISettingsRepository
{
    /// <summary>Loads the stored settings, or the defaults when none are stored.</summary>
    /// <exception cref="InvalidDataException">The stored settings are damaged or were written by a newer version.</exception>
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
