param([string]$Engine='E:/UE_5.8',[string]$Blender='E:/Blender/blender.exe')
$ErrorActionPreference='Stop'
$repo=(Resolve-Path "$PSScriptRoot/../..").Path
& $Blender -b --python-exit-code 1 -P "$repo/assets/blender/coastal_village.py"
if($LASTEXITCODE -ne 0){throw 'Coastal Blender export failed'}
$log="$PSScriptRoot/Saved/Logs/coast-import.log"
& "$Engine/Engine/Binaries/Win64/UnrealEditor-Cmd.exe" "$PSScriptRoot/Catnight.uproject" -run=pythonscript "-script=$PSScriptRoot/Tools/import_coast.py" '-DisablePlugins=AllToolsets,ModelContextProtocol' -unattended -nosplash -nosound -nullrhi "-abslog=$log" | Out-Null
if($LASTEXITCODE -ne 0){throw "Coastal import failed: $log"}
Write-Host 'Imported the original coastal focal models and collision.'
