using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Editor.Tests.Fakes;

/// <summary>A store that has a picture for every name, all of which are a single pixel.</summary>
internal sealed class SinglePixelPictureStore : IPictureStore
{
    private const string SinglePixel = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP4z8DwHwAFAAH/VscvDQAAAABJRU5ErkJggg==";

    public bool Contains(string name) => true;

    public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default) => new(new MemoryStream(Convert.FromBase64String(SinglePixel)));
}
