using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.StorageServ;

using SkylanderTools.Editor.Gui.Core.Constants;
using SkylanderTools.Editor.Gui.Core.Display;
using SkylanderTools.Editor.Gui.Core.ViewModels.Editors;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using SkylanderTools.Common.Portal;

namespace SkylanderTools.Editor.Gui.Core.ViewModels;

// Split across MainViewModel.cs, MainViewModel.PortalMode.cs, and MainViewModel.Save.cs by concern - same partial class.
public partial class MainViewModel : ViewModelBase
{
    private static readonly FilePickerFileType SkyFilePickerType = new("Skylander Files")
    {
        Patterns = [.. SupportedFileExtensions.All.Select(ext => $"*{ext}")]
    };

    private readonly ISkyFileSerializer _serializer;
    private readonly ISkylanderRepository _repository;
    private readonly IStorageService _storageService;
    private readonly INotificationService _notificationService;
    private readonly IPortalConnectionService _portalService;
    private readonly ILogger<MainViewModel> _logger;
    private readonly FigureSession _session = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFile), nameof(CanEdit), nameof(HasChanges))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    public partial SkyFile? Figure { get; set; }

    /// <summary>The type-specific editor panel for the loaded figure, or null for a figure with no stats.</summary>
    [ObservableProperty]
    public partial FigureEditorViewModel? Editor { get; set; }

    [ObservableProperty]
    public partial FigureDisplayInfo? Info { get; set; }

    [ObservableProperty]
    public partial bool IsAdvancedEditMode { get; set; }

    /// <summary>Whether a figure file is loaded.</summary>
    public bool HasFile => Figure is not null;

    /// <summary>Whether the loaded figure can be edited.</summary>
    public bool CanEdit => HasFile;

    /// <summary>Whether the figure differs from its last-saved state.</summary>
    public bool HasChanges => _session.HasChanges(Figure);

    /// <summary>Design-time constructor - real usage always goes through DI.</summary>
    public MainViewModel() : this(null!, null!, null!, null!, null!, null!) { }

    /// <summary>Creates the editor's main view model from its injected services.</summary>
    public MainViewModel(ISkyFileSerializer serializer, ISkylanderRepository repository, IStorageService storageService,
        INotificationService notificationService, IPortalConnectionService portalService, ILogger<MainViewModel> logger) : base(notificationService)
    {
        _serializer = serializer;
        _repository = repository;
        _storageService = storageService;
        _notificationService = notificationService;
        _portalService = portalService;
        _logger = logger;

        // Guarded for the design-time constructor above, which passes null! for portalService.
        portalService?.FigureChanged += OnPortalFigureChanged;
        portalService?.ConnectionChanged += OnPortalConnectionChanged;
    }

    /// <summary>Loads a file's bytes via <see cref="IStorageFile"/> rather than <see cref="System.IO.File"/>
    /// and a raw path - the one read path that works uniformly on desktop and in the browser, where
    /// picked/dropped files have no real OS filesystem path.</summary>
    public async Task LoadFileAsync(IStorageFile file)
    {
        if (IsPortalMode)
        {
            _notificationService.ShowWarning("Portal Mode is active - disable it to load a file manually.");
            return;
        }

        try
        {
            using var stream = await file.OpenReadAsync();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            LoadFile(buffer.ToArray(), TryGetLocalPath(file), file);
        }
        catch (Exception ex)
        {
            _notificationService.ShowError($"Failed to load file: {ex.Message}");
        }
    }

    private void LoadFile(byte[] data, string? sourcePath, IStorageFile? storageFile)
    {
        _session.FilePath = sourcePath;
        _session.SetStorageFile(storageFile);

        var file = _serializer.Deserialize(data);
        _session.CaptureBaseline(file);
        ApplyFigure(file);
    }

    // file.Path is only a real OS path (a file:// URI) on desktop - in the browser it's a virtual/blob
    // path, so .LocalPath would throw. Fall back to no known path there.
    private static string? TryGetLocalPath(IStorageFile file)
        => file.Path is { IsAbsoluteUri: true, IsFile: true } path ? path.LocalPath : null;

    private void ApplyFigure(SkyFile file)
    {
        DetachEditor();

        Figure = file;
        Info = FigureDisplayResolver.Resolve(file.Entry, file);

        Editor = FigureEditorFactory.Create(file, _repository);
        if (Editor is not null)
        {
            Editor.IsAdvancedEditMode = IsAdvancedEditMode;
            Editor.Changed += OnEditorChanged;
        }

        OnPropertyChanged(nameof(HasFile));
        OnPropertyChanged(nameof(CanEdit));
        NotifyChangeState();
    }

    private void DetachEditor()
    {
        if (Editor is not null)
            Editor.Changed -= OnEditorChanged;
    }

    private void OnEditorChanged()
    {
        if (Figure is not null)
            Info = FigureDisplayResolver.Resolve(Figure.Entry, Figure);

        NotifyChangeState();
    }

    partial void OnIsAdvancedEditModeChanged(bool value)
    {
        if (Editor is not null)
            Editor.IsAdvancedEditMode = value;
    }

    private void NotifyChangeState()
    {
        OnPropertyChanged(nameof(HasChanges));
        SaveCommand.NotifyCanExecuteChanged();
        ResetCommand.NotifyCanExecuteChanged();
    }

    private bool CanPickFile => !IsPortalMode;

    [RelayCommand(CanExecute = nameof(CanPickFile))]
    private Task PickFile() => RunGuardedAsync(async () =>
    {
        if (!_storageService.CanOpenFiles)
            throw new InvalidOperationException("Storage provider does not support opening files.");

        var files = await _storageService.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Pick Skylander File",
            AllowMultiple = false,
            FileTypeFilter = [SkyFilePickerType, FilePickerFileTypes.All],
            SuggestedFileType = SkyFilePickerType
        });

        if (files.Count == 0)
            return;

        await LoadFileAsync(files[0]);
    }, browserFireAndForget: true);

    [RelayCommand(CanExecute = nameof(HasChanges))]
    private Task Reset() => RunGuardedAsync(() =>
    {
        if (_session.Baseline is null)
            return Task.CompletedTask;

        ApplyFigure(_session.Baseline.Clone());
        return Task.CompletedTask;
    });
}
