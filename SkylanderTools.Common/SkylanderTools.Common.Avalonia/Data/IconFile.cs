namespace SkylanderTools.Common.Avalonia.Data;

/// <summary>Writes icon files for Windows.</summary>
public static class IconFile
{
    private const int HeaderLength = 6;
    private const int EntryLength = 16;
    private const ushort IconType = 1;
    private const ushort ColorPlanes = 1;
    private const ushort BitsPerPixel = 32;

    /// <summary>Writes an icon in several sizes.</summary>
    /// <param name="output">Where the file goes.</param>
    /// <param name="images">The width of each square image in pixels, which has to be less than 256, and the image as a PNG file.</param>
    public static void Write(Stream output, IReadOnlyList<(int Size, byte[] Content)> images)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(images);

        using var writer = new BinaryWriter(output, System.Text.Encoding.UTF8, leaveOpen: true);
        writer.Write((ushort)0);
        writer.Write(IconType);
        writer.Write((ushort)images.Count);

        var offset = HeaderLength + (EntryLength * images.Count);
        foreach (var (size, content) in images)
        {
            writer.Write((byte)size);
            writer.Write((byte)size);
            writer.Write((ushort)0);
            writer.Write(ColorPlanes);
            writer.Write(BitsPerPixel);
            writer.Write(content.Length);
            writer.Write(offset);
            offset += content.Length;
        }
        foreach (var (_, content) in images)
            writer.Write(content);
    }
}
