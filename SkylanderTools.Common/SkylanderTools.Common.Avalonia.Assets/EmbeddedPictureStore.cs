using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Common.Avalonia.Assets;

/// <summary>The pictures of the figures, which are built into this library.</summary>
public sealed class EmbeddedPictureStore : IPictureStore
{
    private const string PicturesUri = "avares://SkylanderTools.Common.Avalonia.Assets/Assets/SkyAssets/";

    public bool Contains(string name) => AssetLoader.Exists(GetUri(name));

    public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default) => new(AssetLoader.Open(GetUri(name)));

    private static Uri GetUri(string name) => new(PicturesUri + name);
}
