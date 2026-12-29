using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

using Avalonia.Headless.XUnit;

using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Avalonia.Testing;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Accents;

/// <summary>Keeps the icons of both apps tidy: all of them are in one folder and one list, are used and are stored only once.</summary>
public sealed partial class IconTests
{
    private const string IconsUri = "avares://SkylanderTools.Common.Avalonia/Assets/Icons/";
    private const string ElementFolder = "Skylanders/Elements/";

    private static readonly string Library = Path.GetFullPath(Path.Combine(GetTestDirectory(), "..", "..", "SkylanderTools.Common.Avalonia"));
    private static readonly string IconFolder = Path.Combine(Library, "Assets", "Icons");
    private static readonly string List = File.ReadAllText(Path.Combine(Library, "Accents", "Icons.axaml"));
    private static readonly SkyAssetService Assets = new(new EmptyPictureStore());

    private static readonly IReadOnlyDictionary<string, string> Icons = Directory
        .EnumerateFiles(IconFolder, "*.svg", SearchOption.AllDirectories)
        .ToDictionary(path => Path.GetRelativePath(IconFolder, path).Replace('\\', '/'), File.ReadAllText);

    private static IEnumerable<KeyValuePair<string, string>> SingleColourIcons => Icons.Where(icon => !icon.Key.StartsWith(ElementFolder, StringComparison.Ordinal));

    private static string PlaceholderSymbol => Assets.GetSubTypeSymbol("Unknown");

    private static IEnumerable<string> FigureSymbols =>
    [
        .. Enum.GetValues<SkylanderElement>().Select(Assets.GetElementSymbol),
        .. Enum.GetValues<SkyObjectType>().Select(Assets.GetTypeSymbol),
        .. Enum.GetNames<SkylanderSubType>().Select(Assets.GetSubTypeSymbol),
        .. Enum.GetNames<ItemSubType>().Select(Assets.GetSubTypeSymbol),
        .. Enum.GetNames<TrapSubType>().Select(Assets.GetSubTypeSymbol),
    ];

    [Fact]
    public void AllIcons_AreInTheSharedLibrary()
        => Assert.Equal(Icons.Count, FindSources("*.svg").Count(path => !path.Contains("Artwork") && !path.Contains("wwwroot")));

    [Fact]
    public void NoDrawing_IsStoredTwice()
    {
        var copies = SingleColourIcons.GroupBy(icon => string.Concat(Drawing.Matches(icon.Value).Select(path => path.Groups[1].Value)), icon => icon.Key)
            .Where(icons => icons.Count() > 1)
            .Select(icons => string.Join(" / ", icons));

        Assert.Empty(copies);
    }

    [Fact]
    public void AllIconsButTheElements_TakeTheColourOfTheText()
        => Assert.All(SingleColourIcons, icon =>
            Assert.Equal(["currentColor"], Colour.Matches(icon.Value).Select(colour => colour.Groups[1].Value).Distinct()));

    [AvaloniaFact]
    public void EveryIcon_IsInTheListOrBelongsToAKindOfFigure()
    {
        var known = ListedFile.Matches(List).Select(file => file.Groups[1].Value)
            .Concat(FigureSymbols.Append(PlaceholderSymbol).Select(path => path[IconsUri.Length..]));

        Assert.Equal(Icons.Keys.Order(StringComparer.Ordinal), known.Distinct().Order(StringComparer.Ordinal));
    }

    [AvaloniaFact]
    public void EveryKindOfFigure_HasItsOwnSymbol()
        => Assert.DoesNotContain(PlaceholderSymbol, FigureSymbols);

    [Fact]
    public void EveryIconInTheList_IsUsed()
    {
        var sources = FindSources("*.axaml").Concat(FindSources("*.cs"))
            .Where(path => !path.EndsWith("Icons.axaml", StringComparison.Ordinal) && !path.Contains(".Tests"))
            .Select(File.ReadAllText).ToList();

        Assert.All(ListedKey.Matches(List).Select(key => key.Groups[1].Value), key =>
            Assert.Contains(sources, source => Regex.IsMatch(source, $@"\b{key}\b")));
    }

    private static IEnumerable<string> FindSources(string pattern)
        => Directory.EnumerateFiles(Path.GetFullPath(Path.Combine(Library, "..", "..")), pattern, SearchOption.AllDirectories)
            .Where(path => !BuildOutput.IsMatch(path));

    private static string GetTestDirectory([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;

    [GeneratedRegex(@"\bd=""([^""]+)""")]
    private static partial Regex Drawing { get; }

    [GeneratedRegex(@"\bfill=""([^""]+)""")]
    private static partial Regex Colour { get; }

    [GeneratedRegex(@"Assets/Icons/([^""]+)""")]
    private static partial Regex ListedFile { get; }

    [GeneratedRegex(@"x:Key=""(\w+)""")]
    private static partial Regex ListedKey { get; }

    [GeneratedRegex(@"[\\/](bin|obj|TestResults)[\\/]")]
    private static partial Regex BuildOutput { get; }
}
