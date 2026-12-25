using System.ComponentModel;
using System.Linq;

using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.Tooling;
using Nuke.Common.Utilities.Collections;

using Serilog;

// NUKE's typed DotNetBuild/DotNetPublish/DotNetRestore settings expose no way to append a raw
// switch like -m:1 (ToolOptions.ProcessAdditionalArguments has no public setter in this version),
// so restore/build/publish shell out to `dotnet` directly instead - this also guarantees the exact
// same command lines already proven working in scripts/*.ps1, which is what's being ported here.
//
// -m:1 itself: dotnet.exe's own default (parallel MSBuild nodes) throws GenerateAvaloniaResourcesTask
// IOExceptions ("file being used by another process") on this OneDrive-synced folder.

class Build : NukeBuild
{
    public static int Main() => Execute<Build>(x => x.Compile);

    [Parameter("Build configuration - default is 'Release'")]
    readonly Configuration Configuration = Configuration.Release;

    [Parameter("RIDs to publish for the cross-platform (net10.0) heads")]
    readonly string[] Rids =
    {
        "win-x64", "win-arm64",
        "linux-x64", "linux-arm64", "linux-musl-x64", "linux-musl-arm64",
        "osx-x64", "osx-arm64",
    };

    [Parameter("Path to AdvancedInstaller.com - auto-discovered under Program Files if not set")]
    readonly AbsolutePath? AdvancedInstallerPath;

    [Parameter("Git tag to publish as a GitHub release - local/manual use only, not used by CI")]
    readonly string? ReleaseTag;

    AbsolutePath EditorGuiCrossPlatform => RootDirectory / "SkylanderTools.Editor" / "SkylanderTools.Editor.Gui.CrossPlatform" /
        "SkylanderTools.Editor.Gui.CrossPlatform.Desktop" / "SkylanderTools.Editor.Gui.CrossPlatform.Desktop.csproj";
    AbsolutePath EditorGuiWin => RootDirectory / "SkylanderTools.Editor" / "SkylanderTools.Editor.Gui.Win" / "SkylanderTools.Editor.Gui.Win.csproj";
    AbsolutePath PortalGuiCrossPlatform => RootDirectory / "VirtualSkylanderPortal" / "VirtualSkylanderPortal.Gui.CrossPlatform" / "VirtualSkylanderPortal.Gui.CrossPlatform.csproj";
    AbsolutePath PortalGuiWin => RootDirectory / "VirtualSkylanderPortal" / "VirtualSkylanderPortal.Gui.Win" / "VirtualSkylanderPortal.Gui.Win.csproj";

    enum AppKind
    {
        CrossPlatform,
        WinFramework,
    }

    sealed record AppDescriptor(string Name, AbsolutePath ProjectFile, AppKind Kind);

    IReadOnlyList<AppDescriptor> CrossPlatformApps =>
    [
        new AppDescriptor("SkylanderTools.Editor.Gui.CrossPlatform.Desktop", EditorGuiCrossPlatform, AppKind.CrossPlatform),
        new AppDescriptor("VirtualSkylanderPortal.Gui.CrossPlatform", PortalGuiCrossPlatform, AppKind.CrossPlatform),
    ];

    IReadOnlyList<AppDescriptor> WinApps =>
    [
        new AppDescriptor("SkylanderTools.Editor.Gui.Win", EditorGuiWin, AppKind.WinFramework),
        new AppDescriptor("VirtualSkylanderPortal.Gui.Win", PortalGuiWin, AppKind.WinFramework),
    ];

    IEnumerable<AppDescriptor> AllApps => CrossPlatformApps.Concat(WinApps);

    Target Clean => _ => _
        .Executes(() =>
        {
            foreach (var app in AllApps)
            {
                DeleteDirectoryRobust(app.ProjectFile.Parent / "bin");
                DeleteDirectoryRobust(app.ProjectFile.Parent / "obj");
            }
        });

    // Some restored native-asset packages mark nested files/folders read-only on Windows;
    // AbsolutePath.DeleteDirectory() doesn't clear that attribute and throws access-denied.
    static void DeleteDirectoryRobust(AbsolutePath directory)
    {
        if (!directory.DirectoryExists()) return;

        foreach (var entry in Directory.EnumerateFileSystemEntries(directory, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(entry, FileAttributes.Normal);
        }
        File.SetAttributes(directory, FileAttributes.Normal);

        directory.DeleteDirectory();
    }

    Target Restore => _ => _
        .Executes(() =>
        {
            foreach (var app in AllApps)
            {
                ProcessTasks.StartProcess("dotnet", $"restore {app.ProjectFile} -m:1").AssertZeroExitCode();
            }
        });

    Target Compile => _ => _
        .DependsOn(Restore)
        .Executes(() =>
        {
            foreach (var app in AllApps)
            {
                ProcessTasks.StartProcess("dotnet", $"build {app.ProjectFile} -m:1 -c {Configuration}").AssertZeroExitCode();
            }
        });

    IReadOnlyList<AbsolutePath> TestProjects =>
    [
        RootDirectory / "SkylanderTools.Common" / "SkylanderTools.Common.Edit.Test.Unit" / "SkylanderTools.Common.Edit.Test.Unit.csproj",
        RootDirectory / "SkylanderTools.Common" / "SkylanderTools.Common.Portal.Test.Unit" / "SkylanderTools.Common.Portal.Test.Unit.csproj",
        RootDirectory / "SkylanderTools.Editor" / "SkylanderTools.Editor.Test.Unit" / "SkylanderTools.Editor.Test.Unit.csproj",
        RootDirectory / "VirtualSkylanderPortal" / "VirtualSkylanderPortal.Test.Unit" / "VirtualSkylanderPortal.Test.Unit.csproj",
    ];

    Target Test => _ => _
        .Executes(() =>
        {
            foreach (var project in TestProjects)
            {
                ProcessTasks.StartProcess("dotnet", $"test {project} -c {Configuration}").AssertZeroExitCode();
            }
        });

    Target Publish => _ => _
        .DependsOn(Compile)
        .Executes(() =>
        {
            PublishCrossPlatformApps();
            PublishWinApps();
        });

    void PublishCrossPlatformApps()
    {
        foreach (var app in CrossPlatformApps)
        {
            foreach (var rid in Rids)
            {
                var outputDir = app.ProjectFile.Parent / "bin" / "Publish" / rid;
                DeleteDirectoryRobust(outputDir);

                ProcessTasks.StartProcess("dotnet",
                    $"publish {app.ProjectFile} -m:1 -c {Configuration} -r {rid} -f net10.0 --self-contained true -p:PublishReadyToRun=true -p:DebugType=none -p:GenerateDocumentationFile=false -o {outputDir}")
                    .AssertZeroExitCode();

                // SkiaSharp/HarfBuzzSharp ship native .pdb as content; DebugType=none only suppresses ours.
                outputDir.GlobFiles("**/*.pdb").ForEach(f => f.DeleteFile());
                outputDir.GlobFiles("**/*.xml").ForEach(f => f.DeleteFile());
            }
        }
    }

    // net48/Costura.Fody has no publish/self-contained/trim/R2R model - Costura already merged every
    // managed dependency into the exe during Compile, so this is copy + prune, not a second build.
    static readonly string[] NativeRidDirNames =
    {
        "arm", "arm64", "loongarch64", "musl-arm", "musl-arm64", "musl-loongarch64", "musl-riscv64", "musl-x64", "riscv64", "x64", "x86",
    };

    void PublishWinApps()
    {
        if (!OperatingSystem.IsWindows())
        {
            Log.Warning("Skipping net48 Win publish - requires a Windows host");
            return;
        }

        const string rid = "win-x64";

        foreach (var app in WinApps)
        {
            var buildOutput = app.ProjectFile.Parent / "bin" / "Release" / "net48" / rid;
            var publishDir = app.ProjectFile.Parent / "bin" / "Publish" / rid;

            DeleteDirectoryRobust(publishDir);
            buildOutput.Copy(publishDir, ExistsPolicy.MergeAndOverwrite);

            var keepDirName = rid.Replace("win-", "");
            foreach (var dirName in NativeRidDirNames.Where(n => n != keepDirName))
            {
                DeleteDirectoryRobust(publishDir / dirName);
            }

            publishDir.GlobFiles("*.dylib").ForEach(f => f.DeleteFile());
            publishDir.GlobFiles("**/*.so").ForEach(f => f.DeleteFile());
            publishDir.GlobFiles("*.xml").ForEach(f => f.DeleteFile());
        }
    }

    Target PackageWindowsInstallers => _ => _
        .DependsOn(Publish)
        .OnlyWhenStatic(() => OperatingSystem.IsWindows())
        .Executes(() =>
        {
            var advancedInstaller = ResolveAdvancedInstaller();
            if (advancedInstaller is null)
            {
                Log.Warning("AdvancedInstaller.com not found - skipping Windows installer packaging");
                return;
            }

            foreach (var app in CrossPlatformApps)
            {
                var aip = app.ProjectFile.Parent / "Installer" / $"{app.Name}.aip";
                if (!aip.FileExists())
                {
                    Log.Warning("{Aip} not found yet - skipping installer for {App}", aip, app.Name);
                    continue;
                }

                ProcessTasks.StartProcess(advancedInstaller, $"/build {aip}").AssertZeroExitCode();
            }
        });

    AbsolutePath? ResolveAdvancedInstaller()
    {
        if (AdvancedInstallerPath is { } explicitPath && explicitPath.FileExists())
            return explicitPath;

        var programFilesX86 = (AbsolutePath)Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var caphyonRoot = programFilesX86 / "Caphyon";
        if (!caphyonRoot.DirectoryExists())
            return null;

        return caphyonRoot.GlobFiles("Advanced Installer*/bin/x86/AdvancedInstaller.com").FirstOrDefault();
    }

    static readonly (string Rid, string Kind)[] LinuxPupNetTargets =
    {
        ("linux-x64", "appimage"), ("linux-x64", "deb"), ("linux-x64", "rpm"),
        ("linux-arm64", "appimage"), ("linux-arm64", "deb"), ("linux-arm64", "rpm"),
    };

    Target PackageLinux => _ => _
        .DependsOn(Publish)
        .OnlyWhenStatic(() => OperatingSystem.IsLinux())
        .Executes(() =>
        {
            foreach (var app in CrossPlatformApps)
            {
                var conf = app.ProjectFile.Parent / "pupnet.conf";
                if (!conf.FileExists())
                {
                    Log.Warning("{Conf} not found yet - skipping PupNet packaging for {App}", conf, app.Name);
                    continue;
                }

                foreach (var (rid, kind) in LinuxPupNetTargets)
                {
                    ProcessTasks.StartProcess("pupnet", $"--runtime {rid} --kind {kind} -c {conf}",
                        workingDirectory: app.ProjectFile.Parent).AssertZeroExitCode();
                }
            }
        });

    Target Package => _ => _
        .DependsOn(PackageWindowsInstallers, PackageLinux);

    Target Release => _ => _
        .DependsOn(Package)
        .Requires(() => ReleaseTag)
        .Executes(() =>
        {
            var artifacts = RootDirectory
                .GlobFiles("**/bin/Publish/**/*", "**/*.msi", "**/*.AppImage", "**/*.deb", "**/*.rpm");

            ProcessTasks.StartProcess("gh", $"release create {ReleaseTag} --generate-notes {artifacts}")
                .AssertZeroExitCode();
        });
}

[TypeConverter(typeof(TypeConverter<Configuration>))]
class Configuration : Enumeration
{
    public static Configuration Debug = new() { Value = nameof(Debug) };
    public static Configuration Release = new() { Value = nameof(Release) };

    public static implicit operator string(Configuration configuration) => configuration.Value;
}
