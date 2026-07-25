namespace SkylanderTools.Common.Edit.Extensions;

/// <summary>Extension helpers for <see cref="Stream"/>.</summary>
public static class StreamExtensions
{
    /// <summary>Reads until <paramref name="buffer"/> is completely filled.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="buffer">The buffer to fill.</param>
    /// <exception cref="EndOfStreamException">The stream ended before the buffer was filled.</exception>
    public static void ReadExactly(this Stream stream, byte[] buffer)
    {
        if (stream is null)
            throw new ArgumentNullException(nameof(stream));

        if (buffer is null)
            throw new ArgumentNullException(nameof(buffer));

        var offset = 0;

        while (offset < buffer.Length)
        {
            var bytesRead = stream.Read(buffer, offset, buffer.Length - offset);
            if (bytesRead == 0)
                throw new EndOfStreamException();

            offset += bytesRead;
        }
    }

    /// <summary>Reads until <paramref name="buffer"/> is completely filled.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="buffer">The buffer to fill.</param>
    /// <param name="cancellationToken">A token to cancel the read.</param>
    /// <exception cref="EndOfStreamException">The stream ended before the buffer was filled.</exception>
    public static async Task ReadExactlyAsync(this Stream stream, byte[] buffer, CancellationToken cancellationToken = default)
    {
        if (stream is null)
            throw new ArgumentNullException(nameof(stream));

        if (buffer is null)
            throw new ArgumentNullException(nameof(buffer));

        var offset = 0;

        while (offset < buffer.Length)
        {
            var bytesRead = await stream.ReadAsync(buffer, offset, buffer.Length - offset, cancellationToken).ConfigureAwait(false);
            if (bytesRead == 0)
                throw new EndOfStreamException();

            offset += bytesRead;
        }
    }
}
