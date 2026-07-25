using SkylanderTools.Common.Edit.Extensions;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class ByteExtensionsTests
{
    [Fact]
    public void Slice_ReturnsRequestedRange()
    {
        // Arrange
        byte[] source = [1, 2, 3, 4, 5];

        // Act
        var result = source.Slice(1, 3);

        // Assert
        Assert.Equal([2, 3, 4], result);
    }

    [Fact]
    public void Slice_ZeroLength_ReturnsEmptyArray()
    {
        // Arrange
        byte[] source = [1, 2, 3];

        // Act
        var result = source.Slice(1, 0);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void Slice_DoesNotMutateSource()
    {
        // Arrange
        byte[] source = [1, 2, 3, 4, 5];

        // Act
        var result = source.Slice(0, 2);
        result[0] = 99;

        // Assert
        Assert.Equal(1, source[0]);
    }

    [Fact]
    public void Slice_NullSource_Throws()
    {
        // Arrange
        byte[]? source = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => source!.Slice(0, 1));
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, -1)]
    [InlineData(4, 2)]
    public void Slice_OffsetOrLengthOutsideSource_Throws(int offset, int length)
    {
        // Arrange
        byte[] source = [1, 2, 3, 4, 5];

        // Act & Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => source.Slice(offset, length));
    }
}
