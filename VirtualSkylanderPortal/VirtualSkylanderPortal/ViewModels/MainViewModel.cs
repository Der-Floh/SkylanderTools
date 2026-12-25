using System.ComponentModel;

using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Controller;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The app's main view model: hosts the figures, the portal and the settings, and translates controller input.</summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly INotificationService _notificationService;
    private readonly ITopLevelProvider _topLevelProvider;
    private readonly ILauncherService _launcher;
    private readonly IReadOnlyList<IControllerService> _controllerServices;
    private readonly NavigationItemViewModel _settingsItem = new("Settings", "SettingsIcon");

    /// <summary>Creates the view model.</summary>
    public MainViewModel(
        AppInfo app,
        IFigureService figureService,
        SkylanderListViewModel figures,
        SkylanderPortalViewModel portal,
        SettingsViewModel settings,
        IEnumerable<IControllerService> controllerServices,
        INotificationService notificationService,
        ITopLevelProvider topLevelProvider,
        ILauncherService launcher)
    {
        _notificationService = notificationService;
        _topLevelProvider = topLevelProvider;
        _launcher = launcher;
        _controllerServices = [.. controllerServices];
        AppName = app.Name;
        Figures = figures;
        Portal = portal;
        Settings = settings;
        Games = [.. figureService.Games.Select(game => new GameItemViewModel(game))];
        NavigationItems = [.. Games, _settingsItem];
        SelectedGame = Games[0];
        SelectedItem = SelectedGame;
        Figures.PropertyChanged += OnFiguresChanged;

        foreach (var controller in _controllerServices)
        {
            controller.ActionPerformed += OnControllerAction;
            if (controller.UnavailableReason is { } reason)
                ReportUnavailableController(reason, controller.UnavailableActionUrl);
        }
    }

    public string AppName { get; }

    /// <summary>The figures to choose from.</summary>
    public SkylanderListViewModel Figures { get; }

    /// <summary>The portal the figures are placed on.</summary>
    public SkylanderPortalViewModel Portal { get; }

    public SettingsViewModel Settings { get; }

    /// <summary>The games to choose from.</summary>
    public IReadOnlyList<GameItemViewModel> Games { get; }

    /// <summary>The games and the settings.</summary>
    public IReadOnlyList<NavigationItemViewModel> NavigationItems { get; }

    /// <summary>The entry of the navigation that is shown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSettingsOpen))]
    public partial NavigationItemViewModel? SelectedItem { get; set; }

    /// <summary>The game whose figures are shown.</summary>
    [ObservableProperty]
    public partial GameItemViewModel SelectedGame { get; set; }

    public bool IsSettingsOpen => SelectedItem == _settingsItem;

    /// <summary>What the buttons of a controller do.</summary>
    public IReadOnlyList<KeyHint> ControllerHints { get; } =
    [
        new("A", "Put on / take off"),
        new("X", "Next variant"),
        new("LB", "Previous game"),
        new("RB", "Next game"),
        new("B", "Done"),
    ];

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var controller in _controllerServices)
            controller.ActionPerformed -= OnControllerAction;
    }

    [RelayCommand]
    private void OpenSettings() => SelectedItem = _settingsItem;

    [RelayCommand]
    private void CloseSettings() => SelectedItem = SelectedGame;

    partial void OnSelectedItemChanged(NavigationItemViewModel? value)
    {
        if (value is GameItemViewModel game)
            SelectedGame = game;
    }

    partial void OnSelectedGameChanged(GameItemViewModel oldValue, GameItemViewModel newValue)
    {
        Figures.Load(newValue.Info.Game);
        SelectedItem = newValue;

        // Figures of another game would only confuse the emulated one. At the start there is no other game yet.
        if (oldValue is not null)
            _ = Portal.RemoveGameAsync(oldValue.Info.Game);
    }

    private void OnFiguresChanged(object? sender, PropertyChangedEventArgs e)
    {
        // The search box is always there, but the settings would hide what it finds.
        if (e.PropertyName == nameof(SkylanderListViewModel.SearchText))
            CloseSettings();
    }

    private void ReportUnavailableController(string reason, string? helpUrl)
        => _notificationService.ShowWarning(reason, "Controller support unavailable",
            helpUrl is null ? null : () => _launcher.OpenUrlAsync(helpUrl));

    private void OnControllerAction(object? sender, ControllerAction action)
        => Dispatcher.UIThread.Post(() => Handle(action));

    private void Handle(ControllerAction action)
    {
        if (Figures.HighlightedItem is not { } item)
        {
            if (action == ControllerAction.TogglePortalMode && Figures.StartNavigation())
            {
                CloseSettings();
                _topLevelProvider.ActivateMainWindow();
            }
            return;
        }

        switch (action)
        {
            case ControllerAction.TogglePortalMode or ControllerAction.ExitPortalMode:
                Figures.StopNavigation();
                break;
            case ControllerAction.Confirm:
                _ = Figures.ToggleHighlightedAsync();
                break;
            case ControllerAction.NextVariant:
                item.ChooseNextVariant();
                break;
            case ControllerAction.PreviousGame:
                SelectGame(offset: -1);
                break;
            case ControllerAction.NextGame:
                SelectGame(offset: 1);
                break;
            default:
                Figures.MoveHighlight(action);
                break;
        }
    }

    private void SelectGame(int offset)
    {
        var index = Games.ToList().IndexOf(SelectedGame) + offset;
        SelectedGame = Games[(index + Games.Count) % Games.Count];
    }
}
