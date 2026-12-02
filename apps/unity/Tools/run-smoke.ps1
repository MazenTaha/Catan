param(
  [int]$TimeoutSeconds = 120,
  [switch]$Visible,
  [switch]$HighResCapture,
  [ValidatePattern('^[A-Za-z0-9_-]{1,32}$')][string]$BuildName = 'Windows',
  [ValidateRange(640, 7680)][int]$Width = 1440,
  [ValidateRange(480, 4320)][int]$Height = 810
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$player = Join-Path $root "Builds/$BuildName/Catnight.exe"
if (-not (Test-Path -LiteralPath $player)) { throw 'Build the Catnight Windows player first.' }
$output = Join-Path $root ('Saved/Smoke-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $output | Out-Null
$log = Join-Path $output 'player.log'
$arguments = @('-screen-fullscreen', '0', '-screen-width', "$Width", '-screen-height', "$Height", '-catnightSmoke', '-catnightSmokeOutput', ('"{0}"' -f $output), '-logFile', ('"{0}"' -f $log))
if ($HighResCapture) { $arguments += '-catnightHighResCapture' }
$windowStyle = if ($Visible) { 'Normal' } else { 'Hidden' }
$process = Start-Process -FilePath $player -ArgumentList $arguments -WorkingDirectory (Split-Path $player) -WindowStyle $windowStyle -PassThru
if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
  Stop-Process -Id $process.Id
  throw "Catnight did not finish the test in $TimeoutSeconds seconds. See $log."
}
$report = Join-Path $output 'report.json'
if (-not (Test-Path -LiteralPath $report)) { throw "Player exited $($process.ExitCode) without a report. See $log." }
Get-Content -LiteralPath $report
if ($process.ExitCode -ne 0) { throw "Catnight's Windows smoke test failed. See $log." }
Write-Host "Results: $output"
