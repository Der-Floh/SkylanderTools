[CmdletBinding()]
Param(
    [Parameter(Position=0,Mandatory=$false,ValueFromRemainingArguments=$true)]
    [string[]]$BuildArguments
)

Set-StrictMode -Version 2.0; $ErrorActionPreference = "Stop"; $ConfirmPreference = "None"; trap { Write-Error $_ -ErrorAction Continue; exit 1 }

$BuildProjectFile = "$PSScriptRoot/build/_build.csproj"

$env:DOTNET_CLI_TELEMETRY_OPTOUT = 1
$env:DOTNET_NOLOGO = 1
$env:DOTNET_ROLL_FORWARD = "Major"
$env:NUKE_TELEMETRY_OPTOUT = 1

function ExecSafe([scriptblock] $cmd) {
    & $cmd
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
}

# /nodeReuse:false /p:UseSharedCompilation=false avoid a lingering MSBuild worker holding a file
# lock on this OneDrive-synced repo - the same class of issue as the GenerateAvaloniaResourcesTask
# IOExceptions the -m:1 fix in Build.cs works around for the actual app builds.
ExecSafe { & dotnet build $BuildProjectFile /nodeReuse:false /p:UseSharedCompilation=false -nologo -clp:NoSummary }
ExecSafe { & dotnet run --project $BuildProjectFile --no-build -- $BuildArguments }
