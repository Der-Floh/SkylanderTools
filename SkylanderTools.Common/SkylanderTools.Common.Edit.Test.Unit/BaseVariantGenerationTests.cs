using System.Globalization;

using SkylanderTools.Common.Edit.Service.SkyFileFactory;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

/// <summary>Proves the base-variant-id fix: a figure generated from the catalog's base entry writes the same
/// identity bytes (UID, character id, variant word) a real game-written base figure carries. Skipped when the
/// local dump corpus is absent.</summary>
public class BaseVariantGenerationTests
{
    private const string DumpRoot = @"C:\Users\flohn\Downloads\dumps";

    // A base figure from each affected game - all stored 0x0000 on a real tag.
    private static readonly ushort[] BaseCharacterIds = [100, 3000, 450, 3412, 3220];

    [Fact]
    public void GeneratedBaseFigure_MatchesRealDumpIdentityBytes()
    {
        if (!Directory.Exists(DumpRoot))
            return; // corpus not present on this machine

        var repository = SkyFileTestHelper.CreateRepository();
        var factory = new SkyFileFactory(repository);
        var serializer = SkyFileTestHelper.CreateSerializer();
        var realBaseDumps = LoadRealBaseIdentityBytes();

        foreach (var characterId in BaseCharacterIds)
        {
            var entry = repository.FindEntry(characterId);
            Assert.NotNull(entry);

            var variant = ushort.Parse(entry!.VariantId!.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Assert.Equal(0, variant); // base entry must be 0x0000, matching hardware

            Assert.True(realBaseDumps.TryGetValue(characterId, out var real),
                $"no real 0x0000 dump found for character {characterId}");

            var generated = serializer.SerializeUninitialized(factory.CreateSkylander(characterId, variant));

            AssertRangeEqual(real, generated, 0x00, 0x04, characterId, "UID");
            AssertRangeEqual(real, generated, 0x10, 0x13, characterId, "character id");
            AssertRangeEqual(real, generated, 0x1C, 0x1E, characterId, "variant word");
        }
    }

    private static void AssertRangeEqual(byte[] expected, byte[] actual, int start, int end, ushort characterId, string label)
        => Assert.True(expected[start..end].AsSpan().SequenceEqual(actual[start..end]),
            $"character {characterId}: {label} bytes [0x{start:X2}..0x{end:X2}) differ (real {Convert.ToHexString(expected[start..end])} vs generated {Convert.ToHexString(actual[start..end])})");

    private static Dictionary<ushort, byte[]> LoadRealBaseIdentityBytes()
    {
        var result = new Dictionary<ushort, byte[]>();
        foreach (var path in Directory.EnumerateFiles(DumpRoot, "*.sky", SearchOption.AllDirectories))
        {
            var bytes = File.ReadAllBytes(path);
            if (bytes.Length != 1024)
                continue;

            var characterId = (ushort)(bytes[0x10] | (bytes[0x11] << 8));
            var variant = (ushort)(bytes[0x1C] | (bytes[0x1D] << 8));
            if (variant == 0 && bytes[0x12] == 0)
                result.TryAdd(characterId, bytes);
        }

        return result;
    }
}
