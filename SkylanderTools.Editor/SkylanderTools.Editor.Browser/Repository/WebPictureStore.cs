using System.Collections.Frozen;

using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Editor.Browser.Repository;

/// <summary>Downloads the pictures that are shown from the page's folder of pictures.</summary>
/// <param name="client">Its base address is the folder of pictures.</param>
internal sealed class WebPictureStore(HttpClient client) : IPictureStore
{
    // Written by the build, see the project file.
    private const string NamesResource = "pictures.txt";

    private static readonly FrozenSet<string> Names = ReadNames();

    public bool Contains(string name) => Names.Contains(name);

    public async ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default)
        => Contains(name)
            ? new MemoryStream(await client.GetByteArrayAsync(name, cancellationToken))
            : throw new FileNotFoundException($"There is no picture '{name}'.", name);

    private static FrozenSet<string> ReadNames()
    {
        using var names = typeof(WebPictureStore).Assembly.GetManifestResourceStream(NamesResource)
            ?? throw new InvalidOperationException($"The app was built without its list '{NamesResource}'.");
        using var reader = new StreamReader(names);
        return reader.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToFrozenSet(StringComparer.Ordinal);
    }
}
