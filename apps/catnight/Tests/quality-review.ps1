# Reproduce the current quality baseline in the identified Development package.
param([string]$PackageDir=(Join-Path $PSScriptRoot '../Packaged/Windows'),[int]$TimeoutSeconds=180)
$ErrorActionPreference='Stop'
& "$PSScriptRoot/../play.ps1" -CheckOnly
$package=(Resolve-Path -LiteralPath $PackageDir).Path
$identity=Get-Content -LiteralPath (Join-Path $package 'Catnight-build.json') -Raw | ConvertFrom-Json
if($package -ne (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../Packaged/Windows')).Path){throw 'Review the identified package in this checkout'}
$exe=Join-Path $package $identity.executable
$out=Join-Path $PSScriptRoot ('../Saved/QualityReview/package-'+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Force -Path $out | Out-Null
$scenes=@(
 @{Name='long-name-720';W=1280;H=720;Extra=@('-CatnightTab=cards','-CatnightFullLog','-CatnightLongNames')},
 @{Name='long-name-1080';W=1920;H=1080;Extra=@('-CatnightTab=cards','-CatnightLongNames')},
 @{Name='trade-900';W=1600;H=900;Extra=@('-CatnightTab=trade','-CatnightLongNames')},
 @{Name='ocean-grazing';W=1600;H=900;Extra=@('-CatnightIsland=0','-CatnightView=-35000,-24000,1100,-4,36')},
 @{Name='ocean-overhead';W=1600;H=900;Extra=@('-CatnightIsland=0','-CatnightView=-33000,-28000,25000,-30,39')},
 @{Name='ocean-away';W=1600;H=900;Extra=@('-CatnightIsland=0','-CatnightView=-35000,-24000,1100,-4,216')}
)
foreach($scene in $scenes){
 $shot=Join-Path $out ($scene.Name+'.png');$log=Join-Path $out ($scene.Name+'.log')
 $arguments=@('-RenderOffscreen','-ForceRes','-windowed',"-ResX=$($scene.W)","-ResY=$($scene.H)",'-unattended','-nosplash','-nosound','-CatnightNoSave','-CatnightFixture=40','-CatnightFixturePhase=main','-CatnightFixtureSeed=rework-ui',"-abslog=`"$log`"","-CatnightShot=`"$shot`"",'-CatnightShotAfter=12',"-ExecCmds=`"r.SetRes $($scene.W)x$($scene.H)w,r.MotionBlurQuality 0`"")+$scene.Extra
 Write-Host "Reviewing packaged $($scene.Name)..."
 $process=Start-Process -FilePath $exe -ArgumentList $arguments -WorkingDirectory $package -WindowStyle Hidden -PassThru
 if(-not $process.WaitForExit($TimeoutSeconds*1000)){$process.Kill();throw "Review timed out: $log"}
 if($process.ExitCode -ne 0 -or -not(Test-Path -LiteralPath $shot)){throw "Review failed: $log"}
 $text=[IO.File]::ReadAllText($log)
 if($scene.Name -like 'ocean-*' -and $text -notmatch 'CATNIGHT FIXED VIEW'){throw 'Requested fixed camera did not activate'}
 if($text -match 'Fatal error|Ensure condition failed|Log\w+: Error:|Default Material will be used|Failed to compile Material'){throw "Review log errors: $log"}
}
@{buildId=$identity.buildId;sourceFingerprint=$identity.sourceFingerprint;scenes=$scenes;requiresVisualReview=$true;physicalGamepadChecked=$false} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $out 'report.json') -Encoding UTF8
Write-Host "QUALITY CAPTURES: $out"
