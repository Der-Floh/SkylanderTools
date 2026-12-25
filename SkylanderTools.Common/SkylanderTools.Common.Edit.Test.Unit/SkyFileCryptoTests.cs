using SkylanderTools.Common.Core.Protocol;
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

    private static byte[] GetBlock(byte[] data, int block) => data.AsSpan(block * 16, 16).ToArray();

    [Fact]
    public void EncryptThenDecrypt_RestoresOriginalBytes()
    {
        // Arrange
        var original = BuildFilledBuffer();
        var data = (byte[])original.Clone();

        // Act
        SkyFileCrypto.Encrypt(data, default);
        SkyFileCrypto.Decrypt(data, default);

        // Assert
        Assert.Equal(original, data);
    }

    [Fact]
    public void Encrypt_TransformsEveryDataBlock_AndNothingElse()
    {
        // Arrange: real traps prove that the last block of each save area (34 and 62) is encrypted as well.
        var original = BuildFilledBuffer();
        var data = (byte[])original.Clone();

        // Act
        SkyFileCrypto.Encrypt(data, default);

        // Assert
        for (var block = 0; block < 64; block++)
        {
            var isDataBlock = block >= 8 && block % 4 != 3;
            Assert.Equal(isDataBlock, !GetBlock(original, block).SequenceEqual(GetBlock(data, block)));
        }
    }

    [Fact]
    public void BlankBlocks_StayBlank_InBothDirections()
    {
        // Arrange: a tag block that was never written holds zeros, which games don't decrypt.
        var data = BuildFilledBuffer();
        data.AsSpan(16 * 16, 16).Clear();
        var blankBlocks = BlankBlocks.Find(data);

        // Act & Assert
        SkyFileCrypto.Decrypt(data, blankBlocks);
        Assert.Equal(new byte[16], GetBlock(data, 16));
        SkyFileCrypto.Encrypt(data, blankBlocks);
        Assert.Equal(new byte[16], GetBlock(data, 16));
    }

    [Fact]
    public void BlankBlock_IsEncrypted_OnceItHoldsData()
    {
        // Arrange
        var data = BuildFilledBuffer();
        data.AsSpan(16 * 16, 16).Clear();
        var blankBlocks = BlankBlocks.Find(data);
        data[16 * 16] = 1;
        var plain = GetBlock(data, 16);

        // Act
        SkyFileCrypto.Encrypt(data, blankBlocks);

        // Assert
        Assert.NotEqual(plain, GetBlock(data, 16));
    }

    [Fact]
    public void ComputeMd5_KnownVector_MatchesRfc1321CheckValue()
    {
        // Arrange: RFC 1321's published MD5("abc") test vector.
        var input = "abc"u8.ToArray();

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
        Assert.Equal(plaintext, SkyFileCrypto.TransformAesBlock(key, ciphertext, encrypt: false));
    }
}
