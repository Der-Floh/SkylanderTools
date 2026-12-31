using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Win32;

using SkylanderTools.Common.Avalonia.Data;
using SkylanderTools.Common.Avalonia.Desktop.FileTypes;
using SkylanderTools.Common.Avalonia.Tests.Fakes;
using SkylanderTools.Common.Core.Repository;

using Xunit;

namespace SkylanderTools.Common.Avalonia.Tests.Desktop.FileTypes;

[SupportedOSPlatform("windows")]
public sealed class WindowsFileTypeTests : IDisposable
{
    private const string TestKey = @"Software\SkylanderTools.Tests";
    private const string TypeName = "Test.App.sky";
    private const string LibraryName = "Test.App.Explorer.dll";
    private const string FigureIconsId = "{1449EC28-A393-4CA0-A432-1849FB651A8D}";
    private const string FigureThumbnailsId = "{0EAC1DC1-255E-4B2A-9A35-9EDFBF082A80}";

    private static readonly FigureIcons Icons = new(FigureFiles.Pictures, new SkylanderRepository());

    private readonly TemporaryFolder _folder = new();
    private readonly FakeWindowsShell _shell = new();
    private readonly string _registryName = Guid.NewGuid().ToString("N");
    private readonly RegistryKey _registry;
    private readonly RegistryKey _machineRegistry;
    private readonly string _programPath;
    private readonly string _explorerFolder;

    public WindowsFileTypeTests()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows has a registry.");
        _registry = Registry.CurrentUser.CreateSubKey($@"{TestKey}\{_registryName}\User");
        _machineRegistry = Registry.CurrentUser.CreateSubKey($@"{TestKey}\{_registryName}\Machine");
        _programPath = CreateFile("Program Files", "Test.App.exe");
        _explorerFolder = _folder.Combine("Explorer");
    }

    public void Dispose()
    {
        if (OperatingSystem.IsWindows())
        {
            _registry.Dispose();
            _machineRegistry.Dispose();
            using var tests = Registry.CurrentUser.OpenSubKey(TestKey, writable: true)!;
            tests.DeleteSubKeyTree(_registryName);
        }
        _folder.Dispose();
    }

    [Fact]
    public async Task Register_LetsTheAppOpenTheFilesAndTheLibraryShowThem()
    {
        CreateLibrary();
        using var fileType = Create();
        Assert.False(fileType.IsRegistered);

        await RegisterAsync(fileType);

        Assert.True(fileType.IsRegistered);
        Assert.Equal(TypeName, Read(@"Software\Classes\.sky"));
        Assert.Equal(string.Empty, Read(@"Software\Classes\.sky\OpenWithProgids", TypeName));
        Assert.Equal($"\"{_programPath}\" \"%1\"", Read($@"Software\Classes\{TypeName}\shell\open\command"));
        Assert.Equal("%1", Read($@"Software\Classes\{TypeName}\DefaultIcon"));
        Assert.Equal((string.Empty, 0), (Read($@"Software\Classes\{TypeName}", "TypeOverlay"), Read($@"Software\Classes\{TypeName}", "Treatment")));
        Assert.Equal(FigureIconsId, Read(@"Software\Classes\SystemFileAssociations\.sky\shellex\IconHandler"));
        Assert.Equal(FigureThumbnailsId, Read(@"Software\Classes\SystemFileAssociations\.sky\shellex\{E357FCCD-A995-4576-B01F-234630154E96}"));
        Assert.All([FigureIconsId, FigureThumbnailsId], id =>
        {
            Assert.Equal(Path.Combine(_explorerFolder, "1.0.0", LibraryName), Read($@"Software\Classes\CLSID\{id}\InprocServer32"));
            Assert.Equal("Apartment", Read($@"Software\Classes\CLSID\{id}\InprocServer32", "ThreadingModel"));
        });
        Assert.Equal(_programPath, Read($@"Software\Classes\CLSID\{FigureThumbnailsId}", "Editor"));
        Assert.Equal(@"Software\Test.App\Capabilities", Read(@"Software\RegisteredApplications", "Test.App"));
        Assert.Equal(TypeName, Read(@"Software\Test.App\Capabilities\FileAssociations", ".sky"));
        Assert.Equal([.. Icons.Figures.Keys.Append(FigureIcons.GeneralIcon).Append(LibraryName).Order()], ListFiles("1.0.0"));
    }

    [Fact]
    public async Task WithoutTheLibrary_TheFilesGetTheGeneralIcon()
    {
        using var fileType = Create();

        fileType.Register();
        await fileType.Completion;

        Assert.Equal(Path.Combine(_explorerFolder, "1.0.0", FigureIcons.GeneralIcon), Read($@"Software\Classes\{TypeName}\DefaultIcon"));
        Assert.Null(Read(@"Software\Classes\SystemFileAssociations\.sky\shellex\IconHandler"));
        Assert.Equal([FigureIcons.GeneralIcon], ListFiles("1.0.0"));
    }

    [Fact]
    public async Task RegisteringAgain_LeavesExplorerAlone()
    {
        CreateLibrary();
        using var fileType = Create();
        await RegisterAsync(fileType);
        var reloadCount = _shell.ReloadCount;

        await RegisterAsync(fileType);

        Assert.Equal(reloadCount, _shell.ReloadCount);
    }

    [Fact]
    public async Task Unregister_LeavesNothingBehind()
    {
        CreateLibrary();
        using var fileType = Create();
        await RegisterAsync(fileType);

        fileType.Unregister();

        Assert.False(fileType.IsRegistered);
        Assert.Equal([@"Software\Classes\CLSID", @"Software\RegisteredApplications"], ListEmptyKeys(_registry));
        Assert.False(Directory.Exists(_explorerFolder));
    }

    [Fact]
    public async Task WithoutUserAccountControl_TheLibraryIsRegisteredForAllUsers()
    {
        CreateLibrary();
        _shell.IgnoresLibrariesOfUser = true;
        using var fileType = Create();

        await RegisterAsync(fileType);
        using (var library = _machineRegistry.OpenSubKey($@"Software\Classes\CLSID\{FigureThumbnailsId}"))
            Assert.Equal(_programPath, library?.GetValue("Editor"));
        Assert.Null(Read($@"Software\Classes\CLSID\{FigureThumbnailsId}", "Editor"));
        Assert.Equal(FigureThumbnailsId, Read(@"Software\Classes\SystemFileAssociations\.sky\shellex\{E357FCCD-A995-4576-B01F-234630154E96}"));

        fileType.Unregister();
        Assert.Equal([@"Software\Classes\CLSID"], ListEmptyKeys(_machineRegistry));
    }

    [Fact]
    public async Task ALibraryThatExplorerUses_IsNoProblem()
    {
        CreateLibrary();
        using var fileType = Create();
        await RegisterAsync(fileType);
        var library = NativeLibrary.Load(Path.Combine(_explorerFolder, "1.0.0", LibraryName));
        try
        {
            using var update = Create("1.1.0");
            await RegisterAsync(update, "1.1.0");
            Assert.True(Directory.Exists(Path.Combine(_explorerFolder, "1.0.0")));

            update.Unregister();
            Assert.False(Directory.Exists(_explorerFolder));
        }
        finally
        {
            NativeLibrary.Free(library);
        }
    }

    [Fact]
    public async Task AnUpdate_SwitchesOnceItsIconsAreComplete()
    {
        CreateLibrary();
        using var fileType = Create();
        await RegisterAsync(fileType);

        using var update = Create("1.1.0");
        CreateIcons("1.1.0", except: 100);
        update.Register();
        var libraryAtFirst = Read($@"Software\Classes\CLSID\{FigureIconsId}\InprocServer32");
        await update.Completion;

        Assert.Equal(Path.Combine(_explorerFolder, "1.0.0", LibraryName), libraryAtFirst);
        Assert.Equal(Path.Combine(_explorerFolder, "1.1.0", LibraryName), Read($@"Software\Classes\CLSID\{FigureIconsId}\InprocServer32"));
        Assert.Equal(["1.1.0"], Directory.GetDirectories(_explorerFolder).Select(Path.GetFileName));
    }

    [Theory]
    [InlineData("Other.File", false, false)]
    [InlineData("Other.File", true, true)]
    [InlineData(@"Applications\notepad.exe", false, true)]
    [InlineData(null, false, true)]
    public async Task AnotherAppForTheFiles_IsOnlyReplacedOnRequest(string? currentType, bool replacesOtherApp, bool isReplaced)
    {
        _shell.FileType = currentType;
        using var fileType = Create();

        fileType.Register(replacesOtherApp);
        await fileType.Completion;

        Assert.Equal(isReplaced ? TypeName : null, Read(@"Software\Classes\.sky"));
        Assert.Equal(currentType is not null, fileType.IsOtherAppChosen);
    }

    [Fact]
    public async Task APortableCopy_LeavesTheFilesToAnotherCopyUntilTheUserWantsIt()
    {
        using var installed = Create();
        await RegisterAsync(installed);
        using var portable = Create(programPath: CreateFile("Portable", "Test.App.exe"), isInstalled: false);

        await RegisterAsync(portable);
        portable.Unregister();
        Assert.Equal((true, false), (installed.IsRegistered, portable.IsRegistered));

        portable.Register(replacesOtherApp: true);
        await portable.Completion;
        Assert.Equal((false, true), (installed.IsRegistered, portable.IsRegistered));

        await RegisterAsync(installed);
        Assert.Equal((true, false), (installed.IsRegistered, portable.IsRegistered));
    }

    [Fact]
    public async Task APortableCopy_TakesTheFilesOfACopyThatIsGone()
    {
        using var installed = Create();
        await RegisterAsync(installed);
        File.Delete(_programPath);
        using var portable = Create(programPath: CreateFile("Portable", "Test.App.exe"), isInstalled: false);

        await RegisterAsync(portable);

        Assert.True(portable.IsRegistered);
    }

    private WindowsFileType Create(string version = "1.0.0", string? programPath = null, bool isInstalled = true)
    {
        var app = new AppInfo { Name = "Test App", PackageName = "Test.App" };
        var setup = new ExplorerSetup(programPath ?? _programPath, _folder.Combine("Program Files", LibraryName), Path.Combine(_explorerFolder, version), isInstalled);
        return new WindowsFileType(app, setup, new ExplorerFolder(setup, NullLogger<ExplorerFolder>.Instance), new FigureFileRegistration(app, _shell, _registry, _machineRegistry),
            Icons, _shell, NullLogger<WindowsFileType>.Instance);
    }

    // Making the icons takes a while, and other tests look at them.
    private async Task RegisterAsync(WindowsFileType fileType, string version = "1.0.0")
    {
        CreateIcons(version);
        fileType.Register();
        await fileType.Completion;
    }

    private void CreateIcons(string version, int except = 0)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_explorerFolder, version)).FullName;
        foreach (var name in Icons.Figures.Keys.Skip(except))
            File.WriteAllBytes(Path.Combine(folder, name), []);
    }

    private void CreateLibrary() => File.Copy(Path.Combine(Environment.SystemDirectory, "version.dll"), CreateFile("Program Files", LibraryName), overwrite: true);

    private string CreateFile(string folder, string name)
    {
        var path = Path.Combine(Directory.CreateDirectory(_folder.Combine(folder)).FullName, name);
        File.WriteAllBytes(path, []);
        return path;
    }

    private object? Read(string key, string? name = null)
    {
        using var entry = _registry.OpenSubKey(key);
        return entry?.GetValue(name);
    }

    private string[] ListFiles(string version) => [.. Directory.GetFiles(Path.Combine(_explorerFolder, version)).Select(path => Path.GetFileName(path)).Order()];

    private static string[] ListEmptyKeys(RegistryKey root)
    {
        return [.. List(root, string.Empty).Order()];

        static IEnumerable<string> List(RegistryKey key, string path)
        {
            Assert.Empty(key.GetValueNames());
            return key.SubKeyCount == 0 ? [path] : key.GetSubKeyNames().SelectMany(name =>
            {
                using var child = key.OpenSubKey(name)!;
                return List(child, path.Length == 0 ? name : $@"{path}\{name}").ToList();
            });
        }
    }
}
