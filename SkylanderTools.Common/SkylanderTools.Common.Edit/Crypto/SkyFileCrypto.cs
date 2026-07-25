using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Parameters;

using SkylanderTools.Common.Core.Protocol;
using SkylanderTools.Common.Edit.Extensions;

namespace SkylanderTools.Common.Edit.Crypto;

/// <summary>Block-level AES encryption/decryption for `.sky` NFC file contents, matching Activision's own scheme.</summary>
/// <remarks>Uses BouncyCastle (pure managed, no native dependency) rather than
/// <see cref="System.Security.Cryptography"/>, which isn't implemented on browser-wasm - one
/// implementation for every platform, instead of a per-platform branch.</remarks>
internal static class SkyFileCrypto
{
    // ASCII copyright string - Activision's fixed key material for the AES key derivation below.
    private static ReadOnlySpan<byte> ActiKey =>
    [
        0x20, 0x43, 0x6F, 0x70, 0x79, 0x72, 0x69, 0x67, 0x68, 0x74, 0x20, 0x28, 0x43, 0x29, 0x20, 0x32,
        0x30, 0x31, 0x30, 0x20, 0x41, 0x63, 0x74, 0x69, 0x76, 0x69, 0x73, 0x69, 0x6F, 0x6E, 0x2E, 0x20,
        0x41, 0x6C, 0x6C, 0x20, 0x52, 0x69, 0x67, 0x68, 0x74, 0x73, 0x20, 0x52, 0x65, 0x73, 0x65, 0x72,
        0x76, 0x65, 0x64, 0x2E, 0x20
    ];

    /// <summary>Decrypts a file's NFC blocks in place.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    internal static void Decrypt(byte[] data) => Transform(data, encrypt: false);

    /// <summary>Encrypts a file's NFC blocks in place.</summary>
    /// <param name="data">The file's raw byte buffer.</param>
    internal static void Encrypt(byte[] data) => Transform(data, encrypt: true);

    private static void Transform(byte[] data, bool encrypt)
    {
        for (var h = 0; h < 64; h++)
        {
            if (MifareBlockSkipPolicy.ShouldSkip(h))
                continue;
            TransformBlock(data, h, encrypt);
        }
    }

    private static void TransformBlock(byte[] data, int blockIndex, bool encrypt)
    {
        var keyInput = new byte[86];
        data.AsSpan(0, 32).CopyTo(keyInput);
        keyInput[32] = (byte)blockIndex;
        ActiKey.CopyTo(keyInput.AsSpan(33));

        var key = ComputeMd5(keyInput);
        var offset = blockIndex * 16;
        var blockBytes = data.Slice(offset, 16);
        var output = TransformAesBlock(key, blockBytes, encrypt);
        output.AsSpan(0, 16).CopyTo(data.AsSpan(offset, 16));
    }

    internal static byte[] ComputeMd5(byte[] input)
    {
        var digest = new MD5Digest();
        digest.BlockUpdate(input, 0, input.Length);
        var hash = new byte[digest.GetDigestSize()];
        digest.DoFinal(hash, 0);
        return hash;
    }

    // ECB mode on a single 16-byte block is just one raw AES block operation - no chaining/padding needed.
    internal static byte[] TransformAesBlock(byte[] key, byte[] blockBytes, bool encrypt)
    {
        var engine = new AesEngine();
        engine.Init(encrypt, new KeyParameter(key));
        var output = new byte[16];
        engine.ProcessBlock(blockBytes, 0, output, 0);
        return output;
    }
}
