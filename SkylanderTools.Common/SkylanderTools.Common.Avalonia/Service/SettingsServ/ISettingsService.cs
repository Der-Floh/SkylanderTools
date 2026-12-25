using SkylanderTools.Common.Avalonia.Data.Settings;

namespace SkylanderTools.Common.Avalonia.Service.SettingsServ;

/// <summary>Holds the settings in use and stores them shortly after they were changed.</summary>
public interface ISettingsService
{
    AppSettings Current { get; }

    /// <summary>Loads the stored settings. The defaults stay in use when they can't be read.</summary>
    Task LoadAsync(CancellationToken cancellationToken = default);

    /// <summary>Changes the settings and stores them soon. Several changes in quick succession are stored at once.</summary>
    void Change(Action<AppSettings> change);

    /// <summary>Stores changes that still wait to be stored.</summary>
    Task FlushAsync(CancellationToken cancellationToken = default);
}
