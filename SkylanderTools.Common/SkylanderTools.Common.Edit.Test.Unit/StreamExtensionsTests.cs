using SkylanderTools.Common.Edit.Extensions;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

// Calls use the static class name, not instance-call syntax: net8.0's own Stream already declares
// ReadExactly/ReadExactlyAsync, which would silently shadow this netstandard2.0 polyfill otherwise.
public class StreamExtensionsTests
{
    [Fact]
    public void ReadExactly_FillsBuffer()
    {
        // Arrange
        using var stream = new MemoryStream([1, 2, 3, 4, 5]);
        var buffer = new byte[5];

        // Act
        StreamExtensions.ReadExactly(stream, buffer);

        // Assert
        Assert.Equal([1, 2, 3, 4, 5], buffer);
    }

    [Fact]
    public void ReadExactly_StreamShorterThanBuffer_Throws()
    {
        // Arrange
        using var stream = new MemoryStream([1, 2, 3]);
        var buffer = new byte[5];

        // Act & Assert
        Assert.Throws<EndOfStreamException>(() => StreamExtensions.ReadExactly(stream, buffer));
    }

    [Fact]
    public void ReadExactly_ReadsAcrossMultipleUnderlyingChunks()
    {
        // Arrange
        using var stream = new ChunkedReadStream([1, 2, 3, 4, 5, 6], maxBytesPerRead: 2);
        var buffer = new byte[6];

        // Act
        StreamExtensions.ReadExactly(stream, buffer);

        // Assert
        Assert.Equal([1, 2, 3, 4, 5, 6], buffer);
    }

    [Fact]
    public void ReadExactly_NullStream_Throws()
    {
        // Arrange
        Stream? stream = null;

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => StreamExtensions.ReadExactly(stream!, new byte[1]));
    }

    [Fact]
    public void ReadExactly_NullBuffer_Throws()
    {
        // Arrange
        using var stream = new MemoryStream([1]);

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => StreamExtensions.ReadExactly(stream, null!));
    }

    [Fact]
    public async Task ReadExactlyAsync_FillsBuffer()
    {
        // Arrange
        using var stream = new MemoryStream([1, 2, 3, 4, 5]);
        var buffer = new byte[5];

        // Act
        await StreamExtensions.ReadExactlyAsync(stream, buffer);

        // Assert
        Assert.Equal([1, 2, 3, 4, 5], buffer);
    }

    [Fact]
    public async Task ReadExactlyAsync_StreamShorterThanBuffer_Throws()
    {
        // Arrange
        using var stream = new MemoryStream([1, 2, 3]);
        var buffer = new byte[5];

        // Act & Assert
        await Assert.ThrowsAsync<EndOfStreamException>(() => StreamExtensions.ReadExactlyAsync(stream, buffer));
    }

    [Fact]
    public async Task ReadExactlyAsync_NullStream_Throws()
    {
        // Arrange
        Stream? stream = null;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => StreamExtensions.ReadExactlyAsync(stream!, new byte[1]));
    }

    [Fact]
    public async Task ReadExactlyAsync_NullBuffer_Throws()
    {
        // Arrange
        using var stream = new MemoryStream([1]);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() => StreamExtensions.ReadExactlyAsync(stream, null!));
    }

    /// Returns at most <paramref name="maxBytesPerRead"/> bytes per <see cref="Read"/> call, to
    /// exercise ReadExactly's loop-until-full behavior instead of MemoryStream's single-shot read.
    private sealed class ChunkedReadStream(byte[] data, int maxBytesPerRead) : Stream
    {
        private int _position;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => data.Length;
        public override long Position { get => _position; set => throw new NotSupportedException(); }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var toCopy = Math.Min(Math.Min(count, maxBytesPerRead), data.Length - _position);
            Array.Copy(data, _position, buffer, offset, toCopy);
            _position += toCopy;
            return toCopy;
        }

        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
