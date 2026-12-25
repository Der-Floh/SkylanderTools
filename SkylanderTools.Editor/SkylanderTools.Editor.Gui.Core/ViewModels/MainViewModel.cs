using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;
using SkylanderTools.Common.Portal;
using SkylanderTools.Editor.Gui.Core.Service.FigureCatalogServ;
using SkylanderTools.Editor.Gui.Core.Service.FigureFileServ;
using SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

/// <summary>The editor's main view model: loads a figure from a file or a physical portal, hosts the panel
/// that edits it and saves it again.</summary>
public sealed partial class MainViewModel : ViewModelBase
{
    private const string AppTitle = "Skylander Editor";

    private readonly ISkyFileSerializer _serializer;
    private readonly IFigureFileService _fileService;
    private readonly IFigureCatalogService _catalog;
    private readonly IFigureEditorFactory _editorFactory;
    private readonly ILauncherService _launcher;
    private readonly IPortalConnectionService _portalService;
    private FigureSession? _session;

    /// <summary>The loaded figure.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFigure))]
    public partial SkyFile? Figure { get; private set; }

    /// <summary>The identity of the loaded figure.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    public partial FigureInfo? Info { get; private set; }

    /// <summary>The panel that edits the loaded figure, or <see langword="null"/> if it has nothing to edit.</summary>
    [ObservableProperty]
    public partial FigureEditorViewModel? Editor { get; private set; }

    /// <summary>Whether values that are normally read-only can be edited.</summary>
    [ObservableProperty]
    public partial bool IsAdvancedEditMode { get; set; }

    /// <summary>Whether a figure is loaded.</summary>
    public bool HasFigure => Figure is not null;

    /// <summary>Whether the figure differs from its last saved state.</summary>
    public bool HasChanges => Figure is not null && _session?.HasChanges(Figure) == true;

    /// <summary>The title of the window.</summary>
    public string Title => Info is null ? AppTitle : $"{AppTitle} - {Info.Name}";

    private bool CanPickFile => !IsPortalMode;

    /// <summary>Creates the view model.</summary>
    public MainViewModel(
        ISkyFileSerializer serializer,
        IFigureFileService fileService,
        IFigureCatalogService catalog,
        IFigureEditorFactory editorFactory,
        ILauncherService launcher,
        IPortalConnectionService portalService,
        INotificationService notificationService,
        ILogger<MainViewModel> logger) : base(notificationService, logger)
    {
        _serializer = serializer;
        _fileService = fileService;
        _catalog = catalog;
        _editorFactory = editorFactory;
        _launcher = launcher;
        _portalService = portalService;

        _portalService.FigureChanged += OnPortalFigureChanged;
        _portalService.ConnectionChanged += OnPortalConnectionChanged;
    }

    /// <summary>Loads the figure file at <paramref name="path"/>.</summary>
    public Task OpenAsync(string path)
        => RunGuardedAsync(async () => Open(await _fileService.ReadAsync(path)));

    /// <summary>Loads a figure file that was dropped onto the window.</summary>
    public Task OpenAsync(IStorageFile file) => RunGuardedAsync(async () =>
    {
        if (IsPortalMode)
            Notifications.ShowWarning("Portal Mode is active - disable it to load a file manually.");
        else
            Open(await _fileService.ReadAsync(file));
    });

    /// <summary>Whether a file with this name can be loaded.</summary>
    public bool CanOpen(string fileName) => _fileService.IsFigureFile(fileName);

    [RelayCommand(CanExecute = nameof(CanPickFile))]
    private Task PickFile() => RunGuardedAsync(async () =>
    {
        if (await _fileService.PickAsync() is { } file)
            Open(file);
    }, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private void Reset()
    {
        if (_session is not null)
            Show(_session.RestoreSaved());
    }

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private Task Save() => RunGuardedAsync(SaveAsync, browserFireAndForget: true);

    private void Open(FigureFile file) => Open(file.Dump, file.Location);

    private void Open(byte[] dump, FigureLocation? location)
    {
        var figure = _serializer.Deserialize(dump);
        _session?.Dispose();
        _session = new FigureSession(_serializer, figure, location);
        Show(figure);
    }

    private void Show(SkyFile figure)
    {
        if (Editor is not null)
            Editor.Changed -= UpdateChangeState;

        Figure = figure;
        Info = _catalog.GetInfo(figure);
        Editor = _editorFactory.Create(figure);

        if (Editor is not null)
        {
            Editor.IsAdvancedEditMode = IsAdvancedEditMode;
            Editor.Changed += UpdateChangeState;
        }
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
            Notifications.ShowSuccess($"Saved to {path}", "Save Success", () => _launcher.RevealFileAsync(path));
        else
            Notifications.ShowSuccess($"Saved {location.Name}", "Save Success");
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
        SaveCommand.NotifyCanExecuteChanged();
        ResetCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsAdvancedEditModeChanged(bool value)
    {
        if (Editor is not null)
            Editor.IsAdvancedEditMode = value;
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
