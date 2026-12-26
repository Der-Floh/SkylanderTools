namespace SkylanderTools.Common.Avalonia.Repository.PictureRepo;

/// <summary>The pictures of figures, hats and villains. Desktop apps carry them inside, the web version downloads the ones it shows.</summary>
public interface IPictureStore
{
    /// <summary>Whether there is a picture with this name, for example <c>Skylander/16_0x0000.webp</c>.</summary>
    bool Contains(string name);

    /// <exception cref="FileNotFoundException">There is no picture with this name.</exception>
    ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default);
}
