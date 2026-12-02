param([switch]$Rebuild, [string]$Blender = 'E:/Blender/blender.exe')
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if ($Rebuild) {
  Push-Location $repo
  try {
    & $Blender -b -P assets/blender/coastal_village.py
    if ($LASTEXITCODE -ne 0) { throw 'Coastal Blender export failed.' }
  } finally { Pop-Location }
}
$generated = Join-Path $PSScriptRoot 'Game/Runtime/Resources/Generated'
$art = Join-Path $generated 'Art'
$fonts = Join-Path $generated 'Fonts'
$cards = Join-Path $generated 'Cards'
$textures = Join-Path $generated 'Textures'
New-Item -ItemType Directory -Force $art, $fonts, $cards, $textures | Out-Null
foreach ($model in @('CoastalCottage', 'HearthOak', 'BlossomTree', 'StoneWall', 'SlateOutcrop', 'PavingStone', 'CoastSheep')) {
  $source = Join-Path $repo "apps/catnight/SourceArt/Coast/$model.fbx"
  if (-not (Test-Path -LiteralPath $source)) { throw "Missing $model.fbx; use -Rebuild to generate the original art." }
  Copy-Item -LiteralPath $source -Destination (Join-Path $art "$model.fbx")
}
# The table's board models: the web game's Blender GLB families, joined per model by the same split
# the Unreal import uses, then imported by glTFast (vertex colours, textures and leaf cut-outs intact).
$board = Join-Path $generated 'Board'
$models = Join-Path $repo 'apps/catnight/SourceArt/Models'
New-Item -ItemType Directory -Force $board | Out-Null
if ($Rebuild -or -not (Test-Path -LiteralPath (Join-Path $models 'village.glb'))) {
  & $Blender -b -P (Join-Path $repo 'apps/catnight/Tools/split_models.py') -- (Join-Path $repo 'apps/web/public/models') $models
  if ($LASTEXITCODE -ne 0) { throw 'Splitting the board models failed.' }
}
foreach ($family in @('flora', 'props', 'rocks', 'village')) {
  Copy-Item -LiteralPath (Join-Path $models "$family.glb") -Destination (Join-Path $board "$family.glb")
}
foreach ($name in @('IMFellDWPica-Regular', 'IMFellEnglishSC-Regular', 'UnifrakturCook-Bold')) {
  Copy-Item -LiteralPath (Join-Path $repo "apps/catnight/Content/Slate/Fonts/$name.ttf") -Destination (Join-Path $fonts "$name.ttf")
}
$kit = Join-Path $repo 'apps/catnight/Content/Slate/HallKit'
foreach ($name in @('wood', 'clay', 'wool', 'grain', 'ore', 'warden', 'relic', 'decree', 'harvest', 'tithe')) {
  Copy-Item -LiteralPath (Join-Path $kit "cards/$name.png") -Destination (Join-Path $cards "$name.png")
}
foreach ($name in @('oak-tile', 'parchment', 'stone-wall-tile', 'vellum')) {
  Copy-Item -LiteralPath (Join-Path $kit "textures/$name.png") -Destination (Join-Path $textures "$name.png")
}
foreach ($surface in @('grass', 'soil', 'rock', 'sand')) {
  $name = "ground-$surface.jpg"
  Copy-Item -LiteralPath (Join-Path $repo "apps/web/public/textures/$name") -Destination (Join-Path $textures $name)
}
# The rest of the Hall & Chart kit the table's panels are drawn with: arms, bone dice and ornaments.
$hall = Join-Path $generated 'Hall'
New-Item -ItemType Directory -Force $hall | Out-Null
Copy-Item -Path (Join-Path $kit 'arms/*.png'), (Join-Path $kit 'dice/*.png') -Destination $hall
foreach ($name in @('ribbon-title', 'ribbon-label', 'wax-seal', 'wax-seal-small', 'iron-corner', 'roundel', 'crest', 'scale-bar-meter')) {
  Copy-Item -LiteralPath (Join-Path $kit "ornaments/$name.png") -Destination (Join-Path $hall "$name.png")
}
Write-Host 'Staged the original coastal models, sheep, ground textures and Hall & Chart art.'
