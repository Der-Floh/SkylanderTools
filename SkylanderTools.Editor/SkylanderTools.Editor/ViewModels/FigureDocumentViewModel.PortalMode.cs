using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Common.Portal;

namespace SkylanderTools.Editor.ViewModels;

/// <content>Portal Mode: opens whichever figures stand on a physical portal and saves to them.</content>
public sealed partial class FigureDocumentViewModel
{
    private bool _wasPortalFound;

    /// <summary>Whether the figures come from a physical portal.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PortalText), nameof(LocationText), nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(PickFileCommand))]
    public partial bool IsPortalMode { get; set; }

    /// <summary>Whether Portal Mode is connected to a portal.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial bool IsPortalConnected { get; private set; }

    /// <summary>Whether there is a figure on the portal that couldn't be read yet.</summary>
    [ObservableProperty]
    public partial bool IsReadingPortal { get; private set; }

    /// <summary>Where figures are that don't come from a file. They stay open after Portal Mode.</summary>
    public string PortalText => IsPortalMode ? "On the portal" : "From the portal";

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
        IsReadingPortal = false;
        _wasPortalFound = false;
        if (value)
            _portalService.Start();
        else
            _ = RunGuardedAsync(_portalService.StopAsync);
    }

    private void OnPortalFiguresChanged(object? sender, PortalFiguresChangedEventArgs e)
        => Dispatcher.UIThread.Post(() => HandlePortalFigures(e));

    private void OnPortalConnectionChanged(object? sender, bool isConnected)
        => Dispatcher.UIThread.Post(() => HandlePortalConnection(isConnected));

    private void HandlePortalFigures(PortalFiguresChangedEventArgs portal)
    {
        if (!IsPortalMode)
            return;

        IsReadingPortal = portal.IsReading;
        foreach (var figure in Figures.Where(figure => !portal.Figures.Any(figure.Session.IsFrom)).ToList())
        {
            if (figure.HasChanges)
                Notifications.ShowWarning($"{figure.Info.Name} is no longer on the portal, so its changes weren't saved.");
            Remove(figure);
        }

        foreach (var figure in portal.Figures.Where(figure => !Figures.Any(open => open.Session.IsFrom(figure))).ToList())
            Add(new FigureSession(_serializer, _catalog, _editorFactory, figure));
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
                CloseAll();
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
        var result = await _portalService.WriteFigureAsync(session.PortalFigure!, dump);
        if (!result.Success)
        {
            Notifications.ShowError(result.FailureReason ?? "The figure could not be written.");
            return;
        }

        session.MarkSaved(snapshot, dump);
        Notifications.ShowSuccess($"Figure written to the portal in {result.ElapsedMilliseconds / 1000.0:0.0}s.", "Saved");
    }
}
