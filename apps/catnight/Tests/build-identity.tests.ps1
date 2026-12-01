$ErrorActionPreference='Stop'
. "$PSScriptRoot/../build-identity.ps1"
$root=Join-Path $PSScriptRoot ('../Saved/IdentityChecks/'+[Guid]::NewGuid().ToString('N'))
foreach($dir in @('Source','Content/Generated/Island/Review','Binaries')){New-Item -ItemType Directory -Force -Path (Join-Path $root $dir) | Out-Null}
$source=Join-Path $root 'Source/Pawn.cpp'
[IO.File]::WriteAllText($source,'alpha')
$stamp=(Get-Item $source).LastWriteTimeUtc
$first=Get-CatnightFingerprint $root
if($first -ne (Get-CatnightFingerprint $root)){throw 'Fingerprint is not stable'}
[IO.File]::WriteAllText($source,'bravo');(Get-Item $source).LastWriteTimeUtc=$stamp
$changed=Get-CatnightFingerprint $root
if($first -eq $changed){throw 'Same-length source changes were missed'}
[IO.File]::WriteAllText((Join-Path $root 'Binaries/Game.exe'),'build output')
[IO.File]::WriteAllText((Join-Path $root 'Content/Generated/Island/Review/Preview.umap'),'editor camera')
if($changed -ne (Get-CatnightFingerprint $root)){throw 'Non-runtime output invalidated fingerprint'}
[IO.File]::WriteAllText((Join-Path $root 'Content/Generated/Material.uasset'),'runtime art')
if($changed -eq (Get-CatnightFingerprint $root)){throw 'Changed runtime art was missed'}
Write-Host 'BUILD IDENTITY PASSED: stable hashes, source and runtime-art changes, ignored build/editor output'
