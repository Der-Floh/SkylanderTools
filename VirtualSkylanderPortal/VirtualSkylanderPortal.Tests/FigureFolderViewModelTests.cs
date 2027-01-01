using Microsoft.Extensions.Logging.Abstractions;

using SkylanderTools.Common.Avalonia.Testing;

using VirtualSkylanderPortal.Service.FigureStoreServ;
using VirtualSkylanderPortal.Service.FigureTransferServ;
using VirtualSkylanderPortal.ViewModels;

using Xunit;

using static VirtualSkylanderPortal.Tests.TestCatalog;

namespace VirtualSkylanderPortal.Tests;

public sealed class FigureFolderViewModelTests : IDisposable
{
    private readonly TestFolder _folder = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeStorageService _storage = new();
    private readonly FakeLauncherService _launcher = new();
    private readonly FakeNotificationService _notifications = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly VirtualFigureStore _store;
    private readonly FigureFolderViewModel _viewModel;
    private int _changes;

    public FigureFolderViewModelTests()
    {
        _store = _folder.CreateStore("App", _settings);
        var contents = CreateContents(_store);
        contents.Changed += () => _changes++;
        _viewModel = new FigureFolderViewModel(
            new VirtualFigureStoreOptions(_folder.GetPath("App")),
            _store,
            contents,
            new FigureTransferService(_store, NullLogger<FigureTransferService>.Instance),
            _dialogs,
            _settings,
            _storage,
            _launcher,
            _notifications,
            NullLogger<FigureFolderViewModel>.Instance);
    }

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task Open_CreatesTheFolderOfTheApp()
    {
        await _viewModel.OpenCommand.ExecuteAsync(null);

        Assert.Equal([_folder.GetPath("App")], _launcher.OpenedFolders);
        Assert.True(Directory.Exists(_folder.GetPath("App")));
    }

    [Fact]
    public async Task Open_TellsIfTheDriveOfAChosenFolderIsMissing()
    {
        _settings.Current.Figures.Folder = _folder.GetPath("Drive");

        await _viewModel.OpenCommand.ExecuteAsync(null);

        Assert.Empty(_launcher.OpenedFolders);
        Assert.Contains("isn't there", Assert.Single(_notifications.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Choose_ShowsTheFiguresOfTheOtherFolder()
    {
        _folder.Put("Collection/Bash.sky", Bash);
        _storage.PickedFolder = _folder.GetPath("Collection");
        List<string?> changedProperties = [];
        _viewModel.PropertyChanged += (_, e) => changedProperties.Add(e.PropertyName);

        await _viewModel.ChooseCommand.ExecuteAsync(null);

        Assert.Equal((_storage.PickedFolder, true, _storage.PickedFolder), (_viewModel.Folder, _viewModel.IsChosen, _settings.Current.Figures.Folder));
        Assert.Contains(nameof(FigureFolderViewModel.Folder), changedProperties);
        Assert.Equal((true, 1), (_store.HasFile(Bash), _changes));
        Assert.Empty(_notifications.Messages);

        _dialogs.Answer = false;
        await _viewModel.ResetCommand.ExecuteAsync(null);
        Assert.Equal((_folder.GetPath("App"), false, false), (_viewModel.Folder, _viewModel.IsChosen, _store.HasFile(Bash)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Choose_OffersToCopyTheFiguresToAnEmptyFolder(bool copies)
    {
        _folder.Put("App/Anna/TH right.sky", Find(19));
        _store.Refresh();
        _storage.PickedFolder = Directory.CreateDirectory(_folder.GetPath("Drive")).FullName;
        _dialogs.Answer = copies;

        await _viewModel.ChooseCommand.ExecuteAsync(null);

        Assert.Single(_dialogs.Questions);
        Assert.Equal((_storage.PickedFolder, copies), (_viewModel.Folder, _store.HasFile(Find(19))));
        Assert.Equal(copies ? [Path.Combine("Anna", "TH right.sky")] : [], _folder.GetFiles("Drive"));
        Assert.Equal(copies ? ["Copied 1 file: It is in the list now."] : [], _notifications.Messages);
        Assert.Single(_folder.GetFiles("App"));
    }

    [Theory]
    [InlineData("App/Bash.sky", "Collection/Bash.sky")]
    [InlineData("Elsewhere/Bash.sky", "Elsewhere/Warnado.sky")]
    public async Task Choose_AsksNothing_IfThereIsNothingToCopyOrTheFolderHasFigures(string first, string second)
    {
        _folder.Put(first, Bash);
        _folder.Put(second, Warnado);
        _store.Refresh();
        _storage.PickedFolder = Directory.CreateDirectory(_folder.GetPath("Collection")).FullName;

        await _viewModel.ChooseCommand.ExecuteAsync(null);

        Assert.Empty(_dialogs.Questions);
        Assert.Empty(_notifications.Messages);
    }

    [Fact]
    public async Task Choose_OfTheFolderOfTheApp_IsNoChoice()
    {
        _settings.Current.Figures.Folder = _folder.GetPath("Collection");
        _storage.PickedFolder = _folder.GetPath("App");

        await _viewModel.ChooseCommand.ExecuteAsync(null);

        Assert.Null(_settings.Current.Figures.Folder);
    }

    [Fact]
    public async Task ACancelledPicker_ChangesNothing()
    {
        foreach (var command in new[] { _viewModel.ChooseCommand, _viewModel.ImportCommand, _viewModel.ExportCommand })
            await command.ExecuteAsync(null);

        Assert.Equal((0, _folder.GetPath("App")), (_changes, _viewModel.Folder));
        Assert.Empty(_notifications.Messages);
    }

    [Fact]
    public async Task Import_TellsWhatHappened()
    {
        _storage.PickedFolder = _folder.GetPath("Collection");
        await _viewModel.ImportCommand.ExecuteAsync(null);

        _folder.Put("Collection/Bash.sky", Bash);
        await _viewModel.ImportCommand.ExecuteAsync(null);
        Assert.Equal((true, 1), (_store.HasFile(Bash), _changes));

        _folder.Put("Collection/Warnado.sky", Warnado);
        _folder.Put("Collection/Whirlwind.sky", Whirlwind);
        _folder.Put("Collection/broken.sky", [1]);
        await _viewModel.ImportCommand.ExecuteAsync(null);
        await _viewModel.ImportCommand.ExecuteAsync(null);

        Assert.Equal(
        [
            "Nothing to import: There are no .sky files in this folder.",
            "Added 1 file: It is in the list now.",
            "Added 2 files: 1 file was already there. 1 file holds no known figure.",
            "Nothing new: 3 files were already there. 1 file holds no known figure.",
        ], _notifications.Messages);
    }

    [Fact]
    public async Task Import_KnowsFilesThatTheUserHasJustPutIntoTheFolder()
    {
        _folder.Put("App/My own/Bash.sky", Bash);
        _folder.Put("Collection/Bash.sky", Bash);
        _storage.PickedFolder = _folder.GetPath("Collection");

        await _viewModel.ImportCommand.ExecuteAsync(null);

        Assert.Equal(["Nothing new: 1 file was already there."], _notifications.Messages);
    }

    [Fact]
    public async Task Import_ThatFails_StillShowsWhatWasAdded()
    {
        _folder.Put("Collection/Bash.sky", Bash);
        _storage.PickedFolder = _folder.GetPath("Collection");
        _settings.Current.Figures.Folder = _folder.GetPath("Drive");

        await _viewModel.ImportCommand.ExecuteAsync(null);

        Assert.Contains("isn't there", Assert.Single(_notifications.Messages), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Export_TellsWhereTheZipFileIs()
    {
        _storage.PickedFolder = Directory.CreateDirectory(_folder.GetPath("Zips")).FullName;
        await _viewModel.ExportCommand.ExecuteAsync(null);
        Assert.Equal(["Nothing to export: You haven't used any figures yet."], _notifications.Messages);

        _store.Prepare(_store.GetChips(Bash)[0]);
        await _viewModel.ExportCommand.ExecuteAsync(null);

        Assert.Equal($"Exported 1 file to: {_folder.GetPath($"Zips/{Assert.Single(_folder.GetFiles("Zips"))}")}", _notifications.Messages[^1]);
    }
}
