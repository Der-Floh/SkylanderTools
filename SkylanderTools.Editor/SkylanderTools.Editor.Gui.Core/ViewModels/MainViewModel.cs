using System.ComponentModel;
using Avalonia.Platform.Storage;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.StorageServ;

using SkylanderTools.Editor.Gui.Core.Constants;
using SkylanderTools.Editor.Gui.Core.Display;
using SkylanderTools.Editor.Gui.Core.Utilities;

using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;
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
    public partial IReadOnlyList<SkyHatEntry> Hats { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasQuests))]
    public partial IReadOnlyList<QuestDisplayRow> Quests { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<HeroicChallengeRow> HeroicChallengeRows { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasFile), nameof(CanEdit), nameof(HasChanges), nameof(FirstPlayedDate), nameof(FirstPlayedTime), nameof(LastPlayedDate), nameof(LastPlayedTime))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    public partial SkylanderFile? Figure { get; set; }

    [ObservableProperty]
    public partial FigureDisplayInfo? Info { get; set; }

    [ObservableProperty]
    public partial SkyHatEntry? SelectedHat { get; set; }

    [ObservableProperty]
    public partial ObservableObject? UpgradeSection { get; set; }

    [ObservableProperty]
    public partial bool IsAdvancedEditMode { get; set; }

    /// <summary>Whether a figure file is loaded.</summary>
    public bool HasFile => Figure is not null;

    /// <summary>Whether the loaded figure can be edited.</summary>
    public bool CanEdit => HasFile;

    /// <summary>Whether the loaded figure has any quests.</summary>
    public bool HasQuests => Quests.Count != 0;

    /// <summary>Whether the figure differs from its last-saved state.</summary>
    public bool HasChanges => _session.HasChanges(Figure);

    /// <summary>The date component of the figure's first-played timestamp.</summary>
    public DateTimeOffset? FirstPlayedDate
    {
        get => DateTimeOffsetSplit.ExtractDate(Figure?.FirstPlayed);
        set
        {
            if (Figure is not null)
                Figure.FirstPlayed = DateTimeOffsetSplit.WithDate(Figure.FirstPlayed, value);
        }
    }

    /// <summary>The time component of the figure's first-played timestamp.</summary>
    public TimeSpan? FirstPlayedTime
    {
        get => DateTimeOffsetSplit.ExtractTime(Figure?.FirstPlayed);
        set
        {
            if (Figure is not null)
                Figure.FirstPlayed = DateTimeOffsetSplit.WithTime(Figure.FirstPlayed, value);
        }
    }

    /// <summary>The date component of the figure's last-played timestamp.</summary>
    public DateTimeOffset? LastPlayedDate
    {
        get => DateTimeOffsetSplit.ExtractDate(Figure?.LastPlayed);
        set
        {
            if (Figure is not null)
                Figure.LastPlayed = DateTimeOffsetSplit.WithDate(Figure.LastPlayed, value);
        }
    }

    /// <summary>The time component of the figure's last-played timestamp.</summary>
    public TimeSpan? LastPlayedTime
    {
        get => DateTimeOffsetSplit.ExtractTime(Figure?.LastPlayed);
        set
        {
            if (Figure is not null)
                Figure.LastPlayed = DateTimeOffsetSplit.WithTime(Figure.LastPlayed, value);
        }
    }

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

        var skyFile = _serializer.Deserialize(data);

        if (skyFile is not SkylanderFile file)
        {
            _notificationService.ShowWarning("This file type cannot be edited (no stats).");
            return;
        }

        _session.CaptureBaseline(file);
        ApplyFigure(file);
    }

    // file.Path is only a real OS path (a file:// URI) on desktop - in the browser it's a virtual/blob
    // path, so .LocalPath would throw. Fall back to no known path there.
    private static string? TryGetLocalPath(IStorageFile file)
        => file.Path is { IsAbsoluteUri: true, IsFile: true } path ? path.LocalPath : null;

    private bool _isApplyingFigure;

    private void ApplyFigure(SkylanderFile file)
    {
        _isApplyingFigure = true;
        try
        {
            var previousGame = Figure?.Entry?.Game;

            Figure?.PropertyChanged -= OnFigurePropertyChanged;
            Figure = file;
            Figure.PropertyChanged += OnFigurePropertyChanged;

            var entry = file.Entry;
            Info = FigureDisplayResolver.Resolve(entry, file);

            // Only rebuild the Hats collection when the game actually changes
            if (Hats.Count == 0 || previousGame != entry?.Game)
            {
                var noHat = new SkyHatEntry { Id = 0, DisplayName = "No Hat" };
                Hats = [noHat, .. _repository.GetAllHatEntries(entry?.Game)];
            }

            SelectedHat = Hats.FirstOrDefault(h => h.Id == file.HatEquipId) ?? Hats[0];

            Quests = QuestDisplayResolver.Resolve(entry, file);
            HeroicChallengeRows = HeroicChallengeDisplayResolver.Resolve(file.HeroicChallenges, _repository);

            if (UpgradeSection is UpgradeTreeViewModel oldTree)
                oldTree.Changed -= OnUpgradeSectionChanged;

            if (entry is SkylanderEntry { SubType: SkylanderSubType.CreationCrystal })
            {
                UpgradeSection = new CreationCrystalViewModel();
            }
            else
            {
                var tree = new UpgradeTreeViewModel(UpgradeTreeConfig.Resolve(entry, _repository));
                tree.Load(file.UpgradesPurchased, file.SkillPath);
                tree.Changed += OnUpgradeSectionChanged;
                UpgradeSection = tree;
            }

            OnPropertyChanged(nameof(HasFile));
            OnPropertyChanged(nameof(CanEdit));
            NotifyChangeState();
        }
        finally
        {
            _isApplyingFigure = false;
        }
    }

    private void NotifyChangeState()
    {
        OnPropertyChanged(nameof(HasChanges));
        SaveCommand.NotifyCanExecuteChanged();
        ResetCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedHatChanged(SkyHatEntry? value)
    {
        if (!_isApplyingFigure && Figure is not null)
            Figure.HatEquipId = (ushort)(value?.Id ?? 0);
    }

    private void OnFigurePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (Figure is not null)
            Info = FigureDisplayResolver.Resolve(Figure.Entry, Figure);

        switch (e.PropertyName)
        {
            case nameof(SkylanderFile.FirstPlayed):
                OnPropertyChanged(nameof(FirstPlayedDate));
                OnPropertyChanged(nameof(FirstPlayedTime));
                break;
            case nameof(SkylanderFile.LastPlayed):
                OnPropertyChanged(nameof(LastPlayedDate));
                OnPropertyChanged(nameof(LastPlayedTime));
                break;
        }

        NotifyChangeState();
    }

    private void OnUpgradeSectionChanged()
    {
        if (Figure is not null && UpgradeSection is UpgradeTreeViewModel tree)
        {
            Figure.SkillPath = tree.SelectedSkillPath;
            Figure.UpgradesPurchased = tree.UpgradesPurchased;
        }

        NotifyChangeState();
    }

    [RelayCommand]
    private void ToggleHeroicChallenge(HeroicChallengeRow row)
    {
        if (Figure is null)
            return;

        Figure.HeroicChallenges ^= 1UL << row.BitIndex;
        HeroicChallengeRows = HeroicChallengeDisplayResolver.Resolve(Figure.HeroicChallenges, _repository);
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

        ApplyFigure((SkylanderFile)_session.Baseline.Clone());
        return Task.CompletedTask;
    });
}
