using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using SkylanderTools.Common.Avalonia.Mvvm;
using SkylanderTools.Common.Avalonia.Service.NotificationServ;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Editor.ViewModels;

using VirtualSkylanderPortal.Core;
using VirtualSkylanderPortal.Service.FigureContentServ;
using VirtualSkylanderPortal.Service.FigureServ;
using VirtualSkylanderPortal.Service.FigureStoreServ;

namespace VirtualSkylanderPortal.ViewModels;

/// <summary>The Editor for the figures of the app. A figure is off the portal while it is edited: the emulator locks its file, and the game would
/// overwrite the changes.</summary>
public sealed partial class FigureEditingViewModel : ViewModelBase
{
    private const string TakenOffNotice = "This figure is off the portal while you edit it, so that the game can’t change it. It comes back when you are done.";

    private readonly SkylanderPortalViewModel _portal;
    private readonly IVirtualFigureStore _figureStore;
    private readonly IFigureContentService _contentService;
    private IReadOnlyList<SkyObjectEntry> _chips = [];

    /// <param name="pages">Shows the open figure.</param>
    /// <param name="portal">Tells which figure the user wants to edit, and lets go of it meanwhile.</param>
    /// <param name="figureStore">Provides the files of the figures.</param>
    /// <param name="contentService">Looks into the figure again afterwards.</param>
    /// <param name="notificationService">Tells the user about failures.</param>
    /// <param name="logger">Receives the details of failures.</param>
    public FigureEditingViewModel(
        EditorPagesViewModel pages,
        SkylanderPortalViewModel portal,
        IVirtualFigureStore figureStore,
        IFigureContentService contentService,
        INotificationService notificationService,
        ILogger<FigureEditingViewModel> logger) : base(notificationService, logger)
    {
        _portal = portal;
        _figureStore = figureStore;
        _contentService = contentService;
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

    /// <summary>Opens a figure and takes it off the portal, if it is there.</summary>
    public Task OpenAsync(FigureItem figure) => RunGuardedAsync(async () =>
    {
        if (IsOpen)
            return;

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
    });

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
        await RunGuardedAsync(_portal.ResumeAsync);
        return true;
    }

    [RelayCommand(CanExecute = nameof(IsOpen))]
    private Task Close() => CloseAsync();
}
