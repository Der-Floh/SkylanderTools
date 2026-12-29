using Avalonia.Platform;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Editor.Assets;

/// <summary>The pictures that are built into the Editor: those of the figures and everything that only the Editor shows.</summary>
public sealed class EditorPictureStore : IPictureStore
{
    private const string PicturesUri = "avares://SkylanderTools.Editor.Assets/Assets/SkyAssets/";

    private readonly EmbeddedPictureStore _figures = new();

    public bool Contains(string name) => AssetLoader.Exists(GetUri(name)) || _figures.Contains(name);

    public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default)
        => AssetLoader.Exists(GetUri(name)) ? new(AssetLoader.Open(GetUri(name))) : _figures.OpenAsync(name, cancellationToken);

    private static Uri GetUri(string name) => new(PicturesUri + name);
}
