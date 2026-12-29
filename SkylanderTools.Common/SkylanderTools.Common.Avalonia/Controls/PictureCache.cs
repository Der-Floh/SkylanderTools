using Avalonia;
using Avalonia.Media.Imaging;

using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Loads each picture once while it is shown somewhere. Only for the UI thread.</summary>
public static class PictureCache
{
    /// <summary>Stands between the names of pictures of the same size that are put on top of each other, starting with the one at the back.</summary>
    public const char LayerSeparator = '+';

    private static readonly Dictionary<string, WeakReference<Bitmap>> Pictures = [];
    private static readonly Dictionary<string, Task<Bitmap>> Loading = [];

    /// <summary>Where the pictures come from. Set by the app when it starts, since controls can't be given services.</summary>
    public static IPictureStore? Store { get; set; }

    /// <summary>Loads a picture, which finishes at once if it is known already.</summary>
    /// <param name="name">The name of the picture, or of several ones with a <see cref="LayerSeparator"/> between them.</param>
    /// <returns>The picture, or <see langword="null"/> while the app has no store.</returns>
    public static async ValueTask<Bitmap?> GetAsync(string name)
    {
        if (Pictures.TryGetValue(name, out var reference) && reference.TryGetTarget(out var picture))
            return picture;
        if (Store is null)
            return null;
        if (Loading.TryGetValue(name, out var running))
            return await running;

        var loading = LoadAsync(Store, name);
        if (!loading.IsCompleted)
            Loading[name] = loading;
        return await loading;
    }

    private static async Task<Bitmap> LoadAsync(IPictureStore store, string name)
    {
        try
        {
            var picture = name.Contains(LayerSeparator) ? await StackAsync(name.Split(LayerSeparator)) : await ReadAsync(store, name);
            Pictures[name] = new WeakReference<Bitmap>(picture);
            return picture;
        }
        finally
        {
            Loading.Remove(name);
        }
    }

    private static async Task<Bitmap> ReadAsync(IPictureStore store, string name)
    {
        await using var stream = await store.OpenAsync(name);
        return await Task.Run(() => new Bitmap(stream));
    }

    private static async Task<Bitmap> StackAsync(IEnumerable<string> names)
    {
        var layers = (await Task.WhenAll(names.Select(name => GetAsync(name).AsTask()))).OfType<Bitmap>().ToList();
        var picture = new RenderTargetBitmap(layers[0].PixelSize, layers[0].Dpi);
        using var context = picture.CreateDrawingContext();
        foreach (var layer in layers)
            context.DrawImage(layer, new Rect(picture.Size));
        return picture;
    }
}
