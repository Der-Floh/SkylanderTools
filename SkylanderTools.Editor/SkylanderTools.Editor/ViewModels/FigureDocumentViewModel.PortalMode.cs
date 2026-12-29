using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Service.FigureCatalogServ;

namespace SkylanderTools.Editor.ViewModels;

/// <content>Portal Mode: opens whichever figures stand on a physical portal and saves to them.</content>
public sealed partial class FigureDocumentViewModel
{
    private bool _wasPortalFound;
    private IReadOnlyList<SkylanderEntry> _unreadHalves = [];

    /// <summary>Whether the figures come from a physical portal.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PortalText), nameof(LocationText), nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(PickFileCommand), nameof(PickMissingHalfCommand))]
    public partial bool IsPortalMode { get; set; }

    /// <summary>Whether Portal Mode is connected to a portal.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    public partial bool IsPortalConnected { get; private set; }

    /// <summary>Whether there is a figure on the portal that is still being read.</summary>
    [ObservableProperty]
    public partial bool IsReadingPortal { get; private set; }

    /// <summary>The figure on the portal that is being read, or <see langword="null"/> while it isn't known which one it is.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReadingText))]
    public partial FigureInfo? UnreadFigure { get; private set; }

    public string ReadingText => $"Reading {UnreadFigure?.Name ?? "the figure"}…";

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
        _wasPortalFound = false;
        SetUnreadFigures([]);
        AnnounceHalves();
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

        SetUnreadFigures(portal.Unread);
        foreach (var figure in Figures.ToList())
        {
            if (figure.Sessions.Where(session => !portal.Figures.Any(session.IsFrom)).ToList() is { Count: > 0 } sessions)
                TakeOff(figure, sessions);
        }

        foreach (var figure in portal.Figures.Where(figure => !Figures.SelectMany(open => open.Sessions).Any(session => session.IsFrom(figure))).ToList())
            Add(new FigureSession(_serializer, _catalog, _editorFactory, figure));
        AnnounceHalves();
    }

    private void SetUnreadFigures(IReadOnlyList<UnreadPortalFigure> figures)
    {
        var entries = figures.Select(figure => figure.Header).OfType<byte[]>().Select(_serializer.Identify).OfType<SkyObjectEntry>().ToList();
        _unreadHalves = [.. entries.OfType<SkylanderEntry>().Where(entry => entry.Half is not null)];
        UnreadFigure = entries switch
        {
            [] => null,
            [SkylanderEntry { Half: not null } half, ..] => _catalog.GetInfo(_unreadHalves.Aggregate(SwapForceFigure.From(half), (figure, other) => figure.With(other)), isCorrupted: false),
            [var entry, ..] => _catalog.GetInfo(entry),
        };
        IsReadingPortal = figures.Count > 0;
    }

    private void AnnounceHalves()
    {
        foreach (var figure in Figures)
        {
            figure.NextHalf = _unreadHalves.FirstOrDefault(half => FindMissingHalf(half) == figure);
            DescribeMissingHalf(figure);
        }
    }

    private void TakeOff(OpenFigureViewModel figure, IReadOnlyList<FigureSession> sessions)
    {
        var isWholeFigure = sessions.Count == figure.Sessions.Count;
        if (sessions.Any(session => session.HasChanges))
            Notifications.ShowWarning($"{(isWholeFigure ? figure.Info : sessions[0].Info).Name} is no longer on the portal, so its changes weren't saved.");
        if (isWholeFigure)
            Remove(figure);
        else
            figure.Remove(sessions[0]);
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

    private async Task SaveToPortalAsync(IReadOnlyList<(FigureSession Session, SkyFile Snapshot)> saves)
    {
        var milliseconds = 0L;
        foreach (var (session, snapshot) in saves)
        {
            var dump = _serializer.Serialize(snapshot, SkyFileFormat.NFC);
            var result = await _portalService.WriteFigureAsync(session.PortalFigure!, dump);
            if (!result.Success)
            {
                Notifications.ShowError(result.FailureReason ?? "The figure could not be written.");
                return;
            }

            session.MarkSaved(snapshot, dump);
            milliseconds += result.ElapsedMilliseconds;
        }
        Notifications.ShowSuccess($"Figure written to the portal in {milliseconds / 1000.0:0.0}s.", "Saved");
    }
}
