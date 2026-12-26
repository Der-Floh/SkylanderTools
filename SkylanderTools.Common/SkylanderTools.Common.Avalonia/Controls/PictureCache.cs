using Avalonia.Media.Imaging;

using SkylanderTools.Common.Avalonia.Repository.PictureRepo;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Loads each picture once while it is shown somewhere. Only for the UI thread.</summary>
public static class PictureCache
{
    private static readonly Dictionary<string, WeakReference<Bitmap>> Pictures = [];
    private static readonly Dictionary<string, Task<Bitmap>> Loading = [];

    /// <summary>Where the pictures come from. Set by the app when it starts, since controls can't be given services.</summary>
    public static IPictureStore? Store { get; set; }

    /// <summary>Loads a picture, which finishes at once if it is known already.</summary>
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
            await using var stream = await store.OpenAsync(name);
            var picture = await Task.Run(() => new Bitmap(stream));
            Pictures[name] = new WeakReference<Bitmap>(picture);
            return picture;
        }
        finally
        {
            Loading.Remove(name);
        }
    }
}
