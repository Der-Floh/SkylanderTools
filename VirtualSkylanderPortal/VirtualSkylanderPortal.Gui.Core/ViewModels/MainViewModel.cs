using System.Collections.ObjectModel;
using System.Diagnostics;

using Avalonia.Controls.Notifications;
using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using VirtualSkylanderPortal.Gui.Core.Service.PortalServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>Root view model: hosts the figure list and portal view models, drives game selection, and
/// bridges controller input to the UI.</summary>
public sealed partial class MainViewModel : ViewModelBase, IDisposable
{
    private readonly INotificationService _notificationService;
    private readonly IVirtualPortalService _portalService;
    private readonly ITopLevelProvider _topLevelProvider;
    private readonly IReadOnlyList<IControllerService> _controllerServices;

    /// <summary>The figure list/browser view model.</summary>
    public SkylanderListViewModel SkylanderListViewModel { get; }

    /// <summary>The portal-slots view model.</summary>
    public SkylanderPortalViewModel SkylanderPortalViewModel { get; }

    /// <summary>The games available to browse.</summary>
    public ObservableCollection<SkyObjectGameData> PossibleGames { get; } = [];

    /// <summary>The currently selected game.</summary>
    [ObservableProperty]
    public partial SkyObjectGameData? SelectedGame { get; set; }

    /// <summary>Creates the root view model and subscribes to controller input.</summary>
    public MainViewModel(
        INotificationService notificationService,
        ISkylanderRepository repository,
        IVirtualPortalService portalService,
        ITopLevelProvider topLevelProvider,
        IEnumerable<IControllerService> controllerServices,
        SkylanderListViewModel skylanderListViewModel,
        SkylanderPortalViewModel skylanderPortalViewModel)
        : base(notificationService)
    {
        _notificationService = notificationService;
        _portalService = portalService;
        _topLevelProvider = topLevelProvider;
        _controllerServices = [.. controllerServices];
        SkylanderListViewModel = skylanderListViewModel;
        SkylanderPortalViewModel = skylanderPortalViewModel;

        foreach (var game in repository.Games)
            PossibleGames.Add(game);

        SelectedGame = PossibleGames.Count > 0 ? PossibleGames[0] : null;

        _ = RunGuardedAsync(_portalService.CheckConnectionAsync);

        foreach (var controller in _controllerServices)
        {
            controller.PortalModeRequested += OnPortalModeRequested;
            controller.PortalModeExited += OnPortalModeExited;
            controller.NavigationMoved += OnNavigationMoved;
            controller.SelectionConfirmed += OnSelectionConfirmed;
            controller.NextVariantRequested += OnNextVariantRequested;
            controller.PreviousGameRequested += OnPreviousGameRequested;
            controller.NextGameRequested += OnNextGameRequested;

            if (!controller.IsAvailable)
                NotifyControllerUnavailable(controller);
        }
    }

    private void NotifyControllerUnavailable(IControllerService controller)
    {
        var actionUrl = controller.UnavailableActionUrl;
        _notificationService.ShowNotification(new Notification
        {
            Type = NotificationType.Warning,
            Title = "Controller support unavailable",
            Message = controller.UnavailableReason ?? "A controller backend failed to initialise.",
            OnClick = actionUrl is null ? null : () => Process.Start(new ProcessStartInfo(actionUrl) { UseShellExecute = true }),
        });
    }

    partial void OnSelectedGameChanged(SkyObjectGameData? value)
    {
        if (value is null)
            return;

        var wasNavigating = SkylanderListViewModel.IsControllerNavigating;
        SkylanderListViewModel.ExitControllerMode();

        SkylanderPortalViewModel.ClearPortal();
        SkylanderListViewModel.LoadForGame(value);

        if (wasNavigating)
            SkylanderListViewModel.EnterControllerMode();
    }

    private static void OnUiThread(Action action) => Dispatcher.UIThread.Post(action);

    private void OnPortalModeRequested(object? sender, EventArgs e) => OnUiThread(() =>
    {
        if (SkylanderListViewModel.IsControllerNavigating)
        {
            SkylanderListViewModel.ExitControllerMode();
            return;
        }

        if (SkylanderListViewModel.EnterControllerMode())
            _topLevelProvider.ActivateMainWindow();
    });

    private void OnPortalModeExited(object? sender, EventArgs e)
        => OnUiThread(SkylanderListViewModel.ExitControllerMode);

    private void OnNavigationMoved(object? sender, ControllerNavDirection direction)
        => OnUiThread(() => SkylanderListViewModel.MoveControllerSelection(direction));

    private void OnSelectionConfirmed(object? sender, EventArgs e)
        => OnUiThread(SkylanderListViewModel.ConfirmControllerSelection);

    private void OnNextVariantRequested(object? sender, EventArgs e)
        => OnUiThread(SkylanderListViewModel.CycleControllerSelectionVariant);

    private void OnPreviousGameRequested(object? sender, EventArgs e) => OnUiThread(() => CycleGame(-1));

    private void OnNextGameRequested(object? sender, EventArgs e) => OnUiThread(() => CycleGame(1));

    private void CycleGame(int offset)
    {
        if (!SkylanderListViewModel.IsControllerNavigating || PossibleGames.Count == 0)
            return;

        var index = SelectedGame is null ? 0 : PossibleGames.IndexOf(SelectedGame);
        SelectedGame = PossibleGames[(((index + offset) % PossibleGames.Count) + PossibleGames.Count) % PossibleGames.Count];
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var controller in _controllerServices)
        {
            controller.PortalModeRequested -= OnPortalModeRequested;
            controller.PortalModeExited -= OnPortalModeExited;
            controller.NavigationMoved -= OnNavigationMoved;
            controller.SelectionConfirmed -= OnSelectionConfirmed;
            controller.NextVariantRequested -= OnNextVariantRequested;
            controller.PreviousGameRequested -= OnPreviousGameRequested;
            controller.NextGameRequested -= OnNextGameRequested;
        }
    }
}
