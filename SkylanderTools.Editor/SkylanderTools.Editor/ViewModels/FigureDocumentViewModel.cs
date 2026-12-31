using System.Collections.ObjectModel;
using System.ComponentModel;

using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.ClipboardServ;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Service.FigureCatalogServ;
using SkylanderTools.Editor.Service.FigureFileServ;
using SkylanderTools.Editor.ViewModels.Editors;

namespace SkylanderTools.Editor.ViewModels;

/// <summary>The open figures: loads one from a file or all that stand on a physical portal, and saves the one that is shown.</summary>
public sealed partial class FigureDocumentViewModel : ViewModelBase
{
    private readonly ISkyFileSerializer _serializer;
    private readonly IFigureFileService _fileService;
    private readonly IFigureCatalogService _catalog;
    private readonly IFigureEditorFactory _editorFactory;
    private readonly ILauncherService _launcher;
    private readonly IClipboardService _clipboard;
    private readonly IDialogService _dialogs;
    private readonly IPortalConnectionService _portalService;
    private readonly bool _canPickFiles;

    /// <summary>Raised when a figure was opened while there was none, or in place of the others.</summary>
    public event Action? Opened;

    /// <summary>The figures that are open: the one from a file, or those on the portal.</summary>
    public ObservableCollection<OpenFigureViewModel> Figures { get; } = [];

    /// <summary>The figure that is shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Figure), nameof(HasBothHalves), nameof(Info), nameof(Editor), nameof(HasFigure), nameof(HasChanges), nameof(LocationText), nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(ResetCommand), nameof(ExportCommand))]
    public partial OpenFigureViewModel? Current { get; set; }

    /// <summary>The content of the figure that is shown, or of the first half of a SWAP Force figure.</summary>
    public SkyFile? Figure => Current?.Sessions[0].Figure;

    /// <summary>Whether the figure that is shown consists of both halves of a SWAP Force figure.</summary>
    public bool HasBothHalves => Current?.Sessions.Count > 1;

    /// <summary>The identity of the figure that is shown.</summary>
    public FigureInfo? Info => Current?.Info;

    /// <summary>The editor of the figure that is shown, or <see langword="null"/> if it has nothing to edit.</summary>
    public FigureEditorViewModel? Editor => Current?.Editor;

    /// <summary>Whether a figure is open.</summary>
    public bool HasFigure => Current is not null;

    /// <summary>Whether there are several figures to switch between.</summary>
    public bool HasSeveralFigures => Figures.Count > 1;

    /// <summary>Whether the figure that is shown differs from its last saved state.</summary>
    public bool HasChanges => Current?.HasChanges == true;

    /// <summary>Whether any of the open figures differs from its last saved state.</summary>
    public bool HasUnsavedChanges => Figures.Any(figure => figure.HasChanges);

    /// <summary>Where the figure is stored, and whether that lacks its latest changes.</summary>
    public string? LocationText
    {
        get
        {
            if (Current is null)
                return null;

            var place = string.Join(" and ", Current.Sessions.Select(session => session.Location?.Name ?? PortalText).Distinct());
            return HasChanges ? $"{place} · not saved yet" : place;
        }
    }

    /// <summary>The path of the figure's files, or the state of the portal.</summary>
    public string? StatusText
    {
        get
        {
            if (IsPortalMode)
                return IsPortalConnected ? "Portal connected" : "Looking for a portal…";
            return Current is null ? null : string.Join(" · ", Current.Sessions.Select(session => session.Location?.LocalPath ?? session.Location?.Name).OfType<string>());
        }
    }

    private bool CanPickFile => _canPickFiles && !IsPortalMode;

    /// <summary>Creates the view model.</summary>
    public FigureDocumentViewModel(
        AppInfo app,
        ISkyFileSerializer serializer,
        IFigureFileService fileService,
        IFigureCatalogService catalog,
        IFigureEditorFactory editorFactory,
        ILauncherService launcher,
        IClipboardService clipboard,
        IDialogService dialogs,
        IPortalConnectionService portalService,
        INotificationService notificationService,
        ILogger<FigureDocumentViewModel> logger) : base(notificationService, logger)
    {
        _serializer = serializer;
        _fileService = fileService;
        _catalog = catalog;
        _editorFactory = editorFactory;
        _launcher = launcher;
        _clipboard = clipboard;
        _dialogs = dialogs;
        _portalService = portalService;
        _canPickFiles = app.OpensFiles;

        Figures.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasSeveralFigures));
        _portalService.FiguresChanged += OnPortalFiguresChanged;
        _portalService.ConnectionChanged += OnPortalConnectionChanged;
    }

    /// <summary>Opens the figure file at a path, or the files of both halves of a SWAP Force figure.</summary>
    public Task OpenAsync(params IReadOnlyList<string> paths)
        => RunGuardedAsync(async () => await OpenAsync(await Task.WhenAll(paths.Select(_fileService.ReadAsync))));

    /// <summary>Opens files that were dropped onto the app.</summary>
    public Task OpenAsync(IReadOnlyList<IStorageFile> files) => RunGuardedAsync(async () =>
    {
        if (IsPortalMode)
            Notifications.ShowWarning("Portal mode is on. Turn it off to open a file.");
        else
            await OpenAsync(await Task.WhenAll(files.Select(_fileService.ReadAsync)));
    });

    /// <summary>Whether a file with this name can be opened.</summary>
    public bool CanOpen(string fileName) => _fileService.IsFigureFile(fileName);

    /// <summary>Closes the open figures, whose unsaved changes are lost.</summary>
    public void Close() => CloseAll();

    /// <summary>Asks whether unsaved changes can be dropped, if there are any.</summary>
    /// <returns>Whether nothing stands in the way of closing the figures.</returns>
    public async Task<bool> ConfirmCloseAsync()
    {
        var changed = Figures.Where(figure => figure.HasChanges).Select(figure => figure.Info.Name).ToList();
        return changed.Count == 0 || await _dialogs.ConfirmAsync(
            "Discard your changes?",
            $"{string.Join(" and ", changed)} {(changed.Count == 1 ? "has" : "have")} changes that aren't saved yet.",
            "Discard");
    }

    [RelayCommand(CanExecute = nameof(CanPickFile))]
    private Task PickFile() => RunGuardedAsync(async () =>
    {
        if (await _fileService.PickAsync(allowMultiple: true) is { Count: > 0 } files)
            await OpenAsync(files);
    }, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(CanPickFile))]
    private Task PickMissingHalf() => RunGuardedAsync(async () =>
    {
        if (Current is not { MissingHalf: { } missing } figure || await _fileService.PickAsync(allowMultiple: false) is not [var file])
            return;

        var session = Open(file);
        if (figure.IsMissing(session.Half))
        {
            figure.Add(session);
            return;
        }

        session.Dispose();
        Notifications.ShowWarning($"{file.Location.Name} isn't the {missing.ToString().ToLowerInvariant()} half of a SWAP Force figure.");
    }, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private void Reset() => Current?.Reset();

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private Task Save() => RunGuardedAsync(SaveAsync, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(HasFigure))]
    private Task Export() => RunGuardedAsync(ExportAsync, browserFireAndForget: true);

    [RelayCommand]
    private Task CopyWebCode(string webCode) => RunGuardedAsync(async () =>
    {
        await _clipboard.SetTextAsync(webCode);
        Notifications.ShowSuccess("The web code is on the clipboard.", "Copied");
    });

    private async Task OpenAsync(IReadOnlyList<FigureFile> files)
    {
        var sessions = files.Select(Open).ToList();
        if (sessions is not [_] and not [{ Half.Half: SwapForceHalf.Top }, { Half.Half: SwapForceHalf.Bottom }] and not [{ Half.Half: SwapForceHalf.Bottom }, { Half.Half: SwapForceHalf.Top }])
            Notifications.ShowWarning("Only the two halves of a SWAP Force figure can be opened together.");
        else if (await ConfirmCloseAsync())
        {
            CloseAll();
            sessions.ForEach(Add);
            return;
        }
        sessions.ForEach(session => session.Dispose());
    }

    private FigureSession Open(FigureFile file) => new(_serializer, _catalog, _editorFactory, file);

    private void Add(FigureSession session)
    {
        if (session.Half is { } half && FindMissingHalf(half) is { } other)
        {
            other.Add(session);
            return;
        }

        var figure = new OpenFigureViewModel(session, _catalog);
        figure.PropertyChanged += OnFigureChanged;
        DescribeMissingHalf(figure);
        Figures.Add(figure);
        if (Figures.Count > 1)
            return;

        Current = figure;
        Opened?.Invoke();
    }

    // The chips don't tell which halves are stuck together. Those of one character most likely are, and otherwise those that were put on the
    // portal one after the other.
    private OpenFigureViewModel? FindMissingHalf(SkylanderEntry half)
        => Figures.Reverse().Where(figure => figure.IsMissing(half)).OrderByDescending(figure => figure.IsSameCharacter(half))
            .FirstOrDefault(figure => figure.IsSameCharacter(half) || !_unreadHalves.Any(other => figure.IsMissing(other) && figure.IsSameCharacter(other)));

    private void Remove(OpenFigureViewModel figure)
    {
        if (Current == figure)
            Current = Figures.SkipWhile(other => other != figure).Skip(1).FirstOrDefault() ?? Figures.TakeWhile(other => other != figure).LastOrDefault();
        Figures.Remove(figure);
        figure.PropertyChanged -= OnFigureChanged;
        figure.Dispose();
    }

    private void CloseAll()
    {
        Current = null;
        foreach (var figure in Figures.ToList())
            Remove(figure);
    }

    private Task SaveAsync()
    {
        // Editing goes on while a save is running, so only the state from its start counts as saved.
        var saves = Current!.Sessions.Where(session => session.HasChanges).Select(session => (session, session.CreateSnapshot())).ToList();
        return IsPortalMode ? SaveToPortalAsync(saves) : SaveToFilesAsync(saves);
    }

    private async Task SaveToFilesAsync(IReadOnlyList<(FigureSession Session, SkyFile Snapshot)> saves)
    {
        List<string> names = [];
        string? newFile = null;
        foreach (var (session, snapshot) in saves)
        {
            var isNew = session.Location is null;
            var dump = _serializer.Serialize(snapshot);
            if (await _fileService.SaveAsync(dump, session.Location, GetFileName(session, snapshot)) is not { } location)
                break;

            session.Location = location;
            session.MarkSaved(snapshot, dump);
            UpdateLocation();
            names.Add(isNew ? location.LocalPath ?? location.Name : location.Name);
            newFile ??= isNew ? location.LocalPath : null;
        }

        if (names.Count > 0)
            Notifications.ShowSuccess($"Saved {(newFile is null ? string.Empty : "to ")}{string.Join(" and ", names)}", "Saved", newFile is null ? null : () => _launcher.RevealFileAsync(newFile));
    }

    private async Task ExportAsync()
    {
        // The figure can be taken off the portal while the user picks a place, so its content has to be read before.
        List<FigureLocation> copies = [];
        foreach (var (dump, location, name) in Current!.Sessions.Select(CreateExport).ToList())
        {
            if (await _fileService.ExportAsync(dump, location, name) is not { } copy)
                break;

            copy.File?.Dispose();
            copies.Add(copy);
        }

        if (copies.Count > 0)
            Notifications.ShowSuccess(string.Join(" and ", copies.Select(copy => copy.LocalPath ?? copy.Name)), "Exported to", copies[0].LocalPath is { } path ? () => _launcher.RevealFileAsync(path) : null);
    }

    private (byte[] Dump, FigureLocation? Location, string Name) CreateExport(FigureSession session)
    {
        var snapshot = session.CreateSnapshot();
        return (_serializer.Serialize(snapshot), session.Location, GetFileName(session, snapshot));
    }

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OpenFigureViewModel.HasChanges))
            OnPropertyChanged(nameof(HasUnsavedChanges));
        if (e.PropertyName == nameof(OpenFigureViewModel.Editor))
            DescribeMissingHalf((OpenFigureViewModel)sender!);
        if (sender != Current)
            return;

        switch (e.PropertyName)
        {
            case nameof(OpenFigureViewModel.Info):
                OnPropertyChanged(nameof(Info));
                break;
            case nameof(OpenFigureViewModel.Editor):
                OnPropertyChanged(nameof(Figure));
                OnPropertyChanged(nameof(HasBothHalves));
                OnPropertyChanged(nameof(Editor));
                UpdateLocation();
                break;
            case nameof(OpenFigureViewModel.HasChanges):
                OnPropertyChanged(nameof(HasChanges));
                UpdateLocation();
                SaveCommand.NotifyCanExecuteChanged();
                ResetCommand.NotifyCanExecuteChanged();
                break;
        }
    }

    private void UpdateLocation()
    {
        OnPropertyChanged(nameof(LocationText));
        OnPropertyChanged(nameof(StatusText));
    }

    private void DescribeMissingHalf(OpenFigureViewModel figure)
    {
        if (figure.Editor is SwapForceEditorViewModel editor)
            editor.MissingHalf = figure.MissingHalf is not { } missing ? null
                : figure.NextHalf is null ? CreateMissingHalf(missing)
                : new MissingHalfViewModel($"Reading the {missing.ToString().ToLowerInvariant()} half…");
    }

    private MissingHalfViewModel CreateMissingHalf(SwapForceHalf missing) => (missing, IsPortalMode, IsReadingPortal) switch
    {
        (_, true, true) => new("Reading the other figure on the portal…"),
        (SwapForceHalf.Top, true, _) => new("Only the bottom half is on the portal. Level, gold, hat and quests are stored in the top half: put it on as well to see them."),
        (_, true, _) => new("Only the top half is on the portal. Put the bottom half on as well to see its upgrades."),
        (SwapForceHalf.Top, _, _) => CreatePickableHalf("This is only the bottom half. Level, gold, hat and quests are stored in the top half.", "Open the top half"),
        _ => CreatePickableHalf("This is only the top half. The bottom half has upgrades of its own.", "Open the bottom half"),
    };

    private MissingHalfViewModel CreatePickableHalf(string text, string pickLabel)
        => _canPickFiles ? new(text, pickLabel, PickMissingHalfCommand) : new(text);

    private static string GetFileName(FigureSession session, SkyFile snapshot)
    {
        var nickname = snapshot switch
        {
            SkylanderFile skylander => skylander.Nickname,
            CreationCrystalFile crystal => crystal.Nickname,
            _ => null,
        };
        if (string.IsNullOrWhiteSpace(nickname))
            return session.Info.Name;
        return session.Half is { } half ? $"{nickname} ({half.Half})" : nickname;
    }
}
