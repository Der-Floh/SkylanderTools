using System.Buffers.Binary;

using SkiaSharp;

using SkylanderTools.Common.Avalonia.Assets;
using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Core.Repository;
using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop.FileTypes;

public sealed class PictureCommandTests : IDisposable
{
    private const ushort Spyro = 16;
    private const ushort BoomJetTop = 2000;
    private const ushort BoomJetBottom = 1000;

    private static readonly SkyFileSerializer Serializer = new(new SkylanderRepository());

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Theory]
    [InlineData(16, 16)]
    [InlineData(256, 256)]
    [InlineData(1024, 350)]
    public void AFigureFile_GetsAPictureThatIsNotLargerThanTheOriginal(int size, int expectedSize)
    {
        var filePath = WriteFigure(Spyro, 0);
        var picturePath = _folder.Combine("picture.png");

        Assert.Equal(0, Run(filePath, picturePath, $"{size}"));

        using var picture = SKBitmap.Decode(picturePath);
        Assert.Equal((expectedSize, expectedSize), (picture.Width, picture.Height));
        Assert.Equal(0, picture.GetPixel(0, 0).Alpha);
        Assert.Equal(byte.MaxValue, picture.GetPixel(expectedSize / 2, expectedSize / 2).Alpha);
    }

    [Fact]
    public void TheHalvesOfAFigure_CanBeToldApart()
    {
        using var top = Draw(BoomJetTop, 0x2000);
        using var bottom = Draw(BoomJetBottom, 0x2000);

        Assert.True(IsColorful(top, y: 0.35f) && !IsColorful(top, y: 0.75f));
        Assert.True(!IsColorful(bottom, y: 0.35f) && IsColorful(bottom, y: 0.75f));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1023)]
    [InlineData(1025)]
    public void AFileOfAnotherSize_GetsNoPicture(int length)
    {
        var filePath = _folder.Combine("other.sky");
        File.WriteAllBytes(filePath, new byte[length]);

        Assert.Equal(1, Run(filePath, _folder.Combine("picture.png"), "64"));
        Assert.False(File.Exists(_folder.Combine("picture.png")));
    }

    [Fact]
    public void AnUnknownFigure_GetsNoPicture()
        => Assert.Equal(1, Run(WriteFigure(60000, 0), _folder.Combine("picture.png"), "64"));

    [Fact]
    public void AMissingFile_OrAWrongSize_IsReported()
    {
        Assert.Equal(1, Run(_folder.Combine("missing.sky"), _folder.Combine("picture.png"), "64"));
        Assert.Equal(1, Run(WriteFigure(Spyro, 0), _folder.Combine("picture.png"), "large"));
        Assert.Equal(1, Run());
    }

    [Theory]
    [InlineData]
    [InlineData("figure.sky")]
    [InlineData("figure.sky", PictureCommand.Option)]
    public void OtherArguments_StartTheApp(params string[] args)
        => Assert.Null(PictureCommand.Run(args, EmbeddedPictureStore.Figures));

    [Fact]
    public void ForWindows_ThePixelsFollowTheirSize()
    {
        using var output = new MemoryStream();

        Assert.Equal(0, PictureCommand.WritePixels(new MemoryStream(CreateFigure(Spyro, 0)), output, 48, EmbeddedPictureStore.Figures));

        Assert.Equal(48, BinaryPrimitives.ReadInt32LittleEndian(output.ToArray()));
        Assert.Equal(4 + (48 * 48 * 4), output.Length);
    }

    private static int? Run(params string[] args) => PictureCommand.Run([PictureCommand.Option, .. args], EmbeddedPictureStore.Figures);

    private static byte[] CreateFigure(ushort characterId, ushort variant) => Serializer.Serialize(new SkyFileFactory(Serializer).Create(characterId, variant));

    private static bool IsColorful(SKBitmap picture, float y)
    {
        var colors = Enumerable.Range(0, picture.Width / 2).Select(x => picture.GetPixel((picture.Width / 4) + x, (int)(picture.Height * y)));
        return colors.Any(color => Math.Max(color.Red, Math.Max(color.Green, color.Blue)) - Math.Min(color.Red, Math.Min(color.Green, color.Blue)) > 60);
    }

    private SKBitmap Draw(ushort characterId, ushort variant)
    {
        var picturePath = _folder.Combine($"{characterId}.png");
        Assert.Equal(0, Run(WriteFigure(characterId, variant), picturePath, "256"));
        return SKBitmap.Decode(picturePath);
    }

    private string WriteFigure(ushort characterId, ushort variant)
    {
        var path = _folder.Combine($"{characterId}.sky");
        File.WriteAllBytes(path, CreateFigure(characterId, variant));
        return path;
    }
}
