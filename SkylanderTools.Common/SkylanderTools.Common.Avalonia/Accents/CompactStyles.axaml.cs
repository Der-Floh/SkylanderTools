using Avalonia.Markup.Xaml;
using Avalonia.Styling;

namespace SkylanderTools.Common.Avalonia.Accents;

/// <summary>The smaller sizes of the compact density, added on top of the other styles while it is chosen.</summary>
public sealed partial class CompactStyles : Styles
{
    public CompactStyles() => AvaloniaXamlLoader.Load(this);
}
