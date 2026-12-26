using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Common.Avalonia.Testing;

/// <summary>A store without any pictures, for tests that don't look at them.</summary>
public sealed class EmptyPictureStore : IPictureStore
{
    public bool Contains(string name) => false;

    public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default) => throw new FileNotFoundException($"There is no picture '{name}'.", name);
}
