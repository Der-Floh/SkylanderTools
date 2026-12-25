using System.Collections.Concurrent;

using Avalonia.Media;
using Avalonia.Svg.Skia;

using Svg.Model;

using DrawingColor = System.Drawing.Color;

namespace SkylanderTools.Common.Avalonia.Controls;

/// <summary>Reads each SVG file once per colour and shares the image between all controls that draw it, because reading is
/// slow, above all in the browser. The colour has to be part of that: changing it later would read the file again.</summary>
internal static class SvgImageCache
{
    private static readonly ConcurrentDictionary<(string Path, Color? Color), SvgImage> Images = new();

    /// <param name="path">The <c>avares://</c> path of the file.</param>
    /// <param name="color">What to paint wherever the file says <c>currentColor</c>.</param>
    public static SvgImage Get(string path, Color? color) => Images.GetOrAdd((path, color), static key => Load(key.Path, key.Color));

    private static SvgImage Load(string path, Color? color)
    {
        SvgParameters? parameters = color is { } painted
            ? new SvgParameters(null, null, DrawingColor.FromArgb(painted.A, painted.R, painted.G, painted.B))
            : null;
        return new SvgImage { Source = SvgSource.Load(path, baseUri: null, parameters), CurrentColor = color };
    }
}
