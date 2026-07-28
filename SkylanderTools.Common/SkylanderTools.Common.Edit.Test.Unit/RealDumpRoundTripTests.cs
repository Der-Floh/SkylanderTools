using System.Text;

using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Crypto;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Service;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

/// <summary>Sweeps a local corpus of real figure dumps (skipped when the folder is absent). Every dump that
/// a game has already initialised (NFC format + valid checksums) must round-trip byte-for-byte through
/// Deserialize -> Serialize, proving no modelled field silently drops or rewrites data.</summary>
public class RealDumpRoundTripTests
{
    private const string DumpRoot = @"C:\Users\flohn\Downloads\dumps";

    [Fact]
    public void AllInitialisedDumps_RoundTripByteIdentical()
    {
        if (!Directory.Exists(DumpRoot))
            return; // corpus not present on this machine

        var serializer = SkyFileTestHelper.CreateSerializer();
        var files = Directory.EnumerateFiles(DumpRoot, "*.sky", SearchOption.AllDirectories).ToList();

        var checkedCount = 0;
        var typeCounts = new Dictionary<string, int>();
        var failures = new List<string>();

        foreach (var path in files)
        {
            var original = File.ReadAllBytes(path);
            if (original.Length != SkyFile.FileSize)
            {
                failures.Add($"{Path.GetFileName(path)}: wrong size {original.Length}");
                continue;
            }

            SkyFile file;
            try
            {
                file = serializer.Deserialize(original);
            }
            catch (Exception ex)
            {
                failures.Add($"{Path.GetFileName(path)}: deserialize threw {ex.GetType().Name}: {ex.Message}");
                continue;
            }

            var typeName = file.GetType().Name;
            typeCounts[typeName] = typeCounts.GetValueOrDefault(typeName) + 1;

            // Only genuinely game-written (encrypted NFC) dumps must round-trip byte-for-byte. Factory-blank
            // plain figures legitimately get initialised on write, so they aren't byte-stable. Detect exactly
            // as the serializer does - on the raw file - to avoid misclassifying a blank plain figure as NFC.
            if (SkyFileLayout.DetectFormat(original) != SkyFileFormat.NFC || !file.IsChecksumValid)
                continue;

            checkedCount++;
            var reserialized = serializer.Serialize(file, SkyFileFormat.NFC);
            if (!original.AsSpan().SequenceEqual(reserialized))
            {
                var decrypted = (byte[])original.Clone();
                SkyFileCrypto.Decrypt(decrypted);
                var reDecrypted = (byte[])reserialized.Clone();
                SkyFileCrypto.Decrypt(reDecrypted);
                failures.Add($"{Path.GetFileName(path)} [{typeName}]: {FirstDiff(decrypted, reDecrypted)}");
            }
        }

        var summary = new StringBuilder();
        summary.AppendLine($"Dumps: {files.Count}, byte-checked: {checkedCount}, failures: {failures.Count}");
        foreach (var (type, count) in typeCounts.OrderBy(kv => kv.Key))
            summary.AppendLine($"  {type}: {count}");
        foreach (var failure in failures.Take(25))
            summary.AppendLine($"  FAIL {failure}");

        Assert.True(failures.Count == 0, summary.ToString());
    }

    private static string FirstDiff(byte[] a, byte[] b)
    {
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i])
                return $"first diff at 0x{i:X3}: {a[i]:X2} -> {b[i]:X2}";
        }
        return "identical";
    }
}
