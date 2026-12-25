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
    private readonly FigureSession _session;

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
    public bool HasChanges => _session.HasChanges(Figure);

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
        _session = new FigureSession(serializer);

        _portalService.FigureChanged += OnPortalFigureChanged;
        _portalService.ConnectionChanged += OnPortalConnectionChanged;
    }

    /// <summary>Loads the figure file at <paramref name="path"/>.</summary>
    public Task OpenAsync(string path)
        => RunGuardedAsync(async () => Load(await _fileService.ReadAsync(path)));

    /// <summary>Loads a figure file that was dropped onto the window.</summary>
    public Task OpenAsync(IStorageFile file) => RunGuardedAsync(async () =>
    {
        if (IsPortalMode)
            Notifications.ShowWarning("Portal Mode is active - disable it to load a file manually.");
        else
            Load(await _fileService.ReadAsync(file));
    });

    /// <summary>Whether a file with this name can be loaded.</summary>
    public bool CanOpen(string fileName) => _fileService.IsFigureFile(fileName);

    [RelayCommand(CanExecute = nameof(CanPickFile))]
    private Task PickFile() => RunGuardedAsync(async () =>
    {
        if (await _fileService.PickAsync() is { } file)
            Load(file);
    }, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private void Reset()
    {
        if (_session.RestoreSaved() is { } figure)
            Show(figure);
    }

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private Task Save() => RunGuardedAsync(IsPortalMode ? SaveToPortalAsync : SaveToFileAsync, browserFireAndForget: true);

    private void Load(FigureFile file)
    {
        var figure = _serializer.Deserialize(file.Dump);
        _session.Location = file.Location;
        _session.MarkSaved(figure);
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
        _session.Clear();
        Figure = null;
        Info = null;
        Editor = null;
        UpdateChangeState();
    }

    private async Task SaveToFileAsync()
    {
        var figure = TakeSnapshot();
        var isNewFile = _session.Location is null;

        var location = await _fileService.SaveAsync(_serializer.Serialize(figure), _session.Location, GetFileName(figure));
        if (location is null)
            return;

        _session.Location = location;
        MarkSaved(figure);

        if (isNewFile && location.LocalPath is { } path)
            Notifications.ShowSuccess($"Saved to {path}", "Save Success", () => _launcher.RevealFileAsync(path));
        else
            Notifications.ShowSuccess($"Saved {location.Name}", "Save Success");
    }

    // Editing goes on while a save is running, so only the state from its start counts as saved.
    private SkyFile TakeSnapshot()
    {
        Editor?.PrepareForSave();
        return Figure!.Clone();
    }

    private void MarkSaved(SkyFile figure)
    {
        _session.MarkSaved(figure);
        if (Info is not null)
            Info = Info with { IsCorrupted = false };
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
