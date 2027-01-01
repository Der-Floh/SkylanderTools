using System.ComponentModel;

using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Service.FocusServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.SettingsServ;
using SkylanderTools.Common.Avalonia.ViewModels;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Service.FigureServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The app's main view model: hosts the figures, the portal and the settings, and translates controller input.</summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly ISettingsService _settingsService;
    private readonly IWindowFocusService _focus;
    private readonly IReadOnlyList<IControllerService> _controllerServices;
    private readonly NavigationItemViewModel _settingsItem = new("Settings", "SettingsIcon");

    /// <summary>Creates the view model.</summary>
    public MainViewModel(
        AppInfo app,
        IFigureService figureService,
        SkylanderListsViewModel figures,
        SkylanderPortalViewModel portal,
        FigureEditingViewModel editing,
        SettingsViewModel settings,
        IEnumerable<IControllerService> controllerServices,
        INotificationService notificationService,
        ISettingsService settingsService,
        IWindowFocusService focus)
    {
        _settingsService = settingsService;
        _focus = focus;
        _controllerServices = [.. controllerServices];
        AppName = app.Name;
        Figures = figures;
        Portal = portal;
        Editing = editing;
        Settings = settings;
        Games = [.. figureService.Games.Select(game => new GameItemViewModel(game))];
        NavigationItems = [.. Games, _settingsItem];
        SelectedGame = Games[0];
        SelectedItem = SelectedGame;
        // The search box is always there, but the settings would hide what it finds.
        Figures.Search.PropertyChanged += (_, _) => CloseSettings();
        Portal.PropertyChanged += OnPortalChanged;
        Editing.PropertyChanged += OnEditingChanged;
        Settings.PropertyChanged += OnSettingsChanged;
        _focus.Lost += OnFocusLost;

        ApplyOpenButton();
        foreach (var controller in _controllerServices)
        {
            controller.InputReceived += OnControllerInput;
            if (controller.UnavailableReason is { } reason)
                notificationService.ShowWarning(reason, "Controller support unavailable");
        }
    }

    public string AppName { get; }

    /// <summary>The figures to choose from.</summary>
    public SkylanderListsViewModel Figures { get; }

    /// <summary>The portal the figures are placed on.</summary>
    public SkylanderPortalViewModel Portal { get; }

    /// <summary>Where the portal is, and how large.</summary>
    public PortalPlacement PortalPlacement
    {
        get => _settingsService.Current.Portal;
        set => SetProperty(PortalPlacement, value, _settingsService, (service, placement) => service.Change(settings => settings.Portal = placement));
    }

    public FigureEditingViewModel Editing { get; }

    /// <summary>The editor while a figure is open in it, which takes the place of everything else, or <see langword="null"/>.</summary>
    public FigureEditingViewModel? OpenEditor => Editing.IsOpen ? Editing : null;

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

    /// <summary>What the buttons of the controller in use do right now.</summary>
    public IReadOnlyList<KeyHint> ControllerHints => Portal.IsSwapping
        ? [new(Keys.Confirm, "Take this half"), new(Keys.NextVariant, "Next variant"), SwapHint, new(Keys.Exit, "Cancel")]
        :
        [
            new(Keys.Confirm, "Put on / take off"),
            new(Keys.NextVariant, "Next variant"),
            new(Keys.Edit, "Edit"),
            .. Portal.HasSwapForceFigure ? [SwapHint] : Array.Empty<KeyHint>(),
            new($"{Keys.Previous} {Keys.Next}", "Game"),
            new(Keys.Exit, "Done"),
        ];

    private KeyHint SwapHint => new($"{Keys.SwapTop} {Keys.SwapBottom}", "Swap top / bottom");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ControllerHints))]
    private partial ControllerKeys Keys { get; set; } = ControllerKeys.For(ControllerLayout.Xbox);

    /// <inheritdoc/>
    public void Dispose()
    {
        _focus.Lost -= OnFocusLost;
        foreach (var controller in _controllerServices)
            controller.InputReceived -= OnControllerInput;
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
        Figures.Show(newValue.Info.Game);
        SelectedItem = newValue;

        // The figures of earlier games work in every later one, but not the other way around. At the start there is no other game yet.
        var unknownGames = Games.Select(game => game.Info.Game).Where(game => game > newValue.Info.Game && game <= oldValue?.Info.Game).ToList();
        if (unknownGames.Count > 0)
            _ = Portal.RemoveGamesAsync(unknownGames);
    }

    private void OnPortalChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SkylanderPortalViewModel.IsSwapping) or nameof(SkylanderPortalViewModel.HasSwapForceFigure))
            OnPropertyChanged(nameof(ControllerHints));
    }

    private void OnEditingChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(FigureEditingViewModel.IsOpen))
            return;

        // A controller goes along to the editor and back.
        if (Editing.IsOpen)
            Editing.IsNavigating = Figures.Current.IsNavigating;
        else if (Editing.IsNavigating && !Figures.Current.IsNavigating)
            StartNavigation(Figures.Current);
        OnPropertyChanged(nameof(OpenEditor));
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.SelectedOpenButton))
            ApplyOpenButton();
    }

    private void ApplyOpenButton()
    {
        foreach (var controller in _controllerServices)
            controller.OpenButton = _settingsService.Current.Controller.OpenButton;
    }

    private void OnControllerInput(object? sender, ControllerInput input)
        => Dispatcher.UIThread.Post(() => Handle(input));

    private void Handle(ControllerInput input)
    {
        Editing.Keys = Keys = ControllerKeys.For(input.Layout);
        if (Editing.IsOpen)
            HandleWhileEditing(input.Action);
        else
            HandleInList(input.Action, Figures.Current);
    }

    // Without an emulator, the button is meant for some other game.
    private bool IsStart(ControllerAction action) => action == ControllerAction.TogglePortalMode && (_focus.HasFocus || Portal.IsConnected);

    private void HandleWhileEditing(ControllerAction action)
    {
        if (Editing.IsNavigating && action == ControllerAction.TogglePortalMode)
            _ = ReturnToGameAsync();
        else if (Editing.IsNavigating)
            Editing.Handle(action);
        else if (IsStart(action))
        {
            Editing.IsNavigating = true;
            _focus.Take();
        }
    }

    private async Task ReturnToGameAsync()
    {
        if (!await Editing.CloseAsync())
            return;

        Figures.Current.StopNavigation();
        _focus.Return();
    }

    private void HandleInList(ControllerAction action, SkylanderListViewModel figures)
    {
        if (figures.HighlightedItem is not { } item)
        {
            if (IsStart(action))
                StartNavigation(figures);
            return;
        }

        switch (action)
        {
            case ControllerAction.ExitPortalMode when Portal.IsSwapping:
                Portal.CancelSwapCommand.Execute(null);
                break;
            case ControllerAction.TogglePortalMode or ControllerAction.ExitPortalMode:
                figures.StopNavigation();
                _focus.Return();
                break;
            case ControllerAction.Confirm:
                _ = figures.ToggleHighlightedAsync();
                break;
            case ControllerAction.NextVariant:
                item.ChooseNextVariant();
                break;
            case ControllerAction.Edit when item.CanEdit:
                item.EditCommand.Execute(null);
                break;
            case ControllerAction.SwapTop:
                Portal.SwapNext(SwapForceHalf.Top);
                break;
            case ControllerAction.SwapBottom:
                Portal.SwapNext(SwapForceHalf.Bottom);
                break;
            case ControllerAction.Previous:
                SelectGame(offset: -1);
                break;
            case ControllerAction.Next:
                SelectGame(offset: 1);
                break;
            default:
                figures.MoveHighlight(action);
                break;
        }
    }

    private void StartNavigation(SkylanderListViewModel figures)
    {
        // Filters that are left without any figure would leave nothing to select.
        if (!figures.StartNavigation())
        {
            figures.ShowAllCommand.Execute(null);
            figures.StartNavigation();
        }
        CloseSettings();
        _focus.Take();
    }

    private void OnFocusLost(object? sender, EventArgs e)
    {
        Figures.Current.StopNavigation();
        Editing.IsNavigating = false;
    }

    private void SelectGame(int offset)
    {
        var index = Games.ToList().IndexOf(SelectedGame) + offset;
        SelectedGame = Games[(index + Games.Count) % Games.Count];
    }
}
