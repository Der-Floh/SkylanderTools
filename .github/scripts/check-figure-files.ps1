# Installs the Editor and checks that Windows opens .sky files with it and shows their figures, and that uninstalling leaves nothing behind.
# Pictures of Explorer go to a folder.
param(
    [Parameter(Mandatory)] [string] $SetupPath,
    [Parameter(Mandatory)] [string] $PictureFolder
)
$ErrorActionPreference = 'Stop'

# The account of a pipeline always has raised rights, with which Windows ignores libraries that are only registered for one user. So this script starts
# itself again with the rights of a normal user, and Explorer from there.
if ([Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

public static class NormalUser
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

    [StructLayout(LayoutKind.Sequential)]
    struct IntegrityLevel { public IntPtr Id; public int Attributes; }

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool SaferCreateLevel(int scope, int level, int flags, out IntPtr handle, IntPtr reserved);
    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool SaferComputeTokenFromLevel(IntPtr level, IntPtr token, out IntPtr newToken, int flags, IntPtr reserved);
    [DllImport("advapi32.dll", EntryPoint = "ConvertStringSidToSidW", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool ConvertStringSidToSid(string text, out IntPtr id);
    [DllImport("advapi32.dll")]
    static extern int GetLengthSid(IntPtr id);
    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool SetTokenInformation(IntPtr token, int kind, ref IntegrityLevel level, int length);
    [DllImport("advapi32.dll", EntryPoint = "CreateProcessAsUserW", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool CreateProcessAsUser(IntPtr token, string program, StringBuilder command, IntPtr processSecurity, IntPtr threadSecurity, bool inherits,
        int flags, IntPtr environment, string folder, ref StartupInfo startup, out ProcessInfo process);

    public static int Start(string command, string folder)
    {
        IntPtr level, token, id;
        Check(SaferCreateLevel(2, 0x20000, 1, out level, IntPtr.Zero));
        Check(SaferComputeTokenFromLevel(level, IntPtr.Zero, out token, 0, IntPtr.Zero));
        Check(ConvertStringSidToSid("S-1-16-8192", out id));
        var medium = new IntegrityLevel { Id = id, Attributes = 0x20 };
        Check(SetTokenInformation(token, 25, ref medium, Marshal.SizeOf(medium) + GetLengthSid(id)));
        var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>() };
        ProcessInfo process;
        Check(CreateProcessAsUser(token, null, new StringBuilder(command), IntPtr.Zero, IntPtr.Zero, false, 0x08000000, IntPtr.Zero, folder, ref startup, out process));
        return process.ProcessId;
    }

    static void Check(bool isDone) { if (!isDone) throw new Win32Exception(); }
}
'@
    $folder = Join-Path $env:PUBLIC 'figure-files'
    New-Item -ItemType Directory -Force $folder, $PictureFolder | Out-Null
    Copy-Item $SetupPath, $PSCommandPath $folder

    # The first page that a new Windows 11 shows covers everything else, and Windows would start Explorer again with the rights of the pipeline.
    Get-Process WWAHost, CloudExperienceHost*, UserOOBEBroker -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "Closing $($_.ProcessName)"; Stop-Process $_ -Force }
    Set-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon' AutoRestartShell 0
    Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue

    $script = Join-Path $folder (Split-Path -Leaf $PSCommandPath)
    $setup = Join-Path $folder (Split-Path -Leaf $SetupPath)
    $command = "try { & '$script' '$setup' '$folder\pictures' *> '$folder\log.txt'; exit 0 } catch { `$_ | Out-String >> '$folder\log.txt'; exit 1 }"
    $check = [Diagnostics.Process]::GetProcessById([NormalUser]::Start("`"$((Get-Process -Id $PID).Path)`" -NoProfile -Command `"$command`"", $folder))
    $null = $check.Handle
    if (-not $check.WaitForExit(480000)) { $check.Kill($true); Write-Host 'The check took too long.' }
    Get-Content "$folder\log.txt" -ErrorAction SilentlyContinue | Write-Host
    Copy-Item "$folder\pictures\*" $PictureFolder -ErrorAction SilentlyContinue
    if ($check.ExitCode -ne 0) { throw "The check ended with $($check.ExitCode)." }
    exit
}

$package = 'SkylanderTools.Editor'
$fileType = "$package.sky"
$installFolder = Join-Path $env:LOCALAPPDATA $package
$explorerFolder = Join-Path $env:LOCALAPPDATA "$package.Explorer"
$figureFolder = Join-Path $env:USERPROFILE 'Figures'
$classes = 'HKCU:\Software\Classes'
$iconsId = '{1449EC28-A393-4CA0-A432-1849FB651A8D}'
$thumbnailsId = '{0EAC1DC1-255E-4B2A-9A35-9EDFBF082A80}'
$thumbnailHandler = '{E357FCCD-A995-4576-B01F-234630154E96}'
$uninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\$package"

Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;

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

    [StructLayout(LayoutKind.Sequential)]
    struct Bitmap { public int Type, Width, Height, WidthBytes; public ushort Planes, BitsPixel; public IntPtr Bits; }

    [StructLayout(LayoutKind.Sequential)]
    struct BitmapInfo { public int Size, Width, Height; public ushort Planes, BitCount; public int Compression, SizeImage, X, Y, Used, Important, Color; }

    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory { [PreserveSig] int GetImage(long size, int flags, out IntPtr bitmap); }

    [DllImport("shell32.dll", EntryPoint = "SHGetFileInfoW", CharSet = CharSet.Unicode)]
    static extern IntPtr SHGetFileInfo(string path, uint attributes, ref FileInfo info, int size, uint flags);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid id, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);
    [DllImport("shell32.dll")]
    static extern void SHChangeNotify(int change, uint flags, IntPtr first, IntPtr second);
    [DllImport("shlwapi.dll", EntryPoint = "AssocQueryStringW", CharSet = CharSet.Unicode)]
    static extern int AssocQueryString(uint flags, int wanted, string association, string verb, StringBuilder result, ref uint length);
    [DllImport("gdi32.dll", EntryPoint = "GetObjectW")]
    static extern int GetObject(IntPtr bitmap, int size, out Bitmap info);
    [DllImport("gdi32.dll")]
    static extern int GetDIBits(IntPtr context, IntPtr bitmap, uint start, uint lines, byte[] pixels, ref BitmapInfo info, uint usage);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleDC(IntPtr context);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(IntPtr context);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr bitmap);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplaySettingsW(string device, int mode, byte[] settings);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int ChangeDisplaySettingsW(byte[] settings, uint flags);
    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr window);

    public static string GetIconLocation(string path)
    {
        var info = new FileInfo();
        SHGetFileInfo(path, 0, ref info, Marshal.SizeOf(info), 0x1000);
        return info.DisplayName;
    }

    public static string GetTypeName(string path)
    {
        var info = new FileInfo();
        SHGetFileInfo(path, 0, ref info, Marshal.SizeOf(info), 0x400);
        return info.TypeName;
    }

    public static string GetAssociation(int wanted, string extension)
    {
        var result = new StringBuilder(1024);
        var length = (uint)result.Capacity;
        return AssocQueryString(0x400, wanted, extension, null, result, ref length) == 0 ? result.ToString() : null;
    }

    // Blue, green, red and alpha of each pixel, from the top left to the bottom right.
    public static byte[] GetPicture(string path, int size, int flags, out int width, out int result)
    {
        var id = typeof(IShellItemImageFactory).GUID;
        IShellItemImageFactory item;
        SHCreateItemFromParsingName(path, IntPtr.Zero, ref id, out item);
        IntPtr bitmap;
        width = 0;
        result = item.GetImage(((long)size << 32) | (uint)size, flags, out bitmap);
        if (result != 0)
            return null;

        Bitmap info;
        GetObject(bitmap, Marshal.SizeOf<Bitmap>(), out info);
        width = info.Width;
        var header = new BitmapInfo { Size = 40, Width = info.Width, Height = -info.Height, Planes = 1, BitCount = 32 };
        var pixels = new byte[info.Width * info.Height * 4];
        var context = CreateCompatibleDC(IntPtr.Zero);
        GetDIBits(context, bitmap, 0, (uint)info.Height, pixels, ref header, 0);
        DeleteDC(context);
        DeleteObject(bitmap);
        return pixels;
    }

    public static void NotifyFileTypesChanged() { SHChangeNotify(0x08000000, 0x1000, IntPtr.Zero, IntPtr.Zero); }

    public static int SetResolution(int width, int height)
    {
        var settings = new byte[220];
        BitConverter.GetBytes((ushort)settings.Length).CopyTo(settings, 68);
        EnumDisplaySettingsW(null, -1, settings);
        BitConverter.GetBytes(0x180000).CopyTo(settings, 72);
        BitConverter.GetBytes(width).CopyTo(settings, 172);
        BitConverter.GetBytes(height).CopyTo(settings, 176);
        return ChangeDisplaySettingsW(settings, 0);
    }
}
'@

function Wait-Until([string] $What, [int] $Seconds, [scriptblock] $Condition) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while (-not (& $Condition)) {
        if ($watch.Elapsed.TotalSeconds -gt $Seconds) { throw "$What did not happen within $Seconds seconds." }
        Start-Sleep -Milliseconds 200
    }
    Write-Host "$What after $([Math]::Round($watch.Elapsed.TotalSeconds, 1)) s."
}

function Invoke-Program([string] $Path, [string] $Arguments, [int] $Seconds = 60) {
    $process = Start-Process $Path -ArgumentList $Arguments -PassThru
    $null = $process.Handle
    if (-not $process.WaitForExit($Seconds * 1000)) { $process.Kill(); throw "$Path $Arguments did not end within $Seconds seconds." }
    if ($process.ExitCode -ne 0) { throw "$Path $Arguments ended with $($process.ExitCode)." }
}

function New-FigureFile([string] $Name, [int] $Character, [int] $Variant, [string] $Folder = $figureFolder) {
    $content = [byte[]]::new(1024)
    [BitConverter]::GetBytes([uint16] $Character).CopyTo($content, 0x10)
    [BitConverter]::GetBytes([uint16] $Variant).CopyTo($content, 0x1C)
    $path = Join-Path $Folder "$Name.sky"
    [IO.File]::WriteAllBytes($path, $content)
    $path
}

function Save-Picture([byte[]] $Pixels, [int] $Width, [string] $Name) {
    $handle = [Runtime.InteropServices.GCHandle]::Alloc($Pixels, 'Pinned')
    $bitmap = [Drawing.Bitmap]::new($Width, $Pixels.Length / $Width / 4, $Width * 4, [Drawing.Imaging.PixelFormat]::Format32bppPArgb, $handle.AddrOfPinnedObject())
    $bitmap.Save((Join-Path $PictureFolder "$Name.png"))
    $bitmap.Dispose()
    $handle.Free()
}

function Save-Screen([string] $Name) {
    $area = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bitmap = [Drawing.Bitmap]::new($area.Width, $area.Height)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $graphics.CopyFromScreen($area.Location, [Drawing.Point]::Empty, $area.Size)
    $bitmap.Save((Join-Path $PictureFolder "$Name.png"))
    $graphics.Dispose()
    $bitmap.Dispose()
}

$answers = 0
function Show-Answer([string] $Label) {
    $script:answers++
    $path = New-FigureFile "Answer $answers" 16 0
    $icon = [WindowsShell]::GetIconLocation($path)
    $width = 0; $result = 0
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $pixels = [WindowsShell]::GetPicture($path, 256, 8, [ref] $width, [ref] $result)
    Write-Host ("{0,-50} type {1}, opens with '{2}', icon '{3}', thumbnail {4} ({5:X8}) in {6} ms" -f $Label, [WindowsShell]::GetAssociation(20, '.sky'),
        [IO.Path]::GetFileName([WindowsShell]::GetAssociation(2, '.sky')), [IO.Path]::GetFileName($icon), $width, $result, $watch.ElapsedMilliseconds)
    if ($pixels) { Save-Picture $pixels $width "answer-$answers" }
}

function Set-Handler([string] $Key) {
    foreach ($handler in @{ IconHandler = $iconsId; $thumbnailHandler = $thumbnailsId }.GetEnumerator()) {
        New-Item -Force "$Key\shellex\$($handler.Key)" -Value $handler.Value | Out-Null
    }
}

New-Item -ItemType Directory -Force $PictureFolder, $figureFolder | Out-Null
Write-Host "Windows $([Environment]::OSVersion.Version), $([Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture), session $((Get-Process -Id $PID).SessionId)"
whoami /groups | Select-String 'Mandatory Label' | Write-Host
Write-Host "Screen: $([Windows.Forms.Screen]::PrimaryScreen.Bounds), new resolution: $([WindowsShell]::SetResolution(1920, 1080))"

# The newest release would replace this version, which is older.
New-Item -ItemType Directory -Force (Join-Path $env:APPDATA $package) | Out-Null
Set-Content (Join-Path $env:APPDATA "$package\settings.json") '{ "schemaVersion": 1, "update": { "checkAtStart": false, "installAutomatically": false } }'

Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced' IconsOnly 0
Start-Process explorer
Start-Sleep -Seconds 5

Invoke-Program $SetupPath '--silent'
Show-Answer 'Installed, never started'
$program = (Get-ChildItem "$installFolder\current\*.exe" | Where-Object Name -Like "$package*").FullName
$app = Start-Process $program -PassThru
Wait-Until 'All icons were made' 60 { (Get-ChildItem $explorerFolder -Recurse -Filter *.ico).Count -gt 700 }
Start-Sleep -Seconds 3
Save-Screen 'app'
$app.CloseMainWindow() | Out-Null
if (-not $app.WaitForExit(10000)) { $app.Kill(); Write-Host 'The app did not close by itself.' }
Show-Answer 'Started once'

Set-Handler "$classes\$fileType"
[WindowsShell]::NotifyFileTypesChanged()
Show-Answer 'Handlers for the type as well'
Remove-Item -Recurse "$classes\SystemFileAssociations\.sky"
[WindowsShell]::NotifyFileTypesChanged()
Show-Answer 'Handlers for the type only'
Remove-Item -Recurse "$classes\$fileType\shellex"
Set-Handler "$classes\.sky"
[WindowsShell]::NotifyFileTypesChanged()
Show-Answer 'Handlers for the extension only'
Remove-Item -Recurse "$classes\.sky\shellex"
Set-Handler "$classes\SystemFileAssociations\.sky"
[WindowsShell]::NotifyFileTypesChanged()
Show-Answer 'Handlers as the app writes them'
Set-Item "$classes\.sky" 'txtfile'
[WindowsShell]::NotifyFileTypesChanged()
Show-Answer 'The same with another app'
Set-Item "$classes\.sky" $fileType
[WindowsShell]::NotifyFileTypesChanged()

$icons = Get-ChildItem $explorerFolder -Recurse -Filter *.ico | Where-Object BaseName -Match '^\d'
$allFolder = Join-Path $env:USERPROFILE 'All figures'
New-Item -ItemType Directory -Force $allFolder | Out-Null
$wrong = 0
$watch = [Diagnostics.Stopwatch]::StartNew()
foreach ($icon in $icons) {
    $character, $variant = $icon.BaseName -split '_'
    $path = New-FigureFile $icon.BaseName $character ([Convert]::ToInt32("0$variant", 16)) $allFolder
    if ([WindowsShell]::GetIconLocation($path) -ne $icon.FullName) { $wrong++ }
}
Write-Host "$($icons.Count) figures, $wrong with another icon than expected, $([Math]::Round($watch.ElapsedMilliseconds / $icons.Count, 1)) ms each"
$known = @{ 'Spyro' = 16, 0; 'Whirlwind' = 0, 0; 'Eruptor' = 9, 0; 'Boom Jet (Top)' = 2000, 0x2000; 'Boom Jet (Bottom)' = 1000, 0x2000; 'Jet Stream' = 3220, 0x4402; 'King Pen' = 601, 0x5000 }
foreach ($figure in $known.GetEnumerator()) { New-FigureFile $figure.Key $figure.Value[0] $figure.Value[1] | Out-Null }
Set-Content (Join-Path $figureFolder 'Notes.sky') 'This is not a figure.'
Get-ChildItem $figureFolder -Filter 'Answer*' | Remove-Item

$library = Join-Path (Split-Path $program) "$package.Explorer.dll"
Rename-Item $library 'away.dll'
Show-Answer 'An older Editor without the library'
Write-Host "Windows of the Editor by now: $((Get-Process $package* -ErrorAction SilentlyContinue).Count)"
Rename-Item (Join-Path (Split-Path $program) 'away.dll') (Split-Path -Leaf $library)
Get-ChildItem $figureFolder -Filter 'Answer*' | Remove-Item

$explorer = (Get-Process explorer | Select-Object -First 1).Id
$shell = New-Object -ComObject Shell.Application
$views = @(@('details', 4, 16), @('list', 3, 16), @('small', 2, 16), @('tiles', 6, 48), @('content', 8, 32), @('medium', 1, 48), @('large', 1, 96), @('extra-large', 1, 256))
foreach ($folder in $figureFolder, $allFolder) {
    $shell.Open($folder)
    Wait-Until "Explorer opened $folder" 30 { $script:window = $shell.Windows() | Where-Object { $_.Document.Folder.Self.Path -eq $folder } | Select-Object -First 1; $script:window }
    $window = $script:window
    $window.Left = 40; $window.Top = 30; $window.Width = 1500; $window.Height = 940
    [WindowsShell]::SetForegroundWindow([IntPtr] $window.HWND) | Out-Null
    foreach ($view in $views) {
        $window.Document.CurrentViewMode = $view[1]
        if ($view[1] -eq 1) { $window.Document.IconSize = $view[2] }
        Start-Sleep -Seconds $(if ($folder -eq $allFolder) { 6 } else { 3 })
        Save-Screen "$(if ($folder -eq $allFolder) { 'all' } else { 'few' })-$($view[0])"
    }
    $window.Quit()
}
Write-Host "Explorer is still the same process: $((Get-Process explorer).Id -contains $explorer)"
tasklist /m "$package.Explorer.dll" | Write-Host

Start-Process (Join-Path $figureFolder 'Spyro.sky')
Start-Sleep -Seconds 6
Save-Screen 'opened'
Get-Process | Where-Object MainWindowTitle | ForEach-Object { Write-Host "Window: $($_.ProcessName) '$($_.MainWindowTitle)'" }
Get-Process $package* -ErrorAction SilentlyContinue | Stop-Process
Start-Process "ms-settings:defaultapps?registeredAppUser=$package"
Start-Sleep -Seconds 6
Save-Screen 'settings'
Get-Process SystemSettings -ErrorAction SilentlyContinue | Stop-Process

if ((Get-ItemProperty $uninstallKey).QuietUninstallString -notmatch '^"([^"]+)"\s*(.*)$') { throw 'Unexpected quiet uninstall command.' }
$log = Join-Path $PictureFolder 'uninstall.log'
Invoke-Program $Matches[1] "$($Matches[2]) --log `"$log`""
Wait-Until 'The app was gone' 60 { -not (Test-Path $uninstallKey) -and -not (Test-Path $installFolder) }
Get-Content $log | Select-String 'hook' | Write-Host
$left = @($explorerFolder, "$classes\.sky", "$classes\$fileType", "$classes\SystemFileAssociations\.sky", "$classes\CLSID\$iconsId", "$classes\CLSID\$thumbnailsId", "HKCU:\Software\$package") | Where-Object { Test-Path $_ }
if ($left) { throw "Uninstalling left behind: $($left -join ', ')" }
Write-Host 'Uninstalling left nothing behind.'
