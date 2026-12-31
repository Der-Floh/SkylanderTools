using SkiaSharp;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

namespace SkylanderTools.Common.Avalonia.Desktop.FileTypes;

/// <summary>Makes the icons that Windows Explorer shows in its small views, one file for each figure. The library that Explorer asks for them
/// only reads the two numbers of a figure from its file, so the names of the icons tell it which one to take: it looks for the character and its
/// variant, then for the character and the design of the variant without its year, and then for the character alone.</summary>
internal sealed class FigureIcons(FigurePictures pictures, ISkylanderRepository repository)
{
    /// <summary>The icon for everything that isn't a figure with a picture.</summary>
    public const string GeneralIcon = "figure-file.ico";

    private const string Extension = ".ico";
    private const int YearCount = 16;
    private const int YearShift = 12;
    private const int DesignMask = 0x0FFF;

    private static readonly int[] Sizes = [16, 20, 24, 32, 40, 48];

    private readonly Lazy<IReadOnlyDictionary<string, SkyObjectEntry>> _figures = new(() => NameFigures(repository));

    /// <summary>The file name of each icon, and the figure on it.</summary>
    public IReadOnlyDictionary<string, SkyObjectEntry> Figures => _figures.Value;

    /// <summary>Makes all icons that a folder doesn't have yet.</summary>
    /// <returns>Whether there were any.</returns>
    public async Task<bool> DrawMissingAsync(string folder, CancellationToken cancellationToken)
    {
        var existing = Directory.EnumerateFiles(folder, "*" + Extension).Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var missing = Figures.Where(icon => !existing.Contains(icon.Key)).ToList();
        var options = new ParallelOptions { CancellationToken = cancellationToken, MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) };
        await Parallel.ForEachAsync(missing, options, (icon, _) =>
        {
            Write(Path.Combine(folder, icon.Key), Draw(icon.Value));
            return ValueTask.CompletedTask;
        });
        return missing.Count > 0;
    }

    /// <summary>Writes the icon for everything that isn't a figure with a picture.</summary>
    public static void WriteGeneralIcon(string folder) => Write(Path.Combine(folder, GeneralIcon), ReadGeneralIcon());

    private byte[] Draw(SkyObjectEntry figure)
    {
        if (!pictures.Contains(figure))
            return ReadGeneralIcon();

        using var file = new MemoryStream();
        IconFile.Write(file, [.. pictures.Draw(figure, Sizes).Select(Encode)]);
        return file.ToArray();
    }

    private static (int Size, byte[] Content) Encode(SKBitmap picture)
    {
        using (picture)
        using (var content = picture.Encode(SKEncodedImageFormat.Png, quality: 100))
            return (picture.Width, content.ToArray());
    }

    private static byte[] ReadGeneralIcon()
    {
        using var icon = typeof(FigureIcons).Assembly.GetManifestResourceStream(GeneralIcon)!;
        using var content = new MemoryStream();
        icon.CopyTo(content);
        return content.ToArray();
    }

    // The app can be closed at any moment, and Explorer must never find half an icon.
    private static void Write(string path, byte[] content)
    {
        var partialPath = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName());
        File.WriteAllBytes(partialPath, content);
        File.Move(partialPath, path, overwrite: true);
    }

    private static Dictionary<string, SkyObjectEntry> NameFigures(ISkylanderRepository repository)
        => repository.Games
            .SelectMany(game => game.Entries)
            .Where(entry => entry is { Id: not null, VariantNumber: not null })
            .GroupBy(entry => (ushort)entry.Id!.Value)
            .SelectMany(character => NameFigures(repository, character.Key, character.SelectMany(entry => entry.VariantNumbers)))
            .ToDictionary(icon => icon.Name + Extension, icon => icon.Figure);

    private static IEnumerable<(string Name, SkyObjectEntry Figure)> NameFigures(ISkylanderRepository repository, ushort characterId, IEnumerable<ushort> variants)
    {
        var character = repository.FindEntry(characterId)!;
        yield return ($"{characterId}", character);

        foreach (var design in variants.Select(variant => variant & DesignMask).Distinct())
        {
            var figures = Enumerable.Range(0, YearCount)
                .Select(year => (ushort)((year << YearShift) | design))
                .ToLookup(variant => repository.FindEntry(characterId, variant) ?? character);
            var figureOfMostYears = figures.MaxBy(years => years.Count())!.Key;
            if (figureOfMostYears != character)
                yield return ($"{characterId}_{design:X3}", figureOfMostYears);
            foreach (var otherFigure in figures.Where(years => years.Key != figureOfMostYears))
            {
                foreach (var variant in otherFigure)
                    yield return ($"{characterId}_{variant:X4}", otherFigure.Key);
            }
        }
    }
}
