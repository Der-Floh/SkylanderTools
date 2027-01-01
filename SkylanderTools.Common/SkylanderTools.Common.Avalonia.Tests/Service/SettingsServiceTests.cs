using System.Text;

using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Repository.SettingsRepo;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.Testing;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Service;

public sealed class SettingsServiceTests
{
    private readonly MemoryAppDataStore _store = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Changes_AreThereAfterTheNextStart()
    {
        var settings = Create();
        settings.Change(current => current.Appearance.Theme = AppTheme.Dark);
        settings.Change(current => current.Window.Placement = new WindowPlacement { X = 5, Y = 6, Width = 700, Height = 500, IsMaximized = true });
        settings.Change(current => current.Portal = new PortalPlacement(IsBelow: true, Width: 500, PlaceSize: 120));
        await settings.FlushAsync(Token);

        var reloaded = Create();
        await reloaded.LoadAsync(Token);

        Assert.Equal(AppTheme.Dark, reloaded.Current.Appearance.Theme);
        Assert.Equal(new WindowPlacement { X = 5, Y = 6, Width = 700, Height = 500, IsMaximized = true }, reloaded.Current.Window.Placement);
        Assert.Equal(new PortalPlacement(IsBelow: true, Width: 500, PlaceSize: 120), reloaded.Current.Portal);
    }

    [Theory]
    [InlineData("""{"schemaVersion":1}""", false)]
    [InlineData("""{"schemaVersion":1,"portal":{"isBelow":true}}""", true)]
    public async Task SettingsThatAnOlderVersionDidNotKnow_HaveTheirDefaults(string content, bool isBelow)
    {
        _store.Documents[SettingsRepository.StorageKey] = Encoding.UTF8.GetBytes(content);
        var settings = Create();

        await settings.LoadAsync(Token);

        Assert.Equal(new PortalPlacement(isBelow, Width: 392, PlaceSize: 90), settings.Current.Portal);
    }

    [Fact]
    public async Task Changes_AreStoredByThemselvesAfterAMoment()
    {
        Create().Change(current => current.Update.CheckAtStart = false);

        for (var attempt = 0; attempt < 100 && _store.Documents.Count == 0; attempt++)
            await Task.Delay(50, Token);

        Assert.Contains("\"checkAtStart\": false", Encoding.UTF8.GetString(_store.Documents[SettingsRepository.StorageKey]));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("""{"schemaVersion":999}""")]
    [InlineData("""{"appearance":{"theme":"Purple"}}""")]
    public async Task UnusableSettings_AreReplacedByTheDefaults(string content)
    {
        _store.Documents[SettingsRepository.StorageKey] = Encoding.UTF8.GetBytes(content);
        var settings = Create();

        await settings.LoadAsync(Token);

        Assert.Equal(AppTheme.System, settings.Current.Appearance.Theme);
        Assert.True(settings.Current.Update.CheckAtStart);
    }

    [Fact]
    public async Task Flush_WithoutAChange_StoresNothing()
    {
        await Create().FlushAsync(Token);

        Assert.Empty(_store.Documents);
    }

    private SettingsService Create() => new(new SettingsRepository(_store), NullLogger<SettingsService>.Instance);
}
