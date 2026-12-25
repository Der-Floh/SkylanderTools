using Avalonia.Threading;

using CommunityToolkit.Mvvm.ComponentModel;

using SkylanderTools.Common.Avalonia.Service.LauncherServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Avalonia.Service.TopLevelServ;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data.Catalog;

using VirtualSkylanderPortal.Gui.Core.Service.FigureServ;

namespace VirtualSkylanderPortal.Gui.Core.ViewModels;

/// <summary>The app's main view model: hosts the figures and the portal, and translates controller input.</summary>
public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly INotificationService _notificationService;
    private readonly ITopLevelProvider _topLevelProvider;
    private readonly ILauncherService _launcher;
    private readonly IReadOnlyList<IControllerService> _controllerServices;

    /// <summary>The figures to choose from.</summary>
    public SkylanderListViewModel Figures { get; }

    /// <summary>The portal the figures are placed on.</summary>
    public SkylanderPortalViewModel Portal { get; }

    /// <summary>The games to choose from.</summary>
    public IReadOnlyList<SkyObjectGameData> Games { get; }

    /// <summary>The game whose figures are shown.</summary>
    [ObservableProperty]
    public partial SkyObjectGameData SelectedGame { get; set; }

    /// <summary>Creates the view model.</summary>
    public MainViewModel(
        IFigureService figureService,
        SkylanderListViewModel figures,
        SkylanderPortalViewModel portal,
        IEnumerable<IControllerService> controllerServices,
        INotificationService notificationService,
        ITopLevelProvider topLevelProvider,
        ILauncherService launcher)
    {
        _notificationService = notificationService;
        _topLevelProvider = topLevelProvider;
        _launcher = launcher;
        _controllerServices = [.. controllerServices];
        Figures = figures;
        Portal = portal;
        Games = figureService.Games;
        SelectedGame = Games[0];

        foreach (var controller in _controllerServices)
        {
            controller.ActionPerformed += OnControllerAction;
            if (controller.UnavailableReason is { } reason)
                ReportUnavailableController(reason, controller.UnavailableActionUrl);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var controller in _controllerServices)
            controller.ActionPerformed -= OnControllerAction;
    }

    partial void OnSelectedGameChanged(SkyObjectGameData oldValue, SkyObjectGameData newValue)
    {
        Figures.Load(newValue.Game);

        // Figures of another game would only confuse the emulated one. At the start there is no other game yet.
        if (oldValue is not null)
            _ = Portal.RemoveGameAsync(oldValue.Game);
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
                _topLevelProvider.ActivateMainWindow();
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
