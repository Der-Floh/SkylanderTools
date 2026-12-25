using Avalonia.Headless.XUnit;
using Avalonia.Threading;

using SkylanderTools.Common.Avalonia.Controls;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Controls;

public sealed class AssetImageTests : IDisposable
{
    private const string SinglePixel = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP4z8DwHwAFAAH/VscvDQAAAABJRU5ErkJggg==";

    private readonly SlowPictureStore _store = new();

    public AssetImageTests() => PictureCache.Store = _store;

    public void Dispose() => PictureCache.Store = null;

    [AvaloniaFact]
    public async Task APictureThatArrivesLate_IsShownIfItIsStillWanted()
    {
        var image = new AssetImage { Picture = $"{Guid.NewGuid()}/late.webp" };
        Assert.Null(image.Source);

        _store.Finish(image.Picture!);
        await FinishLoadingAsync();
        Assert.NotNull(image.Source);

        var first = $"{Guid.NewGuid()}/first.webp";
        image.Picture = first;
        image.Picture = $"{Guid.NewGuid()}/second.webp";
        _store.Finish(first);
        await FinishLoadingAsync();
        Assert.Null(image.Source);
    }

    [AvaloniaFact]
    public async Task APictureThatIsShownTwice_IsLoadedOnce()
    {
        var name = $"{Guid.NewGuid()}/shared.webp";
        var images = new[] { new AssetImage { Picture = name }, new AssetImage { Picture = name } };

        _store.Finish(name);
        await FinishLoadingAsync();

        Assert.Equal(1, _store.OpenedPictures.Count(opened => opened == name));
        Assert.NotNull(images[0].Source);
        Assert.Same(images[0].Source, images[1].Source);
        Assert.Same(images[0].Source, new AssetImage { Picture = name }.Source);
    }

    [AvaloniaFact]
    public async Task WithoutAConnection_ThePictureStaysEmptyUntilItIsShownAgain()
    {
        var name = $"{Guid.NewGuid()}/offline.webp";
        var image = new AssetImage { Picture = name };
        _store.Fail(name);
        await FinishLoadingAsync();
        Assert.Null(image.Source);

        image.Picture = null;
        image.Picture = name;
        _store.Finish(name);
        await FinishLoadingAsync();
        Assert.NotNull(image.Source);
    }

    private static async Task FinishLoadingAsync()
    {
        await Task.Yield();
        Dispatcher.UIThread.RunJobs();
        await Task.Delay(20, TestContext.Current.CancellationToken);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Downloads pictures only when the test lets it.</summary>
    private sealed class SlowPictureStore : IPictureStore
    {
        private readonly Dictionary<string, TaskCompletionSource<Stream>> _downloads = [];

        public List<string> OpenedPictures { get; } = [];

        public bool Contains(string name) => true;

        public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default)
        {
            OpenedPictures.Add(name);
            _downloads[name] = new TaskCompletionSource<Stream>();
            return new ValueTask<Stream>(_downloads[name].Task);
        }

        public void Finish(string name) => _downloads[name].SetResult(CreatePicture());

        public void Fail(string name) => _downloads[name].SetException(new HttpRequestException("No connection."));

        private static Stream CreatePicture() => new MemoryStream(Convert.FromBase64String(SinglePixel));
    }
}
