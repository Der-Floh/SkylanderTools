using SkylanderTools.Common.Core.Data.Figures;
using SkylanderTools.Common.Edit.Extensions;
using SkylanderTools.Common.Edit.Service.SkyFileSerializer;

using Xunit;

namespace SkylanderTools.Common.Edit.Tests;

/// <summary>Sweeps a local collection of real figure dumps, taken from the folder in the SKYLANDER_DUMPS
/// variable (skipped when there is none). Every dump must be read without checksum errors and come out byte
/// for byte when it is saved without edits, which proves that no field drops or rewrites data.</summary>
public class RealDumpRoundTripTests
{
    private const string DumpFolderVariable = "SKYLANDER_DUMPS";
    private const string DefaultDumpFolder = @"C:\Users\flohn\Downloads\dumps";

    private readonly ISkyFileSerializer _serializer = SkyFileTestHelper.CreateSerializer();

    [Fact]
    public void AllDumps_AreValid_AndRoundTripByteIdentical()
    {
        var folder = Environment.GetEnvironmentVariable(DumpFolderVariable) ?? DefaultDumpFolder;
        if (!Directory.Exists(folder))
            return;

        var dumps = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(path => new FileInfo(path).Length == SkyFile.FileSize)
            .ToList();
        var failures = dumps
            .Select(path => (Name: Path.GetFileName(path), Problem: FindProblem(File.ReadAllBytes(path))))
            .Where(result => result.Problem is not null)
            .Select(result => $"{result.Name}: {result.Problem}")
            .ToList();

        Assert.True(failures.Count == 0, $"{failures.Count} of {dumps.Count} dumps failed\n{string.Join('\n', failures.Take(25))}");
    }

    private string? FindProblem(byte[] original)
    {
        var file = _serializer.Deserialize(original);
        if (!file.IsChecksumValid)
            return $"{file.GetType().Name} has invalid checksums";

        var saved = _serializer.Serialize(file);
        var difference = Enumerable.Range(0, original.Length).FirstOrDefault(i => original[i] != saved[i], -1);
        return difference < 0 ? null : $"{file.GetType().Name} changed at 0x{difference:X3}";
    }
}
