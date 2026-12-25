using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Repository.SettingsRepo;

namespace SkylanderTools.Common.Avalonia.Service.SettingsServ;

public sealed class SettingsService(ISettingsRepository repository, ILogger<SettingsService> logger) : ISettingsService
{
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private CancellationTokenSource? _pendingSave;
    private Task _lastSave = Task.CompletedTask;

    public AppSettings Current { get; private set; } = new();

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Current = await repository.LoadAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The settings could not be loaded, so the defaults are used");
        }
    }

    public void Change(Action<AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        change(Current);

        _pendingSave?.Cancel();
        _pendingSave = new CancellationTokenSource();
        _lastSave = SaveLaterAsync(_lastSave, _pendingSave.Token);
    }

    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        if (_pendingSave is null)
            return;

        await _pendingSave.CancelAsync().ConfigureAwait(false);
        _pendingSave = null;
        await _lastSave.ConfigureAwait(false);
        await SaveAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SaveLaterAsync(Task previousSave, CancellationToken cancellationToken)
    {
        await previousSave.ConfigureAwait(false);
        try
        {
            await Task.Delay(SaveDelay, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return; // a later change is stored instead
        }
        await SaveAsync(CancellationToken.None).ConfigureAwait(false);
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await repository.SaveAsync(Current, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The settings could not be stored");
        }
    }
}
