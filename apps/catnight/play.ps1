# Launch this checkout's verified native package; never silently fall back to another checkout.
param([switch]$CheckOnly,[switch]$BuildIfNeeded)
$ErrorActionPreference='Stop'
. "$PSScriptRoot/build-identity.ps1"
$package=Join-Path $PSScriptRoot 'Packaged/Windows'
$manifest=Join-Path $package 'Catnight-build.json'
function Read-CurrentBuild {
  if(-not(Test-Path -LiteralPath $manifest)){return $null}
  $identity=Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
  if($identity.schema -ne 1 -or $identity.sourceFingerprint -ne (Get-CatnightFingerprint $PSScriptRoot)){return $null}
  if($identity.executable -ne 'Catnight/Binaries/Win64/Catnight.exe'){return $null}
  $exe=Join-Path $package $identity.executable
  if(-not(Test-Path -LiteralPath $exe)){return $null}
  if((Get-CatnightFileHash $exe) -ne $identity.executableSha256){return $null}
  if(-not $identity.containers.Count){return $null}
  foreach($container in $identity.containers) {
    $path=Join-Path $package $container.path
    if(-not(Test-Path -LiteralPath $path)){return $null}
    if((Get-CatnightFileHash $path) -ne $container.sha256){return $null}
  }
  return $identity
}
$identity=Read-CurrentBuild
if(-not $identity -and $BuildIfNeeded -and -not $CheckOnly) {
  Write-Host 'Updating the native game from this checkout...'
  & "$PSScriptRoot/package-game.ps1"
  $identity=Read-CurrentBuild
}
if(-not $identity){throw 'This native package is missing or older than its source/art. Run pnpm catnight:package, or pnpm catnight:play to rebuild and play.'}
Write-Host "Verified native build: $($identity.buildId)"
Write-Host (Join-Path $package $identity.executable)
if(-not $CheckOnly) {
  Start-Process -FilePath (Join-Path $package $identity.executable) -WorkingDirectory $package -WindowStyle Normal | Out-Null
}
