using System.Collections.ObjectModel;
using System.ComponentModel;

using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.ClipboardServ;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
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

    /// <summary>Raised when a figure was opened while there was none, or in place of the others.</summary>
    public event Action? Opened;

    /// <summary>The figures that are open: the one from a file, or those on the portal.</summary>
    public ObservableCollection<OpenFigureViewModel> Figures { get; } = [];

    /// <summary>The figure that is shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Figure), nameof(HasWebCode), nameof(Info), nameof(Editor), nameof(HasFigure), nameof(HasChanges), nameof(LocationText), nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand), nameof(ResetCommand), nameof(CopyWebCodeCommand))]
    public partial OpenFigureViewModel? Current { get; set; }

    /// <summary>The content of the figure that is shown.</summary>
    public SkyFile? Figure => Current?.Session.Figure;

    /// <summary>The identity of the figure that is shown.</summary>
    public FigureInfo? Info => Current?.Info;

    /// <summary>The editor of the figure that is shown, or <see langword="null"/> if it has nothing to edit.</summary>
    public FigureEditorViewModel? Editor => Current?.Editor;

    /// <summary>Whether a figure is open.</summary>
    public bool HasFigure => Current is not null;

    public bool HasWebCode => Figure?.HasWebCode == true;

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

            var place = Current.Session.Location?.Name ?? PortalText;
            return HasChanges ? $"{place} · not saved yet" : place;
        }
    }

    /// <summary>The path of the figure's file, or the state of the portal.</summary>
    public string? StatusText
    {
        get
        {
            if (IsPortalMode)
                return IsPortalConnected ? "Portal connected" : "Looking for a portal…";
            return Current?.Session.Location?.LocalPath ?? Current?.Session.Location?.Name;
        }
    }

    private bool CanPickFile => !IsPortalMode;

    /// <summary>Creates the view model.</summary>
    public FigureDocumentViewModel(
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

        Figures.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasSeveralFigures));
        _portalService.FiguresChanged += OnPortalFiguresChanged;
        _portalService.ConnectionChanged += OnPortalConnectionChanged;
    }

    /// <summary>Opens the figure file at <paramref name="path"/>.</summary>
    public Task OpenAsync(string path)
        => RunGuardedAsync(async () => await OpenAsync(await _fileService.ReadAsync(path)));

    /// <summary>Opens a figure file that was dropped onto the app.</summary>
    public Task OpenAsync(IStorageFile file) => RunGuardedAsync(async () =>
    {
        if (IsPortalMode)
            Notifications.ShowWarning("Portal mode is on. Turn it off to open a file.");
        else
            await OpenAsync(await _fileService.ReadAsync(file));
    });

    /// <summary>Whether a file with this name can be opened.</summary>
    public bool CanOpen(string fileName) => _fileService.IsFigureFile(fileName);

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
        if (await _fileService.PickAsync() is { } file)
            await OpenAsync(file);
    }, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private void Reset() => Current?.Reset();

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private Task Save() => RunGuardedAsync(SaveAsync, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(HasWebCode))]
    private Task CopyWebCode() => RunGuardedAsync(async () =>
    {
        await _clipboard.SetTextAsync(Figure!.WebCode);
        Notifications.ShowSuccess("The web code is on the clipboard.", "Copied");
    });

    private async Task OpenAsync(FigureFile file)
    {
        if (!await ConfirmCloseAsync())
            return;

        var session = new FigureSession(_serializer, _catalog, _editorFactory, file);
        CloseAll();
        Add(session);
    }

    private void Add(FigureSession session)
    {
        var figure = new OpenFigureViewModel(session);
        figure.PropertyChanged += OnFigureChanged;
        Figures.Add(figure);
        if (Figures.Count > 1)
            return;

        Current = figure;
        Opened?.Invoke();
    }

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
        var session = Current!.Session;
        var snapshot = session.CreateSnapshot();
        return IsPortalMode ? SaveToPortalAsync(session, snapshot) : SaveToFileAsync(session, snapshot);
    }

    private async Task SaveToFileAsync(FigureSession session, SkyFile snapshot)
    {
        var isNewFile = session.Location is null;
        var dump = _serializer.Serialize(snapshot);

        var location = await _fileService.SaveAsync(dump, session.Location, GetFileName(snapshot));
        if (location is null)
            return;

        session.Location = location;
        session.MarkSaved(snapshot, dump);
        UpdateLocation();

        if (isNewFile && location.LocalPath is { } path)
            Notifications.ShowSuccess($"Saved to {path}", "Saved", () => _launcher.RevealFileAsync(path));
        else
            Notifications.ShowSuccess($"Saved {location.Name}", "Saved");
    }

    private void OnFigureChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OpenFigureViewModel.HasChanges))
            OnPropertyChanged(nameof(HasUnsavedChanges));
        if (sender != Current)
            return;

        switch (e.PropertyName)
        {
            case nameof(OpenFigureViewModel.Info):
                OnPropertyChanged(nameof(Info));
                break;
            case nameof(OpenFigureViewModel.Editor):
                OnPropertyChanged(nameof(Figure));
                OnPropertyChanged(nameof(Editor));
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

    private string GetFileName(SkyFile figure)
    {
        var nickname = figure switch
        {
            SkylanderFile skylander => skylander.Nickname,
            CreationCrystalFile crystal => crystal.Nickname,
            _ => null,
        };
        return string.IsNullOrWhiteSpace(nickname) ? _catalog.GetInfo(figure).Name : nickname!;
    }
}
