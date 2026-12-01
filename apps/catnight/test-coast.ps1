# Checks actual CharacterMovement on the authored coast; images still need visual review.
param([switch]$Editor,[string]$Engine='E:/UE_5.8',[switch]$SkipCaptures)
$ErrorActionPreference='Stop'
$out=Join-Path $PSScriptRoot ('Saved/CoastValidation/'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Force -Path $out | Out-Null
$exe=if($Editor){"$Engine/Engine/Binaries/Win64/UnrealEditor-Cmd.exe"}else{"$PSScriptRoot/Packaged/Windows/Catnight/Binaries/Win64/Catnight.exe"}
$prefix=if($Editor){@("`"$PSScriptRoot/Catnight.uproject`"",'-game','-DisablePlugins=AllToolsets,ModelContextProtocol')}else{@()}
$results=@()
function Run-Coast([string]$name,[string[]]$options){
  $log=Join-Path $out "$name.log"
  $arguments=$prefix+@('-unattended','-nosplash','-nosound','-CatnightNoSave','-CatnightFullMotion',"-abslog=`"$log`"")+$options
  $p=Start-Process -FilePath $exe -ArgumentList $arguments -WindowStyle Hidden -PassThru
  if(-not $p.WaitForExit(240000)){$p.Kill();throw "Coast $name timed out: $log"}
  if($p.ExitCode -ne 0){throw "Coast $name exited $($p.ExitCode): $log"}
  $text=[IO.File]::ReadAllText($log)
  if($text -match 'Fatal error|Ensure condition failed|Log\w+: Error:|Default Material will be used|Failed to compile Material'){throw "Coast $name failed log check: $log"}
  return $text
}
foreach($rate in @(10,60,144)){
  Write-Host "Checking five coast movement modes at $rate Hz fixed simulation..."
  $text=Run-Coast "movement-$rate" @('-nullrhi','-CatnightIsland=coast-movement','-UseFixedTimeStep',"-FPS=$rate",'-ExecCmds="t.MaxFPS 0"')
  if($text -notmatch 'COAST MOVEMENT PASSED: (\d+) checks, 0 failures, five walking/riding routes'){throw "Coast route did not pass: $rate"}
  $results+=@{scenario='coastal-movement';fixedSimulationHz=$rate;checks=[int]$Matches[1];failures=0}
}
if(-not $SkipCaptures){
  foreach($view in @('player','clearing','room','shore','lookout')){
    Write-Host "Capturing coastal $view..."
    $shot=Join-Path $out "$view.png"
    $options=@('-CatnightIsland=coast','-RenderOffscreen','-ForceRes','-windowed','-ResX=1600','-ResY=900',"-CatnightShot=`"$shot`"",'-CatnightShotAfter=20')
    if($view -ne 'player'){$options+="-CatnightCoastView=$view"}
    $text=Run-Coast $view $options
    if(-not(Test-Path -LiteralPath $shot)){throw "No coastal $view capture"}
    if($view -ne 'player' -and $text -notmatch "COAST FIXED VIEW $view"){throw "Coast review camera did not activate: $view"}
    $results+=@{scenario='capture';view=$view;file="$view.png";visualAcceptance='requires human review'}
  }
}
@{scope='Coastal route correctness, not final art, hoof/sole animation acceptance or rendering FPS';editor=[bool]$Editor;results=$results} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $out 'report.json') -Encoding UTF8
Write-Host "COAST CHECKS PASSED. Review $out"
