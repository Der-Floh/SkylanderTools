using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Editor.Assets;

/// <summary>The pictures that are built into the Editor: those of the figures and everything that only the Editor shows.</summary>
public sealed class EditorPictureStore : IPictureStore
{
    private readonly EmbeddedPictureStore _details = new(typeof(EditorPictureStore).Assembly);

    public bool Contains(string name) => _details.Contains(name) || EmbeddedPictureStore.Figures.Contains(name);

    public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default)
        => (_details.Contains(name) ? _details : EmbeddedPictureStore.Figures).OpenAsync(name, cancellationToken);
}
