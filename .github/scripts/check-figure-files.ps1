# Installs the Editor and checks that Windows opens .sky files with it and shows the figure of each one, and that uninstalling leaves nothing behind.
# It does so for the account of the pipeline, an administrator without User Account Control, and for a normal user. With a folder for them, it also
# takes pictures of Explorer.
param(
    [Parameter(Mandatory)] [string] $SetupPath,
    [string] $PictureFolder
)
$ErrorActionPreference = 'Stop'

$package = 'SkylanderTools.Editor'
$installFolder = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) $package
$explorerFolder = "$installFolder.Explorer"
$figureFolder = Join-Path ([Environment]::GetFolderPath('MyDocuments', 'Create')) 'Figures'

Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>What Windows itself answers when a program wants to show or open a file.</summary>
public static class WindowsShell
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct FileInfo
    {
        public IntPtr Icon;
        public int Index;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string DisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string TypeName;
    }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(long size, int flags, out IntPtr bitmap); }

    [DllImport("shell32.dll", EntryPoint = "SHGetFileInfoW", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path, uint attributes, ref FileInfo info, int size, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);
    [DllImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", CharSet = CharSet.Unicode)]
    static extern int AssocQueryString(uint flags, int wanted, string extension, string verb, StringBuilder result, ref uint length);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr bitmap);
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr window);

    public static string GetFileType(string extension)
    {
        var name = new StringBuilder(260);
        var length = (uint)name.Capacity;
        return AssocQueryString(0x400, 20, extension, null, name, ref length) == 0 ? name.ToString() : null;
    }

    public static string GetIcon(string path)
    {
        var info = new FileInfo();
        SHGetFileInfo(path, 0, ref info, Marshal.SizeOf(info), 0x1000);
        return info.DisplayName;
    }

    public static bool HasThumbnail(string path)
    {
        const int ThumbnailOnly = 8;
        const long Size = 256;
        var id = typeof(IShellItemImageFactory).GUID;
        IShellItemImageFactory item;
        IntPtr bitmap;
        SHCreateItemFromParsingName(path, IntPtr.Zero, ref id, out item);
        return item.GetImage(Size << 32 | Size, ThumbnailOnly, out bitmap) == 0 && DeleteObject(bitmap);
    }
}

public static class OtherUser
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct StartupInfo
    {
        public int Size;
        public string Reserved, Desktop, Title;
        public int X, Y, Width, Height, Columns, Rows, Fill, Flags;
        public short Show, ReservedLength;
        public IntPtr Reserved2, Input, Output, Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ProcessInfo { public IntPtr Process, Thread; public int ProcessId, ThreadId; }

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool CreateProcessWithLogonW(string user, string domain, string password, int logonFlags, string program, StringBuilder command,
        int flags, IntPtr environment, string folder, ref StartupInfo startup, out ProcessInfo process);
    [DllImport("kernel32.dll")]
    static extern int WaitForSingleObject(IntPtr handle, int milliseconds);
    [DllImport("kernel32.dll")]
    static extern bool GetExitCodeProcess(IntPtr process, out int exitCode);

    /// <summary>Runs a program with the profile and the rights of a user.</summary>
    public static int Run(string user, string password, string command, string folder, int seconds)
    {
        const int WithProfile = 1, NoWindow = 0x08000000;
        var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>() };
        ProcessInfo process;
        int exitCode;
        if (!CreateProcessWithLogonW(user, ".", password, WithProfile, null, new StringBuilder(command), NoWindow, IntPtr.Zero, folder, ref startup, out process))
            throw new Win32Exception();
        if (WaitForSingleObject(process.Process, seconds * 1000) != 0 || !GetExitCodeProcess(process.Process, out exitCode))
            throw new TimeoutException("The program did not end within " + seconds + " seconds.");
        return exitCode;
    }
}
'@

function Assert-Equal([string] $What, $Expected, $Actual) {
    if ($Expected -ne $Actual) { throw "${What}: '$Actual' instead of '$Expected'." }
    Write-Host "${What}: $Actual"
}

function Wait-Until([string] $What, [int] $Seconds, [scriptblock] $Condition) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while (-not (& $Condition)) {
        if ($watch.Elapsed.TotalSeconds -gt $Seconds) { throw "${What}: not within $Seconds seconds." }
        Start-Sleep -Milliseconds 200
    }
    Write-Host "${What}: after $([Math]::Round($watch.Elapsed.TotalSeconds, 1)) s"
}

function Invoke-Program([string] $Path, [string] $Arguments) {
    $process = Start-Process $Path -ArgumentList $Arguments -PassThru
    $null = $process.Handle
    if (-not $process.WaitForExit(60000)) { $process.Kill(); throw "$Path $Arguments did not end within a minute." }
    if ($process.ExitCode -ne 0) { throw "$Path $Arguments ended with $($process.ExitCode)." }
}

function New-FigureFile([string] $Name, [int] $Character, [int] $Variant) {
    $content = [byte[]]::new(1024)
    [BitConverter]::GetBytes([uint16] $Character).CopyTo($content, 0x10)
    [BitConverter]::GetBytes([uint16] $Variant).CopyTo($content, 0x1C)
    $path = Join-Path $figureFolder "$Name.sky"
    [IO.File]::WriteAllBytes($path, $content)
    $path
}

function Save-Screen([string] $Name) {
    Add-Type -AssemblyName System.Drawing, System.Windows.Forms
    $area = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $picture = [Drawing.Bitmap]::new($area.Width, $area.Height)
    [Drawing.Graphics]::FromImage($picture).CopyFromScreen($area.Location, [Drawing.Point]::Empty, $area.Size)
    $picture.Save((Join-Path $PictureFolder "$Name.png"))
}

function Open-Explorer {
    # Windows Server only shows icons unless it is told otherwise, which Explorer reads when it starts.
    Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' IconsOnly 0
    Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue
    Wait-Until 'Explorer starts again' 60 { Get-Process explorer -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 5

    $shell = New-Object -ComObject Shell.Application
    $shell.Open($figureFolder)
    Wait-Until 'Explorer opens the folder' 30 { $script:window = $shell.Windows() | Where-Object { $_.Document.Folder.Self.Path -eq $figureFolder } | Select-Object -First 1; $script:window }
    Save-View 'Details before installing' 4
}

function Save-View([string] $Name, [int] $Mode, [int] $IconSize = 16) {
    if ($window.Document.CurrentViewMode -ne $Mode) { $window.Document.CurrentViewMode = $Mode }
    if ($window.Document.IconSize -ne $IconSize) { $window.Document.IconSize = $IconSize }
    [WindowsShell]::SetForegroundWindow([IntPtr] $window.HWND) | Out-Null
    Start-Sleep -Seconds 4
    Save-Screen $Name
}

function Test-Editor {
    Write-Host "Windows $([Environment]::OSVersion.Version) for $([Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture), user $([Environment]::UserName)"

    # A newer release would replace this version at once.
    $settingsFolder = Join-Path ([Environment]::GetFolderPath('ApplicationData')) $package
    New-Item -ItemType Directory -Force $settingsFolder, $figureFolder | Out-Null
    Set-Content (Join-Path $settingsFolder 'settings.json') '{ "schemaVersion": 1, "update": { "checkAtStart": false, "installAutomatically": false } }'
    $spyro = New-FigureFile 'Spyro' 16 0
    $noFigure = Join-Path $figureFolder 'No figure.sky'
    Set-Content $noFigure 'Just some text.'
    foreach ($figure in @(@('Whirlwind', 0, 0), @('Eruptor', 9, 0), @('Boom Jet (Top)', 2000, 0x2000), @('Boom Jet (Bottom)', 1000, 0x2000), @('Jet Stream', 3220, 0x4402))) {
        New-FigureFile $figure[0] $figure[1] $figure[2] | Out-Null
    }
    if ($PictureFolder) { Open-Explorer }

    Invoke-Program $SetupPath '--silent'
    Assert-Equal 'Type of the files' "$package.sky" ([WindowsShell]::GetFileType('.sky'))
    Assert-Equal 'Icon before the first start' 'figure-file.ico' ([IO.Path]::GetFileName([WindowsShell]::GetIcon($spyro)))
    Assert-Equal 'Thumbnail before the first start' $true ([WindowsShell]::HasThumbnail($spyro))

    Start-Process $spyro
    Wait-Until 'The figure opens' 30 { (Get-Process $package* -ErrorAction SilentlyContinue).MainWindowTitle -like '*Spyro*' }
    Wait-Until 'All icons are there' 60 { (Get-ChildItem $explorerFolder -Recurse -Filter *.ico -ErrorAction SilentlyContinue).Count -gt 700 }
    Start-Sleep -Seconds 2
    Get-Process $package* | Stop-Process
    if ($PictureFolder) {
        Save-View 'Details' 4
        Save-View 'List' 3
        Save-View 'Tiles' 6 48
        Save-View 'Large icons' 1 96
        Save-View 'Extra large icons' 1 256
    }

    $icons = @(Get-ChildItem $explorerFolder -Recurse -Filter *.ico | Where-Object BaseName -Match '^\d')
    $wrongIcons = @($icons | Where-Object {
        $character, $variant = $_.BaseName -split '_'
        [WindowsShell]::GetIcon((New-FigureFile $_.BaseName $character ([Convert]::ToInt32("0$variant", 16)))) -ne $_.FullName
    })
    Assert-Equal "Wrong icons of $($icons.Count) figures" 0 $wrongIcons.Count
    Assert-Equal 'Icon of another file' 'figure-file.ico' ([IO.Path]::GetFileName([WindowsShell]::GetIcon($noFigure)))
    Assert-Equal 'Thumbnail of another file' $false ([WindowsShell]::HasThumbnail($noFigure))

    $library = "$installFolder\current\$package.Explorer.dll"
    Rename-Item $library 'away.dll'
    Assert-Equal 'Thumbnail from an Editor before the library' $false ([WindowsShell]::HasThumbnail((New-FigureFile 'Another Spyro' 16 0)))
    Assert-Equal 'Windows that it opened' 0 @(Get-Process $package* -ErrorAction SilentlyContinue).Count

    $uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$package"
    if ((Get-ItemProperty $uninstallKey).QuietUninstallString -notmatch '^"([^"]+)"\s*(.*)$') { throw 'Unexpected quiet uninstall command.' }
    Invoke-Program $Matches[1] $Matches[2]
    # The setup can't delete its own program. It leaves that to a command that only tries once, which fails while a virus scanner looks at the file.
    Wait-Until 'The app is gone' 60 { -not (Test-Path $uninstallKey) -and -not (Get-ChildItem $installFolder -ErrorAction SilentlyContinue | Where-Object Name -ne 'Update.exe') }
    Assert-Equal 'Type of the files afterwards' $null ([WindowsShell]::GetFileType('.sky'))
    $keys = 'HKCU:\Software', 'HKCU:\Software\Classes', 'HKCU:\Software\Classes\CLSID', 'HKLM:\Software\Classes\CLSID'
    $left = @(Get-ChildItem (Split-Path $installFolder) -Filter "$package*" | Where-Object FullName -ne $installFolder) +
        @(Get-ChildItem $keys -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -like "$package*" -or $_.GetValue('') -eq 'Skylanders figure' })
    Assert-Equal 'Left behind' '' ($left.PSPath -join ', ')
    if ($PictureFolder) { Save-View 'Details after uninstalling' 4 }
}

$isAdministrator = [Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if ($PictureFolder) { New-Item -ItemType Directory -Force $PictureFolder | Out-Null }
Test-Editor
if (-not $isAdministrator) { exit }

$folder = Join-Path $env:PUBLIC 'figure-files'
New-Item -ItemType Directory -Force $folder | Out-Null
Copy-Item $SetupPath, $PSCommandPath $folder
$password = "Fig-$([Guid]::NewGuid().ToString('N').Substring(0, 10))"
net user player $password /add | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'The normal user could not be created.' }

$check = "try { & '$folder\$(Split-Path -Leaf $PSCommandPath)' '$folder\$(Split-Path -Leaf $SetupPath)' *> '$folder\log.txt'; exit 0 } catch { `$_ | Out-String >> '$folder\log.txt'; exit 1 }"
try { $result = [OtherUser]::Run('player', $password, "`"$((Get-Process -Id $PID).Path)`" -NoProfile -Command `"$check`"", $folder, 240) }
finally { Get-Content "$folder\log.txt" -ErrorAction SilentlyContinue | Write-Host }
if ($result -ne 0) { throw 'The check failed for a normal user.' }
