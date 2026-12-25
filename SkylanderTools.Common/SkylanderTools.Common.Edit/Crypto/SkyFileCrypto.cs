using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Parameters;

using SkylanderTools.Common.Core.Protocol;

namespace SkylanderTools.Common.Edit.Crypto;

/// <summary>Encrypts and decrypts the save data blocks of a dump, each with its own AES key.</summary>
/// <remarks>Uses BouncyCastle (pure managed, no native dependency) rather than
/// <see cref="System.Security.Cryptography"/>, which isn't implemented on browser-wasm.</remarks>
internal static class SkyFileCrypto
{
    /// <summary>The number of leading dump bytes that take part in every key.</summary>
    public const int HeaderLength = 32;

    private static ReadOnlySpan<byte> KeySuffix => " Copyright (C) 2010 Activision. All Rights Reserved. "u8;

    /// <summary>Decrypts every block of <paramref name="data"/> that isn't blank, in place.</summary>
    /// <param name="data">The dump to decrypt.</param>
    /// <param name="blankBlocks">The blocks that were never written.</param>
    public static void Decrypt(byte[] data, BlankBlocks blankBlocks)
        => Transform(data, blankBlocks, encrypt: false);

    /// <summary>Encrypts every block of <paramref name="data"/> in place, except for blank ones that still
    /// hold no data.</summary>
    /// <param name="data">The dump to encrypt.</param>
    /// <param name="blankBlocks">The blocks that were never written.</param>
    public static void Encrypt(byte[] data, BlankBlocks blankBlocks)
        => Transform(data, blankBlocks, encrypt: true);

    /// <summary>Computes the MD5 hash of <paramref name="input"/>.</summary>
    public static byte[] ComputeMd5(byte[] input)
    {
        var digest = new MD5Digest();
        digest.BlockUpdate(input, 0, input.Length);
        var hash = new byte[digest.GetDigestSize()];
        digest.DoFinal(hash, 0);
        return hash;
    }

    /// <summary>Runs a single 16-byte block through AES.</summary>
    public static byte[] TransformAesBlock(byte[] key, byte[] block, bool encrypt)
    {
        var engine = new AesEngine();
        engine.Init(encrypt, new KeyParameter(key));
        var output = new byte[MifareBlocks.Size];
        engine.ProcessBlock(block, 0, output, 0);
        return output;
    }

    private static void Transform(byte[] data, BlankBlocks blankBlocks, bool encrypt)
    {
        for (var block = 0; block < MifareBlocks.Count; block++)
        {
            var isStillBlank = blankBlocks.Contains(block) && BlankBlocks.IsZero(data, block);
            if (!MifareBlocks.IsEncrypted(block) || isStillBlank)
                continue;

            var content = data.AsSpan(block * MifareBlocks.Size, MifareBlocks.Size);
            TransformAesBlock(DeriveKey(data, block), content.ToArray(), encrypt).CopyTo(content);
        }
    }

    private static byte[] DeriveKey(byte[] data, int block)
        => ComputeMd5([.. data.AsSpan(0, HeaderLength), (byte)block, .. KeySuffix]);
}
