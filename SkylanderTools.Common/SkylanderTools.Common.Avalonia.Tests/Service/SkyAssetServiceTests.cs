using SkylanderTools.Common.Avalonia.Data.Settings;
using SkylanderTools.Common.Avalonia.Repository.PictureRepo;
using SkylanderTools.Common.Avalonia.Service.SkyAssetServ;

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

    private sealed class PictureList(params string[] names) : IPictureStore
    {
        public bool Contains(string name) => names.Contains(name);

        public ValueTask<Stream> OpenAsync(string name, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
