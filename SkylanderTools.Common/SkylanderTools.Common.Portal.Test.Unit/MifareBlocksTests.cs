using SkylanderTools.Common.Core.Protocol;

using Xunit;

namespace SkylanderTools.Common.Portal.Test.Unit;

public class MifareBlocksTests
{
    [Fact]
    public void IsWritable_ExcludesHeaderTrailersAndTheLastBlockOfEachArea()
    {
        // Arrange: locks in the exact set, since a wrong write can brick a figure.
        var protectedBlocks = Enumerable.Range(0, 8)
            .Concat(Enumerable.Range(0, 16).Select(sector => (sector * 4) + 3))
            .Append(34)
            .Append(62)
            .ToHashSet();

        // Act & Assert
        for (var block = 0; block < MifareBlocks.Count; block++)
            Assert.Equal(!protectedBlocks.Contains(block), MifareBlocks.IsWritable(block));
    }
}
