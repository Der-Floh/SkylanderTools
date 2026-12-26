# Starts an app and fails if it closes by itself or reports an error within the first seconds. What the compiler removed by mistake
# only shows up there.
param([Parameter(Mandatory)] [string] $Path)

$output = New-TemporaryFile
$app = Start-Process -FilePath $Path -RedirectStandardOutput $output -PassThru
$hasClosed = $app.WaitForExit(15000)
if (-not $hasClosed) { $app.Kill() }

Get-Content -LiteralPath $output
if ($hasClosed) { throw "$Path closed by itself with exit code $($app.ExitCode)." }
if (Select-String -LiteralPath $output -Pattern '^(fail|crit):' -Quiet) { throw "$Path reported an error." }
