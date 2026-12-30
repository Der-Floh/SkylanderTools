using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>Keeps the settings without storing them.</summary>
public sealed class FakeSettingsService : ISettingsService
{
    public AppSettings Current { get; } = new();

    public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public void Change(Action<AppSettings> change) => change(Current);

    public Task FlushAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
