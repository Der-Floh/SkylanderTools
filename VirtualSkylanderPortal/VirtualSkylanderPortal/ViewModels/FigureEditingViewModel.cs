using Avalonia.Input;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.DialogServ;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Controller;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Editor.ViewModels;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.KeyPressServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The Editor for the figures of the app. A figure is off the portal while it is edited: the emulator locks its file, and the game would
/// overwrite the changes.</summary>
public sealed partial class FigureEditingViewModel : ViewModelBase
{
    private const string TakenOffNotice = "This figure is off the portal while you edit it, so that the game can’t change it. It comes back when you are done.";

    private readonly SkylanderPortalViewModel _portal;
    private readonly IVirtualFigureStore _figureStore;
    private readonly IFigureContentService _contentService;
    private readonly IDialogService _dialogs;
    private readonly IKeyPressService _keyPresses;
    private IReadOnlyList<SkyObjectEntry> _chips = [];
    private Task _transfer = Task.CompletedTask;

    /// <param name="pages">Shows the open figure.</param>
    /// <param name="portal">Tells which figure the user wants to edit, and lets go of it meanwhile.</param>
    /// <param name="figureStore">Provides the files of the figures.</param>
    /// <param name="contentService">Looks into the figure again afterwards.</param>
    /// <param name="dialogs">Tells whether there is a question to answer first.</param>
    /// <param name="keyPresses">Presses the keys that the buttons of a controller stand for.</param>
    /// <param name="notificationService">Tells the user about failures.</param>
    /// <param name="logger">Receives the details of failures.</param>
    public FigureEditingViewModel(
        EditorPagesViewModel pages,
        SkylanderPortalViewModel portal,
        IVirtualFigureStore figureStore,
        IFigureContentService contentService,
        IDialogService dialogs,
        IKeyPressService keyPresses,
        INotificationService notificationService,
        ILogger<FigureEditingViewModel> logger) : base(notificationService, logger)
    {
        _portal = portal;
        _figureStore = figureStore;
        _contentService = contentService;
        _dialogs = dialogs;
        _keyPresses = keyPresses;
        Pages = pages;
        portal.EditRequested += figure => _ = OpenAsync(figure);
    }

    /// <summary>The pages of the open figure.</summary>
    public EditorPagesViewModel Pages { get; }

    /// <summary>The open figure.</summary>
    public FigureDocumentViewModel Document => Pages.Document;

    /// <summary>Whether a figure is open.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CloseCommand))]
    public partial bool IsOpen { get; private set; }

    /// <summary>Whether a controller is in use.</summary>
    [ObservableProperty]
    public partial bool IsNavigating { get; set; }

    /// <summary>The names of the buttons of the controller in use.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ControllerHints))]
    public partial ControllerKeys Keys { get; set; } = ControllerKeys.For(ControllerLayout.Xbox);

    /// <summary>What the buttons of the controller in use do.</summary>
    public IReadOnlyList<KeyHint> ControllerHints =>
    [
        new(Keys.Confirm, "Change"),
        new("◄ ►", "Less / more"),
        new($"{Keys.Previous} {Keys.Next}", "Page"),
        new(Keys.Edit, "Save"),
        new(Keys.Exit, "Back"),
    ];

    /// <summary>Opens a figure and takes it off the portal, if it is there. Does nothing while one is open, or on its way from or to the portal.</summary>
    public Task OpenAsync(FigureItem figure)
        => IsOpen || !_transfer.IsCompleted ? Task.CompletedTask : _transfer = RunGuardedAsync(() => TakeAsync(figure));

    /// <summary>Goes back to the figures and puts the one that was edited back on the portal. Asks first if there are unsaved changes.</summary>
    /// <returns>Whether nothing stood in the way.</returns>
    public async Task<bool> CloseAsync()
    {
        if (!IsOpen)
            return true;
        if (!await Document.ConfirmCloseAsync())
            return false;

        IsOpen = false;
        Document.Close();
        _contentService.Refresh(_chips);
        await (_transfer = RunGuardedAsync(_portal.ResumeAsync));
        return true;
    }

    /// <summary>Does what a button of a controller is for. The focus shows what is selected, as it does for the keyboard.</summary>
    public void Handle(ControllerAction action)
    {
        if (GetKey(action) is { } key)
            _keyPresses.Press(key);
        else if (_dialogs.Current is null)
            Run(action);
    }

    private async Task TakeAsync(FigureItem figure)
    {
        try
        {
            Pages.Notice = await _portal.SuspendAsync(figure) ? TakenOffNotice : null;
            if (figure.Chips.Any(_figureStore.IsInUse))
                throw new VirtualPortalException($"{figure.Name} is loaded in {_portal.PortalName ?? "another program"}, so it can’t be edited. Take it off there first.");

            _chips = figure.Chips;
            await Document.OpenAsync([.. _chips.Select(_figureStore.GetOrCreateFile)]);
        }
        finally
        {
            IsOpen = Document.HasFigure;
            if (!IsOpen)
                await _portal.ResumeAsync();
        }
    }

    private void Run(ControllerAction action)
    {
        switch (action)
        {
            case ControllerAction.Edit when Document.SaveCommand.CanExecute(null):
                Document.SaveCommand.Execute(null);
                break;
            case ControllerAction.Previous:
                Pages.Navigation.Move(-1);
                break;
            case ControllerAction.Next:
                Pages.Navigation.Move(1);
                break;
        }
    }

    private static Key? GetKey(ControllerAction action) => action switch
    {
        ControllerAction.MoveUp => Key.Up,
        ControllerAction.MoveDown => Key.Down,
        ControllerAction.MoveLeft => Key.Left,
        ControllerAction.MoveRight => Key.Right,
        ControllerAction.ScrollUp => Key.PageUp,
        ControllerAction.ScrollDown => Key.PageDown,
        ControllerAction.Confirm => Key.Enter,
        ControllerAction.ExitPortalMode => Key.Escape,
        _ => null,
    };

    [RelayCommand(CanExecute = nameof(IsOpen))]
    private Task Close() => CloseAsync();
}
