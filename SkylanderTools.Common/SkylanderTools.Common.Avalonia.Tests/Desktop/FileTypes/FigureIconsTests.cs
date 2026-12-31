using SkiaSharp;

using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Repository;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop.FileTypes;

public sealed class FigureIconsTests : IDisposable
{
    private const string SpyroIcon = "16.ico";
    private const string BoomJetIcon = "2000.ico";
    private const string IconWithoutPicture = "999.ico";

    private static readonly SkylanderRepository Repository = new();
    private static readonly FigureIcons Icons = new(FigureFiles.Pictures, Repository);

    private readonly TemporaryFolder _folder = new();
    private readonly string _iconFolder;

    public FigureIconsTests() => _iconFolder = Directory.CreateDirectory(_folder.Combine("icons")).FullName;

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void TheNames_LeadToTheFigureThatTheAppFinds()
    {
        var variants = Repository.Games
            .SelectMany(game => game.Entries)
            .Where(entry => entry is { Id: not null, VariantNumber: not null })
            .SelectMany(entry => entry.VariantNumbers.Append((ushort)0x0ABC), (entry, variant) => (Id: (ushort)entry.Id!, Design: variant & 0x0FFF))
            .Distinct()
            .SelectMany(_ => Enumerable.Range(0, 16), (figure, year) => (figure.Id, Variant: (ushort)((year << 12) | figure.Design)))
            .ToList();

        Assert.True(variants.Count > 10_000);
        Assert.All(variants, figure => Assert.Same(FindInApp(figure.Id, figure.Variant), FindByName(figure.Id, figure.Variant)));
    }

    [Fact]
    public async Task OnlyMissingIcons_AreMade()
    {
        string[] missing = [SpyroIcon, BoomJetIcon, IconWithoutPicture];
        CreateAllExcept(missing);

        Assert.True(await Icons.DrawMissingAsync(_iconFolder, TestContext.Current.CancellationToken));

        Assert.Equal(missing.Order(), Directory.EnumerateFiles(_iconFolder).Where(path => new FileInfo(path).Length > 0).Select(Path.GetFileName).Order());
        Assert.Equal(Icons.Figures.Count, Directory.GetFiles(_iconFolder).Length);
        Assert.False(await Icons.DrawMissingAsync(_iconFolder, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnIcon_HasTheSizesOfTheSmallViews()
    {
        CreateAllExcept(SpyroIcon);

        await Icons.DrawMissingAsync(_iconFolder, TestContext.Current.CancellationToken);

        Assert.Equal([16, 20, 24, 32, 40, 48], ReadSizes(Path.Combine(_iconFolder, SpyroIcon)));
    }

    [Fact]
    public async Task AFigureWithoutPicture_GetsTheGeneralIcon()
    {
        CreateAllExcept(IconWithoutPicture);
        FigureIcons.WriteGeneralIcon(_iconFolder);

        await Icons.DrawMissingAsync(_iconFolder, TestContext.Current.CancellationToken);

        Assert.Equal(File.ReadAllBytes(Path.Combine(_iconFolder, FigureIcons.GeneralIcon)), File.ReadAllBytes(Path.Combine(_iconFolder, IconWithoutPicture)));
        Assert.Equal([16, 20, 24, 32, 40, 48, 64, 256], ReadSizes(Path.Combine(_iconFolder, FigureIcons.GeneralIcon)));
    }

    [Fact]
    public async Task WhenTheAppCloses_TheRemainingIconsWait()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Icons.DrawMissingAsync(_iconFolder, new CancellationToken(canceled: true)));

        Assert.Empty(Directory.GetFiles(_iconFolder));
    }

    private static SkyObjectEntry FindInApp(ushort characterId, ushort variant) => Repository.FindEntry(characterId, variant) ?? Repository.FindEntry(characterId)!;

    // Like FindIcon in the library for Windows Explorer.
    private static SkyObjectEntry FindByName(ushort characterId, ushort variant)
        => new[] { $"{characterId}_{variant:X4}.ico", $"{characterId}_{variant & 0x0FFF:X3}.ico", $"{characterId}.ico" }
            .Select(name => Icons.Figures.GetValueOrDefault(name))
            .OfType<SkyObjectEntry>()
            .First();

    private void CreateAllExcept(params string[] names)
    {
        foreach (var name in Icons.Figures.Keys.Except(names))
            File.WriteAllBytes(Path.Combine(_iconFolder, name), []);
    }

    private static List<int> ReadSizes(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        Assert.Equal((0, 1), (reader.ReadUInt16(), reader.ReadUInt16()));
        var images = Enumerable.Range(0, reader.ReadUInt16()).Select(_ =>
        {
            reader.ReadBytes(8);
            return (Length: reader.ReadInt32(), Offset: reader.ReadInt32());
        }).ToList();
        return [.. images.Select(image =>
        {
            reader.BaseStream.Position = image.Offset;
            using var picture = SKBitmap.Decode(reader.ReadBytes(image.Length));
            Assert.Equal(picture.Width, picture.Height);
            return picture.Width;
        })];
    }
}
