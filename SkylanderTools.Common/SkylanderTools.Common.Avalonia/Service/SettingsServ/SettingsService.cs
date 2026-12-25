using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Repository.SettingsRepo;

namespace SkylanderTools.Common.Avalonia.Service.SettingsServ;

public sealed class SettingsService(ISettingsRepository repository, ILogger<SettingsService> logger) : ISettingsService
{
    private static readonly TimeSpan SaveDelay = TimeSpan.FromMilliseconds(500);

    private readonly SemaphoreSlim _saving = new(1, 1);
    private CancellationTokenSource _delay = new();
    private bool _isStored = true;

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
        _isStored = false;

        _delay.Cancel();
        _delay = new CancellationTokenSource();
        _ = SaveLaterAsync(_delay.Token);
    }

    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        _delay.Cancel();
        await SaveAsync(cancellationToken).ConfigureAwait(false);
    }

    private async Task SaveLaterAsync(CancellationToken cancellationToken)
    {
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
        await _saving.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_isStored)
                return;

            _isStored = true;
            await repository.SaveAsync(Current, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(ex, "The settings could not be stored");
        }
        finally
        {
            _saving.Release();
        }
    }
}
