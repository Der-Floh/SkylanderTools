using Avalonia.Controls.Notifications;
using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Utilities;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Editor.Gui.Core.Utilities;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

public partial class MainViewModel
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool IsSaving { get; set; }

    private bool CanSave => HasChanges && !IsSaving;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private Task Save() => RunGuardedAsync(() => IsPortalMode ? SaveToPortalAsync() : SaveToFileAsync(), browserFireAndForget: true);

    private Task SaveToFileAsync()
        => PlatformInfo.IsBrowser ? SaveViaPickerAsync() : SaveToLocalPathAsync();

    private async Task SaveToLocalPathAsync()
    {
        if (Figure is null)
            return;

        IsSaving = true;
        try
        {
            var isNewPath = _session.FilePath is null;
            var path = _session.FilePath ?? SkyFileSavePathResolver.BuildDownloadsSavePath(Figure);

            var bytes = SerializeCurrentFigure();
            // File.WriteAllBytesAsync isn't on netstandard2.0, so offload the sync write to keep the UI thread free.
            await Task.Run(() => File.WriteAllBytes(path, bytes));
            _session.FilePath = path;

            CommitSavedState();

            if (isNewPath)
            {
                _notificationService.ShowNotification(new Notification
                {
                    Title = "Save Success",
                    Type = NotificationType.Success,
                    Message = $"Saved to {path}",
                    OnClick = () => FileReveal.RevealInFileManager(path)
                });
            }
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task SaveViaPickerAsync()
    {
        if (Figure is null)
            return;

        var bytes = _serializer.Serialize(Figure, SkyFileFormat.NFC);
        _logger.LogDebug("SaveViaPickerAsync: {ByteCount} bytes serialized, tracked storage file: {TrackedFile}",
            bytes.Length, _session.StorageFile?.Name ?? "(none)");

        if (_session.StorageFile is not null && await TryWriteAsync(_session.StorageFile, bytes))
        {
            CommitSavedState();
            _logger.LogDebug("SaveViaPickerAsync: write-back to tracked file succeeded, showing success notification");
            _notificationService.ShowSuccess("Save Success");
            return;
        }

        if (!_storageService.CanSaveFiles)
        {
            _logger.LogWarning("SaveViaPickerAsync: StorageProvider.CanSave is false, aborting");
            _notificationService.ShowWarning("Saving isn't supported in this environment.");
            return;
        }

        _logger.LogDebug("SaveViaPickerAsync: opening save file picker");
        var file = await _storageService.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save Skylander File",
            SuggestedFileName = _session.StorageFile?.Name ?? SkyFileSavePathResolver.BuildSuggestedFileName(Figure),
            FileTypeChoices = [SkyFilePickerType],
        });

        if (file is null)
        {
            _logger.LogDebug("SaveViaPickerAsync: save file picker returned null (user cancelled)");
            return;
        }

        if (!await TryWriteAsync(file, bytes))
        {
            _logger.LogWarning("SaveViaPickerAsync: TryWriteAsync failed for freshly picked file {FileName}", file.Name);
            _notificationService.ShowError("Failed to save the file.");
            return;
        }

        _session.SetStorageFile(file);
        CommitSavedState();
        _logger.LogDebug("SaveViaPickerAsync: wrote to freshly picked file {FileName}", file.Name);
        _notificationService.ShowSuccess("Save Success", $"Saved to {file.Name}");
    }

    private async Task<bool> TryWriteAsync(IStorageFile file, byte[] bytes)
    {
        Stream? stream = null;
        try
        {
            stream = await file.OpenWriteAsync();
            _logger.LogDebug("TryWriteAsync: opened write stream for {FileName}, runtime type={StreamType}, CanWrite={CanWrite}, CanSeek={CanSeek}",
                file.Name, stream.GetType().FullName, stream.CanWrite, stream.CanSeek);

            // Without this, new content shorter than what was previously written would leave the old
            // content's trailing bytes in place.
            stream.SetLength(0);
            await stream.WriteAsync(bytes, 0, bytes.Length);
            _logger.LogDebug("TryWriteAsync: WriteAsync completed for {FileName} ({ByteCount} bytes)", file.Name, bytes.Length);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TryWriteAsync: failed to write to {FileName}", file.Name);
            return false;
        }
        finally
        {
            if (stream is not null)
                await DisposeStreamAsync(stream, file.Name);
        }
    }

    // Browser write streams only commit inside DisposeAsync(); ns2.0's Stream lacks it statically,
    // so invoke it dynamically when the runtime stream has one, else fall back to sync Dispose().
    private async Task DisposeStreamAsync(Stream stream, string fileName)
    {
        var disposeAsyncMethod = stream.GetType().GetMethod("DisposeAsync", Type.EmptyTypes);
        try
        {
            if (disposeAsyncMethod is not null)
            {
                _logger.LogDebug("DisposeStreamAsync: awaiting DisposeAsync() for {FileName}", fileName);
                await ((dynamic)stream).DisposeAsync();
                _logger.LogDebug("DisposeStreamAsync: DisposeAsync() completed for {FileName}", fileName);
            }
            else
            {
                _logger.LogDebug("DisposeStreamAsync: no DisposeAsync() found, calling sync Dispose() for {FileName}", fileName);
                stream.Dispose();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DisposeStreamAsync: disposing the write stream for {FileName} threw", fileName);
        }
    }

    private async Task SaveToPortalAsync()
    {
        if (Figure is null)
            return;

        IsSaving = true;
        try
        {
            var bytes = SerializeCurrentFigure();
            var result = await _portalService.WriteCurrentFigureAsync(bytes);

            if (!result.Success)
                throw new InvalidOperationException(result.FailureReason ?? "Unknown error while writing to the portal.");

            CommitSavedState();
            _notificationService.ShowSuccess("Save Success", $"Figure written to the portal in {result.ElapsedMilliseconds / 1000.0:0.0}s.");
        }
        finally
        {
            IsSaving = false;
        }
    }

    // Lets the active editor apply any save-time transforms (e.g. a trap's cache push) to the figure
    // right before it is serialized. PrepareForSave is idempotent, so a cancelled picker is harmless.
    private byte[] SerializeCurrentFigure()
    {
        Editor?.PrepareForSave();
        return _serializer.Serialize(Figure!, SkyFileFormat.NFC);
    }

    private void CommitSavedState()
    {
        _session.CaptureBaseline(Figure!);
        NotifyChangeState();
    }
}
