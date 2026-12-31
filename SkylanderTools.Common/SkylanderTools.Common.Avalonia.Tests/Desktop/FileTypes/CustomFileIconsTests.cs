using Microsoft.Extensions.Logging.Abstractions;

using SkiaSharp;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Desktop;
using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Avalonia.Tests.Fakes;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop.FileTypes;

public sealed class CustomFileIconsTests : IDisposable
{
    private static readonly SkylanderRepository Repository = new();
    private static readonly SkyObjectEntry Spyro = Repository.FindEntry(16, 0)!;
    private static readonly SkyObjectEntry Whirlwind = Repository.FindEntry(0, 0)!;

    private readonly TemporaryFolder _folder = new();
    private readonly FakeSystemTools _tools = new();
    private readonly FakeFileTypeService _fileType = new();
    private readonly string _iconFolder;

    public CustomFileIconsTests() => _iconFolder = _folder.Combine("data", "Test.App", "icons");

    public void Dispose() => _folder.Dispose();

    [Fact]
    public async Task AFile_GetsThePictureOfItsFigure()
    {
        var icons = Create();

        icons.Show("/figures/A figure.sky", Spyro);
        await WaitForRunsAsync(1);
        icons.Show("/figures/A figure.sky", Spyro);
        icons.Show("/figures/Copy.sky", Spyro);
        await WaitForRunsAsync(2);
        icons.Show("/figures/A figure.sky", Whirlwind);
        await WaitForRunsAsync(3);

        var (spyro, whirlwind) = (new Uri(Path.Combine(_iconFolder, "16_0x0000.png")), new Uri(Path.Combine(_iconFolder, "0_0x0000.png")));
        Assert.Equal(
            [$"gio set /figures/A figure.sky metadata::custom-icon {spyro.AbsoluteUri}", $"gio set /figures/Copy.sky metadata::custom-icon {spyro.AbsoluteUri}", $"gio set /figures/A figure.sky metadata::custom-icon {whirlwind.AbsoluteUri}"],
            _tools.Runs);
        Assert.Equal(2, Directory.GetFiles(_iconFolder).Length);
        using var picture = SKBitmap.Decode(spyro.LocalPath);
        Assert.Equal(256, picture.Width);
    }

    [Theory]
    [InlineData(true, false, 0)]
    [InlineData(true, true, 1)]
    [InlineData(false, false, 1)]
    public async Task AnAppThatOpensTheFiles_OnlyTouchesThemWhileItIsRegistered(bool opensFiles, bool isRegistered, int expectedRuns)
    {
        if (isRegistered)
            _fileType.Register();

        Create(opensFiles).Show("/figures/Spyro.sky", Spyro);
        await WaitForRunsAsync(1, expectedRuns == 0 ? 200 : 5000);

        Assert.Equal(expectedRuns, _tools.Runs.Count);
    }

    private CustomFileIcons Create(bool opensFiles = false) => new(
        TestServices.App with { OpensFiles = opensFiles },
        new FigurePictures(EmbeddedPictureStore.Figures, new SkyAssetService(EmbeddedPictureStore.Figures)),
        new UserFolders(_folder.Combine("bin"), _folder.Combine("data")),
        _fileType, _tools, NullLogger<CustomFileIcons>.Instance);

    // The files get their icons in the background.
    private async Task WaitForRunsAsync(int count, int timeout = 5000)
    {
        for (var waited = 0; waited < timeout && _tools.Runs.Count < count; waited += 20)
            await Task.Delay(20, TestContext.Current.CancellationToken);
        await Task.Delay(20, TestContext.Current.CancellationToken);
    }
}
