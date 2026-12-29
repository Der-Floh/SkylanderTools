using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;
using SkylanderTools.Common.Core.Data;
using SkylanderTools.Common.Core.Data.Catalog;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Service;

public sealed class SkyAssetServiceTests
{
    [Theory]
    [InlineData(5, HatDesign.Newest, "Hat/5.webp")]
    [InlineData(5, HatDesign.Original, "Hat/Original/5.webp")]
    [InlineData(260, HatDesign.Newest, "Hat/260.webp")]
    [InlineData(260, HatDesign.Original, "Hat/260.webp")]
    [InlineData(300, HatDesign.Original, null)]
    public void AHatThatNoLaterGameChanged_HasTheSamePictureInBothDesigns(int hatId, HatDesign design, string? expected)
    {
        var assets = new SkyAssetService(new PictureList("Hat/5.webp", "Hat/Original/5.webp", "Hat/260.webp"));

        Assert.Equal(expected, assets.GetHatPicture(hatId, design));
    }

    [Theory]
    [InlineData(true, true, "Frame_Magic_Top Frame_Air_Bottom 1001 2008 1001_Belt")]
    [InlineData(true, false, "Frame_Magic_Top Frame_None_Bottom 1008_Missing 2008")]
    [InlineData(false, true, "Frame_None_Top Frame_Air_Bottom 1001 2001_Missing 1001_Belt")]
    public void SwapForceFigure_IsPutTogetherFromItsHalves(bool hasTop, bool hasBottom, string expected)
    {
        var layers = expected.Split(' ').Select(layer => $"SwapForce/{layer}.webp").ToArray();
        var assets = new SkyAssetService(new PictureList(layers));

        Assert.Equal(string.Join('+', layers), assets.GetSwapForcePicture(CreateFigure(hasTop ? 2008 : null, hasBottom ? 1001 : null)));
    }

    [Fact]
    public void SwapForceFigureWithoutPictures_HasAPlaceholder()
        => Assert.Equal("Placeholder.webp", new SkyAssetService(new PictureList("SwapForce/2008.webp")).GetSwapForcePicture(CreateFigure(2008, 1001)));

    private static SwapForceFigure CreateFigure(int? top, int? bottom) => new(
        top is null ? null : new SkylanderEntry { Id = top, Element = SkylanderElement.Magic, SubType = SkylanderSubType.Swappable },
        bottom is null ? null : new SkylanderEntry { Id = bottom, Element = SkylanderElement.Air, SubType = SkylanderSubType.Swappable });

    private sealed class PictureList(params string[] names) : IPictureStore
    {
        public bool Contains(string name) => names.Contains(name);

        public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
