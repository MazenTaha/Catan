param([switch]$Build)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if ($Build) {
  & (Join-Path $repo 'native/build.ps1') -UnityPlugin
  if ($LASTEXITCODE -ne 0) { throw 'The Unity rules build failed.' }
}
$source = Join-Path $repo 'native/build/CatnightRulesUnity.dll'
if (-not (Test-Path -LiteralPath $source)) { throw 'Build the rules DLL first (use -Build).' }
$destination = Join-Path $PSScriptRoot 'Game/Runtime/Plugins/x86_64'
New-Item -ItemType Directory -Force $destination | Out-Null
Copy-Item -LiteralPath $source -Destination (Join-Path $destination 'CatnightRulesUnity.dll')
Write-Host 'Staged the native rules for the Windows Unity Editor and Player.'
