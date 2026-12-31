using System.Reflection;

using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Common.Avalonia.Assets;

/// <summary>The pictures that are built into a library.</summary>
/// <param name="library">The library with the pictures.</param>
public sealed class EmbeddedPictureStore(Assembly library) : IPictureStore
{
    /// <summary>The pictures of the figures.</summary>
    public static EmbeddedPictureStore Figures { get; } = new(typeof(EmbeddedPictureStore).Assembly);

    public bool Contains(string name) => library.GetManifestResourceInfo(name) is not null;

    public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default)
        => new(library.GetManifestResourceStream(name) ?? throw new FileNotFoundException($"There is no picture {name}.", name));
}
