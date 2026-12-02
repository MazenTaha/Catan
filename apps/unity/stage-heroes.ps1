param([switch]$Rebuild, [string]$Blender = 'E:/Blender/blender.exe')
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if ($Rebuild) {
  Push-Location $repo
  try {
    & $Blender -b -P apps/catnight/Tools/build_heroes.py
    if ($LASTEXITCODE -ne 0) { throw 'Character export failed.' }
  } finally { Pop-Location }
}

$source = Join-Path $repo 'apps/catnight/SourceArt/Heroes'
$output = Join-Path $PSScriptRoot 'Game/Runtime/Resources/Generated/Heroes'
$models = [ordered]@{
  Knight = @('Idle','Walk','Run','CrouchIdle','CrouchWalk','RideIdle','RideWalk','RideGallop')
  Horse = @('Idle','Walk','Gallop')
}
foreach ($name in $models.Keys) {
  $destination = Join-Path $output $name
  New-Item -ItemType Directory -Force $destination | Out-Null
  $files = @("$name.fbx") + @($models[$name] | ForEach-Object { "${name}_$_.fbx" })
  foreach ($file in $files) {
    $input = Join-Path $source $file
    if (-not (Test-Path -LiteralPath $input)) { throw "Missing original export $file. Use -Rebuild." }
    Copy-Item -LiteralPath $input -Destination (Join-Path $destination $file)
  }
}
Write-Host 'Staged the original knight and horse rigs and eleven animation clips.'
