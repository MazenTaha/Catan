param(
  [string]$UnityCli = 'unity',
  [string]$Project,
  [ValidatePattern('^[A-Za-z0-9_-]{1,32}$')][string]$BuildName = 'Windows',
  [ValidateRange(0, 32)][int]$CpuLimit = 3
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if (-not $Project) { $Project = Join-Path $root 'Project' }
$projectPath = (Resolve-Path -LiteralPath $Project).Path
$logs = Join-Path $root 'Saved'
New-Item -ItemType Directory -Force $logs | Out-Null
$buildLog = Join-Path $logs ($BuildName.ToLowerInvariant() + '-build.log')

# Limit the build process tree on PCs that run out of commit during shader compilation.
$shellProcess = Get-Process -Id $PID
$originalAffinity = $shellProcess.ProcessorAffinity
$previousBuildName = $env:CATNIGHT_BUILD_NAME
try {
  $env:CATNIGHT_BUILD_NAME = $BuildName
  if ($CpuLimit -gt 0) {
    $allowed = $originalAffinity.ToInt64()
    $affinity = 0L
    $count = 0
    for ($i = 0; $i -lt 63 -and $count -lt $CpuLimit; $i++) {
      $bit = 1L -shl $i
      if ($allowed -band $bit) { $affinity = $affinity -bor $bit; $count++ }
    }
    if ($affinity -ne 0) { $shellProcess.ProcessorAffinity = [IntPtr]$affinity }
  }
  & $UnityCli run $projectPath --timeout 900 --log-file $buildLog --no-tail -- -nographics -job-worker-count 1 -executeMethod Catnight.Editor.Bootstrap.BuildWindows
  if ($LASTEXITCODE -ne 0) { throw "Unity Windows build failed. See $buildLog." }
} finally {
  $shellProcess.ProcessorAffinity = $originalAffinity
  $env:CATNIGHT_BUILD_NAME = $previousBuildName
}
