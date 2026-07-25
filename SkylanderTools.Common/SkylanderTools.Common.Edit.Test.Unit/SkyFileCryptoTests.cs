using SkylanderTools.Common.Edit.Crypto;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

public class SkyFileCryptoTests
{
    private static byte[] BuildFilledBuffer()
    {
        var data = new byte[1024];
        for (var i = 0; i < data.Length; i++)
            data[i] = (byte)(i % 251);
        return data;
    }

    [Fact]
    public void EncryptThenDecrypt_RestoresOriginalBytes()
    {
        // Arrange
        var original = BuildFilledBuffer();
        var data = (byte[])original.Clone();

        // Act
        SkyFileCrypto.Encrypt(data);
        SkyFileCrypto.Decrypt(data);

        // Assert
        Assert.Equal(original, data);
    }

    [Fact]
    public void Encrypt_ChangesANonSkippedBlock()
    {
        // Arrange: block 8 is not a header/trailer block, so it must actually be transformed.
        var original = BuildFilledBuffer();
        var data = (byte[])original.Clone();
        const int block8Offset = 8 * 16;

        // Act
        SkyFileCrypto.Encrypt(data);

        // Assert
        Assert.NotEqual(original.AsSpan(block8Offset, 16).ToArray(), data.AsSpan(block8Offset, 16).ToArray());
    }

    [Theory]
    [InlineData(0)]   // header block
    [InlineData(7)]   // last header block
    [InlineData(3)]   // first trailer block
    [InlineData(34)]  // fixed plaintext block
    [InlineData(62)]  // fixed plaintext block
    public void Encrypt_LeavesSkippedBlocksAsPlaintext(int blockIndex)
    {
        // Arrange
        var original = BuildFilledBuffer();
        var data = (byte[])original.Clone();
        var offset = blockIndex * 16;

        // Act
        SkyFileCrypto.Encrypt(data);

        // Assert
        Assert.Equal(original.AsSpan(offset, 16).ToArray(), data.AsSpan(offset, 16).ToArray());
    }

    [Fact]
    public void ComputeMd5_KnownVector_MatchesRfc1321CheckValue()
    {
        // Arrange: RFC 1321's published MD5("abc") test vector.
        var input = System.Text.Encoding.ASCII.GetBytes("abc");

        // Act
        var hash = SkyFileCrypto.ComputeMd5(input);

        // Assert
        Assert.Equal("900150983cd24fb0d6963f7d28e17f72", Convert.ToHexString(hash).ToLowerInvariant());
    }

    [Fact]
    public void TransformAesBlock_KnownVector_MatchesFips197TestVector()
    {
        // Arrange: FIPS-197 Appendix B's published AES-128 test vector.
        var key = Convert.FromHexString("000102030405060708090a0b0c0d0e0f");
        var plaintext = Convert.FromHexString("00112233445566778899aabbccddeeff");

        // Act
        var ciphertext = SkyFileCrypto.TransformAesBlock(key, plaintext, encrypt: true);

        // Assert
        Assert.Equal("69c4e0d86a7b0430d8cdb78070b4c55a", Convert.ToHexString(ciphertext).ToLowerInvariant());
    }

    [Fact]
    public void TransformAesBlock_EncryptThenDecrypt_RestoresOriginalBlock()
    {
        // Arrange
        var key = SkyFileCrypto.ComputeMd5(BuildFilledBuffer());
        var original = BuildFilledBuffer().AsSpan(0, 16).ToArray();

        // Act
        var encrypted = SkyFileCrypto.TransformAesBlock(key, original, encrypt: true);
        var decrypted = SkyFileCrypto.TransformAesBlock(key, encrypted, encrypt: false);

        // Assert
        Assert.Equal(original, decrypted);
    }
}
