using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Shows a picture of the figures by its name in the picture store, as soon as it is there.</summary>
public sealed class AssetImage : Image
{
    public static readonly StyledProperty<string?> PictureProperty = AvaloniaProperty.Register<AssetImage, string?>(nameof(Picture));

    // The pictures are shown much smaller than they are, which needs a filter that looks at all of their pixels.
    public AssetImage() => RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.MediumQuality);

    /// <summary>The name of the picture, for example <c>Skylander/16_0x0000.webp</c>.</summary>
    public string? Picture
    {
        get => GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PictureProperty)
            Show(change.GetNewValue<string?>());
    }

    private void Show(string? name)
    {
        if (string.IsNullOrEmpty(name))
        {
            Source = null;
            return;
        }

        var loading = PictureCache.GetAsync(name);
        if (loading.IsCompletedSuccessfully)
        {
            Source = loading.Result;
            return;
        }

        Source = null;
        _ = ShowLaterAsync(name, loading.AsTask());
    }

    private async Task ShowLaterAsync(string name, Task<Bitmap?> loading)
    {
        try
        {
            var picture = await loading;
            if (Picture == name)
                Source = picture;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException)
        {
            // Without its picture, for example while offline, the figure can still be used.
        }
    }
}
