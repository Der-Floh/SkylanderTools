using SkylanderTools.Common.Core.Data.Catalog;
using SkylanderTools.Common.Core.Data.Figures;

namespace SkylanderTools.Common.Edit.Service.SkyFileSerializer;

/// <summary>Converts between raw `.sky` file bytes and in-memory <see cref="SkyFile"/> models.</summary>
/// <remarks>Reading and writing a file without edits gives back the same bytes. A figure no game has used
/// yet stays blank until the first value is set.</remarks>
public interface ISkyFileSerializer
{
    /// <summary>Tells what figure the bytes belong to, or returns <see langword="null"/> if it is unknown.</summary>
    /// <param name="data">The file's raw bytes. The first 32 of them are enough.</param>
    SkyObjectEntry? Identify(byte[] data);

    /// <summary>Deserializes a raw byte buffer into a <see cref="SkyFile"/>, decrypting it if necessary.</summary>
    /// <param name="data">The file's raw bytes. Must be exactly <see cref="SkyFile.FileSize"/> bytes.</param>
    SkyFile Deserialize(byte[] data);

    /// <summary>Reads and deserializes a `.sky` file from a stream.</summary>
    /// <param name="stream">The stream to read from.</param>
    SkyFile Deserialize(Stream stream);

    /// <summary>Reads and deserializes a `.sky` file from a stream, asynchronously.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="cancellationToken">A token to cancel the read.</param>
    Task<SkyFile> DeserializeAsync(Stream stream, CancellationToken cancellationToken = default);

    /// <summary>Serializes a file's current state back into raw bytes, with updated checksums.</summary>
    /// <param name="file">The file to serialize.</param>
    /// <param name="format">The output encoding, or <see langword="null"/> to keep the one the file was read in.</param>
    byte[] Serialize(SkyFile file, SkyFileFormat? format = null);

    /// <summary>Serializes a file's current state and writes it to a stream.</summary>
    /// <param name="file">The file to serialize.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="format">The output encoding, or <see langword="null"/> to keep the one the file was read in.</param>
    void Serialize(SkyFile file, Stream stream, SkyFileFormat? format = null);

    /// <summary>Serializes a file's current state and writes it to a stream, asynchronously.</summary>
    /// <param name="file">The file to serialize.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="format">The output encoding, or <see langword="null"/> to keep the one the file was read in.</param>
    /// <param name="cancellationToken">A token to cancel the write.</param>
    Task SerializeAsync(SkyFile file, Stream stream, SkyFileFormat? format = null, CancellationToken cancellationToken = default);

    /// <summary>Has to be called after a file was saved and stays in use. Makes the next save build on this one,
    /// so that it goes to the other copy of the save data again. The values of the file stay as they are.</summary>
    /// <param name="file">The file that was saved.</param>
    /// <param name="dump">The bytes it was saved as.</param>
    void ContinueFrom(SkyFile file, byte[] dump);
}
