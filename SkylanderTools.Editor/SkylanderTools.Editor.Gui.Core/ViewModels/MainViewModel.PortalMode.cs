using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Portal;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

/// <content>Portal Mode: shows whichever figure stands on a physical portal and saves to it.</content>
public sealed partial class MainViewModel
{
    private bool _wasPortalConnected;

    /// <summary>Whether the figure comes from a physical portal.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PickFileCommand))]
    public partial bool IsPortalMode { get; set; }

    /// <summary>Whether this platform can talk to a portal at all.</summary>
    public bool IsPortalSupported => _portalService.IsSupported;

    /// <summary>What the button for Portal Mode does.</summary>
    public string PortalModeHint => IsPortalSupported
        ? "Toggle Portal Mode"
        : "Portal support isn't available in this build";

    partial void OnIsPortalModeChanged(bool value)
    {
        if (!value)
        {
            _ = RunGuardedAsync(_portalService.StopAsync);
            return;
        }

        _wasPortalConnected = false;
        _portalService.Start();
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
        {
            Close();
            return;
        }

        var figure = _serializer.Deserialize(dump);
        _session.Location = null;
        _session.MarkSaved(figure);
        Show(figure);
    }

    private void HandlePortalConnection(bool isConnected)
    {
        if (!IsPortalMode)
            return;

        if (isConnected)
        {
            // Without a portal, the figure that is already open stays open.
            if (!_wasPortalConnected)
                Close();
            _wasPortalConnected = true;
        }
        else if (_wasPortalConnected)
        {
            Notifications.ShowWarning("The portal was disconnected.");
        }
        else
        {
            Notifications.ShowWarning("No Portal of Power found - connect one and try again.");
            IsPortalMode = false;
        }
    }

    private async Task SaveToPortalAsync()
    {
        var figure = TakeSnapshot();
        var result = await _portalService.WriteCurrentFigureAsync(_serializer.Serialize(figure, SkyFileFormat.NFC));

        if (!result.Success)
        {
            Notifications.ShowError(result.FailureReason ?? "The figure could not be written.");
            return;
        }

        MarkSaved(figure);
        Notifications.ShowSuccess($"Figure written to the portal in {result.ElapsedMilliseconds / 1000.0:0.0}s.", "Save Success");
    }
}
