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

/// <summary>The open figure: loads it from a file or a physical portal, holds the editor of its type and saves it again.</summary>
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
    private FigureSession? _session;

    /// <summary>Raised when another figure was opened.</summary>
    public event Action? Opened;

    /// <summary>The open figure.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFigure), nameof(HasWebCode))]
    [NotifyCanExecuteChangedFor(nameof(CopyWebCodeCommand))]
    public partial SkyFile? Figure { get; private set; }

    /// <summary>The identity of the open figure.</summary>
    [ObservableProperty]
    public partial FigureInfo? Info { get; private set; }

    /// <summary>The editor of the open figure, or <see langword="null"/> if it has nothing to edit.</summary>
    [ObservableProperty]
    public partial FigureEditorViewModel? Editor { get; private set; }

    /// <summary>Whether a figure is open.</summary>
    public bool HasFigure => Figure is not null;

    /// <summary>Whether the figure differs from its last saved state.</summary>
    public bool HasChanges => Figure is not null && _session?.HasChanges(Figure) == true;

    public bool HasWebCode => Figure?.HasWebCode == true;

    /// <summary>Where the figure is stored, and whether that lacks its latest changes.</summary>
    public string? LocationText
    {
        get
        {
            if (_session is null)
                return null;

            var place = _session.Location?.Name ?? (IsPortalMode ? "On the portal" : "From the portal");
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
            return _session?.Location?.LocalPath ?? _session?.Location?.Name;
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

        _portalService.FigureChanged += OnPortalFigureChanged;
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
    /// <returns>Whether nothing stands in the way of closing the figure.</returns>
    public async Task<bool> ConfirmCloseAsync()
        => !HasChanges || await _dialogs.ConfirmAsync("Discard your changes?", $"{Info?.Name} has changes that aren't saved yet.", "Discard");

    [RelayCommand(CanExecute = nameof(CanPickFile))]
    private Task PickFile() => RunGuardedAsync(async () =>
    {
        if (await _fileService.PickAsync() is { } file)
            await OpenAsync(file);
    }, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private void Reset()
    {
        if (_session is not null)
            Show(_session.RestoreSaved());
    }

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
        if (await ConfirmCloseAsync())
            Open(file.Dump, file.Location);
    }

    private void Open(byte[] dump, FigureLocation? location)
    {
        var figure = _serializer.Deserialize(dump);
        _session?.Dispose();
        _session = new FigureSession(_serializer, figure, location);
        Show(figure);
        Opened?.Invoke();
    }

    private void Show(SkyFile figure)
    {
        if (Editor is not null)
            Editor.Changed -= UpdateChangeState;

        Figure = figure;
        Info = _catalog.GetInfo(figure);
        Editor = _editorFactory.Create(figure);

        if (Editor is not null)
            Editor.Changed += UpdateChangeState;
        UpdateChangeState();
    }

    private void Close()
    {
        _session?.Dispose();
        _session = null;
        Figure = null;
        Info = null;
        Editor = null;
        UpdateChangeState();
    }

    private Task SaveAsync()
    {
        // Editing goes on while a save is running, so only the state from its start counts as saved.
        var snapshot = Editor?.CreateSnapshot() ?? Figure!.Clone();
        return IsPortalMode ? SaveToPortalAsync(_session!, snapshot) : SaveToFileAsync(_session!, snapshot);
    }

    private async Task SaveToFileAsync(FigureSession session, SkyFile snapshot)
    {
        var isNewFile = session.Location is null;
        var dump = _serializer.Serialize(snapshot);

        var location = await _fileService.SaveAsync(dump, session.Location, GetFileName(snapshot));
        if (location is null)
            return;

        session.Location = location;
        MarkSaved(session, snapshot, dump);

        if (isNewFile && location.LocalPath is { } path)
            Notifications.ShowSuccess($"Saved to {path}", "Saved", () => _launcher.RevealFileAsync(path));
        else
            Notifications.ShowSuccess($"Saved {location.Name}", "Saved");
    }

    private void MarkSaved(FigureSession session, SkyFile snapshot, byte[] dump)
    {
        session.MarkSaved(snapshot, dump);
        if (session != _session || Figure is null)
            return; // another figure was opened in the meantime

        _serializer.ContinueFrom(Figure, dump);
        Editor?.HandleSaved(snapshot);
        Info = _catalog.GetInfo(Figure);
        UpdateChangeState();
    }

    private void UpdateChangeState()
    {
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(LocationText));
        OnPropertyChanged(nameof(StatusText));
        SaveCommand.NotifyCanExecuteChanged();
        ResetCommand.NotifyCanExecuteChanged();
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
