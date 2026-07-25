using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;

using SkylanderTools.Common.Portal;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

public partial class MainViewModel
{
    private bool _hasConnectedSincePortalModeEnabled;

    /// <summary>Whether any USB driver is available on this platform - false on the browser build,
    /// which has no USB access at all.</summary>
    public bool IsPortalSupported => _portalService.IsSupported;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PickFileCommand))]
    public partial bool IsPortalMode { get; set; }

    partial void OnIsPortalModeChanged(bool value)
    {
        if (!value)
            return;

        ClearFigure();

        _hasConnectedSincePortalModeEnabled = false;

        _portalService.Resync();
        _portalService.Start();
    }

    private void OnPortalFigureChanged(object? sender, PortalFigureChangedEventArgs e)
        => Dispatcher.UIThread.Post(() => HandlePortalFigureChanged(e));

    private void OnPortalConnectionChanged(object? sender, bool connected)
        => Dispatcher.UIThread.Post(() => HandlePortalConnectionChanged(connected));

    private void HandlePortalConnectionChanged(bool connected)
    {
        if (connected)
        {
            _hasConnectedSincePortalModeEnabled = true;
            return;
        }

        if (!IsPortalMode)
            return; // only relevant while the user is actually trying to use Portal Mode

        if (_hasConnectedSincePortalModeEnabled)
        {
            _notificationService.ShowWarning("The portal was disconnected.");
        }
        else
        {
            _notificationService.ShowWarning("No Portal of Power found - connect one and try again.");
            IsPortalMode = false;
        }
    }

    private void HandlePortalFigureChanged(PortalFigureChangedEventArgs e)
    {
        if (!IsPortalMode)
            return;

        if (e.Dump is null)
        {
            ClearFigure();
            return;
        }

        ApplyFigureFromPortal(e.Dump);
    }

    private void ClearFigure()
    {
        _session.Clear();
        Figure?.PropertyChanged -= OnFigurePropertyChanged;
        Figure = null;
    }

    private void ApplyFigureFromPortal(byte[] rawDump)
    {
        _session.FilePath = null;
        _session.SetStorageFile(null);

        try
        {
            if (_serializer.Deserialize(rawDump) is not SkylanderFile file)
            {
                _notificationService.ShowWarning("This figure type cannot be edited (no stats).");
                return;
            }

            _session.CaptureBaseline(file);
            ApplyFigure(file);
        }
        catch (Exception ex)
        {
            _notificationService.ShowError($"Failed to read figure from portal: {ex.Message}");
        }
    }
}
