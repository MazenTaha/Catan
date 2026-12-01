"""Unreal Python commandlet: seed a named blank review level; never overwrite artwork."""
from pathlib import Path
import unreal

project=Path(unreal.Paths.project_dir()).resolve()
target=project/'Content/Generated/Island/Review/QualitySliceV1.umap'
if target.exists(): raise RuntimeError('Review map already exists; preserve it and choose a new version')
world=unreal.EditorLoadingAndSavingUtils.new_blank_map(False)
assert unreal.EditorLoadingAndSavingUtils.save_map(world,'/Game/Generated/Island/Review/QualitySliceV1')
unreal.log('QUALITY SLICE EMPTY REVIEW MAP SAVED')
