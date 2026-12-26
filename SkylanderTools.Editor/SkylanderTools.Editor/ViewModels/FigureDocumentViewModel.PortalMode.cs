using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Portal;

namespace SkylanderTools.Editor.ViewModels;

/// <content>Portal Mode: shows whichever figure stands on a physical portal and saves to it.</content>
public sealed partial class FigureDocumentViewModel
{
    private bool _wasPortalFound;

    /// <summary>Whether the figure comes from a physical portal.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocationText), nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(PickFileCommand))]
    public partial bool IsPortalMode { get; set; }

    /// <summary>Whether Portal Mode is connected to a portal.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial bool IsPortalConnected { get; private set; }

    /// <summary>Whether this platform can talk to a portal at all.</summary>
    public bool IsPortalSupported => _portalService.IsSupported;

    [RelayCommand(CanExecute = nameof(IsPortalSupported))]
    private Task TogglePortalMode() => RunGuardedAsync(async () =>
    {
        if (IsPortalMode || await ConfirmCloseAsync())
            IsPortalMode = !IsPortalMode;
        else
            OnPropertyChanged(nameof(IsPortalMode)); // the button has already switched itself
    });

    partial void OnIsPortalModeChanged(bool value)
    {
        IsPortalConnected = false;
        _wasPortalFound = false;
        if (value)
            _portalService.Start();
        else
            _ = RunGuardedAsync(_portalService.StopAsync);
    }

    private void OnPortalFigureChanged(object? sender, PortalFigureChangedEventArgs e)
        => Dispatcher.UIThread.Post(() => HandlePortalFigure(e.Dump));

    private void OnPortalConnectionChanged(object? sender, bool isConnected)
        => Dispatcher.UIThread.Post(() => HandlePortalConnection(isConnected));

    private void HandlePortalFigure(byte[]? dump)
    {
        if (!IsPortalMode)
            return;

        if (dump is null)
            Close();
        else
            Open(dump, location: null);
    }

    private void HandlePortalConnection(bool isConnected)
    {
        if (!IsPortalMode)
            return;

        IsPortalConnected = isConnected;
        if (isConnected)
        {
            // Without a portal, the figure that is already open stays open.
            if (!_wasPortalFound)
                Close();
            _wasPortalFound = true;
        }
        else if (_wasPortalFound)
        {
            Notifications.ShowWarning("The portal was disconnected.");
        }
        else
        {
            Notifications.ShowWarning("No Portal of Power found - connect one and try again.");
            IsPortalMode = false;
        }
    }

    private async Task SaveToPortalAsync(FigureSession session, SkyFile snapshot)
    {
        var dump = _serializer.Serialize(snapshot, SkyFileFormat.NFC);
        var result = await _portalService.WriteCurrentFigureAsync(dump);
        if (!result.Success)
        {
            Notifications.ShowError(result.FailureReason ?? "The figure could not be written.");
            return;
        }

        MarkSaved(session, snapshot, dump);
        Notifications.ShowSuccess($"Figure written to the portal in {result.ElapsedMilliseconds / 1000.0:0.0}s.", "Saved");
    }
}
