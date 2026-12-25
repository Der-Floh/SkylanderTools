using System.IO.Compression;
using System.Text;

using SkylanderTools.Common.Avalonia.Service.UpdateServ;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Service;

public sealed class PortablePackageConverterTests : IDisposable
{
    private const string Manifest = "<package><metadata><id>Test.App</id><version>1.1.0</version></metadata></package>";

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void Convert_PutsEveryFileWhereThePackageHasIt()
    {
        var portable = CreatePortableZip(
            ("current/sq.version", Manifest),
            ("current/Test.App.Desktop.exe", "app"),
            ("current/Assets/icon.png", "icon"),
            ("Update.exe", "updater"),
            ("Test App.exe", "launcher"),
            (".portable", string.Empty));

        var package = Convert(portable);

        Assert.Equal(new Dictionary<string, string>
        {
            ["Test.App.nuspec"] = Manifest,
            ["lib/app/sq.version"] = Manifest,
            ["lib/app/Test.App.Desktop.exe"] = "app",
            ["lib/app/Assets/icon.png"] = "icon",
            ["lib/app/Squirrel.exe"] = "updater",
            ["lib/app/Test App_ExecutionStub.exe"] = "launcher",
        }, ReadEntries(package));
    }

    [Fact]
    public void Convert_RefusesAZipWithoutTheManifestOfAnApp()
    {
        var portable = CreatePortableZip(("current/Test.App.Desktop.exe", "app"));

        Assert.Throws<InvalidDataException>(() => Convert(portable));
    }

    [Theory]
    [InlineData("current/../../evil.exe")]
    [InlineData("current\\..\\..\\evil.exe")]
    [InlineData("/evil.exe")]
    public void Convert_RefusesPathsThatLeadOutOfThePackage(string path)
    {
        var portable = CreatePortableZip(("current/sq.version", Manifest), (path, "evil"));

        Assert.Throws<InvalidDataException>(() => Convert(portable));
    }

    private string Convert(string portable)
    {
        var package = _folder.Combine("package.nupkg");
        PortablePackageConverter.ConvertToFullPackage(portable, package, TestServices.App.PackageName, TestContext.Current.CancellationToken);
        return package;
    }

    private string CreatePortableZip(params (string Path, string Content)[] entries)
    {
        var path = _folder.Combine("portable.zip");
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (var (entryPath, content) in entries)
        {
            using var stream = zip.CreateEntry(entryPath).Open();
            stream.Write(Encoding.UTF8.GetBytes(content));
        }
        return path;
    }

    private static Dictionary<string, string> ReadEntries(string package)
    {
        using var zip = ZipFile.OpenRead(package);
        return zip.Entries.ToDictionary(entry => entry.FullName, entry =>
        {
            using var reader = new StreamReader(entry.Open());
            return reader.ReadToEnd();
        });
    }
}
