# Shared by packaging and the developer launcher. Generated reports stay beside the package.
function Get-CatnightFileHash([string]$Path) {
  # UAT can change module discovery; hashing must also work after the cook.
  $algorithm=[Security.Cryptography.SHA256]::Create()
  $stream=[IO.File]::OpenRead($Path)
  try { return ([BitConverter]::ToString($algorithm.ComputeHash($stream))).Replace('-','').ToLowerInvariant() }
  finally {$stream.Dispose();$algorithm.Dispose()}
}
function Get-CatnightFingerprint([string]$ProjectRoot) {
  $root=(Resolve-Path -LiteralPath $ProjectRoot).Path
  $inputs=@()
  foreach($folder in @('Source','Config','Tools','Plugins/CatnightRules/Source','Content/Generated','Content/Slate')) {
    $path=Join-Path $root $folder
    if(Test-Path -LiteralPath $path) {
      $inputs+=Get-ChildItem -LiteralPath $path -Recurse -File | Where-Object {
        $_.FullName -notmatch '[\\/]__pycache__[\\/]|[\\/]Generated[\\/]Island[\\/]Review[\\/]'
      }
    }
  }
  $inputs+=Get-ChildItem -LiteralPath $root -File | Where-Object {$_.Extension -in @('.ps1','.uproject')}
  $plugin=Join-Path $root 'Plugins/CatnightRules/CatnightRules.uplugin'
  if(Test-Path -LiteralPath $plugin){$inputs+=Get-Item -LiteralPath $plugin}
  $rows=New-Object Text.StringBuilder
  # Windows PowerShell and PowerShell 7 use different culture collation tables.
  # A package fingerprint must depend on bytes, never the launching shell's sort order.
  [string[]]$paths=@($inputs | ForEach-Object {$_.FullName})
  [Array]::Sort($paths,[StringComparer]::Ordinal)
  $previous=$null
  foreach($filePath in $paths) {
    if($filePath -ceq $previous){continue}
    $previous=$filePath
    $relative=$filePath.Substring($root.Length+1).Replace('\','/')
    $hash=(Get-CatnightFileHash $filePath)
    [void]$rows.AppendLine("$relative|$hash")
  }
  $algorithm=[Security.Cryptography.SHA256]::Create()
  try { return ([BitConverter]::ToString($algorithm.ComputeHash([Text.Encoding]::UTF8.GetBytes($rows.ToString())))).Replace('-','').ToLowerInvariant() }
  finally {$algorithm.Dispose()}
}

function Write-CatnightBuildIdentity([string]$ProjectRoot,[string]$PackageRoot,[string]$Engine,[string]$Configuration) {
  $project=(Resolve-Path -LiteralPath $ProjectRoot).Path
  $package=(Resolve-Path -LiteralPath $PackageRoot).Path
  $fingerprint=Get-CatnightFingerprint $project
  $head=(& git -C $project rev-parse HEAD).Trim()
  if($LASTEXITCODE -ne 0){throw 'Could not identify source revision'}
  $exe=Join-Path $package 'Catnight/Binaries/Win64/Catnight.exe'
  $version=Get-Content -LiteralPath (Join-Path $Engine 'Engine/Build/Build.version') -Raw | ConvertFrom-Json
  $built=[DateTime]::UtcNow
  $identity=[ordered]@{
    schema=1
    fingerprintAlgorithm='sha256-ordinal-v2'
    buildId=($built.ToString('yyyyMMdd-HHmmss')+'-'+$head.Substring(0,7)+'-'+$fingerprint.Substring(0,8))
    builtAtUtc=$built.ToString('o')
    sourceRoot=$project
    sourceCommit=$head
    sourceDirty=([bool](& git -C $project status --porcelain --untracked-files=no))
    sourceFingerprint=$fingerprint
    configuration=$Configuration
    engineVersion="$($version.MajorVersion).$($version.MinorVersion).$($version.PatchVersion)-$($version.Changelist)"
    executable='Catnight/Binaries/Win64/Catnight.exe'
    executableSha256=(Get-CatnightFileHash $exe)
    containers=@(Get-ChildItem -LiteralPath (Join-Path $package 'Catnight/Content/Paks') -File | Where-Object {$_.Extension -in @('.pak','.utoc','.ucas')} | Sort-Object Name | ForEach-Object {
      @{path=$_.FullName.Substring($package.Length+1).Replace('\','/');sha256=(Get-CatnightFileHash $_.FullName)}
    })
  }
  $identity | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $package 'Catnight-build.json') -Encoding UTF8
  Write-Host "Build identity: $($identity.buildId)"
}
