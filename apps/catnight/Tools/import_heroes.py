"""Import the reproducible Blender heroes, skeletal rigs and baked clips into native Unreal."""
from pathlib import Path
import json
import unreal

ROOT='/Game/Generated/Heroes'
project=Path(unreal.Paths.project_dir())
source=project/'SourceArt/Heroes'
manifest=json.loads((source/'manifest.json').read_text(encoding='utf-8'))
assets=unreal.get_editor_subsystem(unreal.EditorAssetSubsystem)
tools=unreal.AssetToolsHelpers.get_asset_tools()
mel=unreal.MaterialEditingLibrary
if assets.does_directory_exist(ROOT): assets.delete_directory(ROOT)
assets.make_directory(ROOT)
base=tools.create_asset('M_Hero',ROOT,unreal.Material,unreal.MaterialFactoryNew())
base.set_editor_property('used_with_skeletal_mesh',True)
base.set_editor_property('two_sided',True)
vc=mel.create_material_expression(base,unreal.MaterialExpressionVertexColor,-600,0)
mel.connect_material_property(vc,'',unreal.MaterialProperty.MP_BASE_COLOR)
for name,prop,value,y in [('Roughness',unreal.MaterialProperty.MP_ROUGHNESS,.7,200),('Metallic',unreal.MaterialProperty.MP_METALLIC,0,300)]:
    p=mel.create_material_expression(base,unreal.MaterialExpressionScalarParameter,-600,y)
    p.set_editor_property('parameter_name',name); p.set_editor_property('default_value',value)
    mel.connect_material_property(p,'',prop)
mel.recompile_material(base)
# Full-precision recorder compression keeps tiny end-chain seams out of these short loops.
compression=tools.duplicate_asset('HeroCompression',ROOT,unreal.load_asset('/Engine/Animation/DefaultRecorderBoneCompression'))
assert compression, 'Native animation compression settings missing'
assets.save_loaded_asset(compression)

# Original fur and strand coverage come from the Blender authoring script.
textures={}
for name in ['HorseCoatNormal','HorseCoatRoughness','HorseHairCoverage']:
    t=unreal.AssetImportTask();t.filename=str(source/(name+'.png'));t.destination_path=ROOT
    t.destination_name='T_'+name;t.automated=True;t.replace_existing=True;t.save=True
    tools.import_asset_tasks([t]);tex=unreal.load_asset(ROOT+'/T_'+name);assert tex,name
    tex.set_editor_property('srgb',False)
    if name.endswith('Normal'):
        tex.set_editor_property('compression_settings',unreal.TextureCompressionSettings.TC_NORMALMAP)
        tex.set_editor_property('flip_green_channel',True)
    if name=='HorseHairCoverage':
        tex.set_editor_property('do_scale_mips_for_alpha_coverage',True)
        tex.set_editor_property('alpha_coverage_thresholds',unreal.Vector4(0,0,0,.25))
    assets.save_loaded_asset(tex);textures[name]=tex

def sampled(mat,name,kind):
    node=mel.create_material_expression(mat,unreal.MaterialExpressionTextureSample,-500,500)
    node.texture=textures[name];node.set_editor_property('sampler_type',kind)
    return node

coat=tools.duplicate_asset('M_HorseCoat',ROOT,base)
spec=mel.create_material_expression(coat,unreal.MaterialExpressionConstant,-500,750)
spec.set_editor_property('r',.28)
mel.connect_material_property(spec,'',unreal.MaterialProperty.MP_SPECULAR)
normal=sampled(coat,'HorseCoatNormal',unreal.MaterialSamplerType.SAMPLERTYPE_NORMAL)
assert mel.connect_material_property(normal,'RGB',unreal.MaterialProperty.MP_NORMAL)
rough=sampled(coat,'HorseCoatRoughness',unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR)
assert mel.connect_material_property(rough,'R',unreal.MaterialProperty.MP_ROUGHNESS)
mel.recompile_material(coat);assets.save_loaded_asset(coat)
hair=tools.duplicate_asset('M_HorseHair',ROOT,base)
hair.set_editor_property('blend_mode',unreal.BlendMode.BLEND_MASKED)
hair.set_editor_property('opacity_mask_clip_value',.25)
hair.set_editor_property('shading_model',unreal.MaterialShadingModel.MSM_HAIR)
coverage=sampled(hair,'HorseHairCoverage',unreal.MaterialSamplerType.SAMPLERTYPE_LINEAR_COLOR)
assert mel.connect_material_property(coverage,'A',unreal.MaterialProperty.MP_OPACITY_MASK)
tangent=mel.create_material_expression(hair,unreal.MaterialExpressionVertexTangentWS,-500,650)
assert mel.connect_material_property(tangent,'',unreal.MaterialProperty.MP_TANGENT)
mel.recompile_material(hair);assets.save_loaded_asset(hair)



def task(path,name,options):
    t=unreal.AssetImportTask()
    t.filename=str(path); t.destination_path=ROOT; t.destination_name=name
    t.automated=True; t.replace_existing=True; t.save=True
    t.factory=unreal.FbxFactory(); t.options=options
    tools.import_asset_tasks([t])
    return t.get_objects()


for family,info in manifest['models'].items():
    ui=unreal.FbxImportUI()
    ui.set_editor_property('automated_import_should_detect_type',False)
    ui.set_editor_property('mesh_type_to_import',unreal.FBXImportType.FBXIT_SKELETAL_MESH)
    ui.set_editor_property('import_as_skeletal',True)
    ui.set_editor_property('import_mesh',True)
    ui.set_editor_property('import_animations',False)
    ui.set_editor_property('import_materials',False)
    ui.set_editor_property('import_textures',False)
    ui.set_editor_property('create_physics_asset',False)
    data=ui.skeletal_mesh_import_data
    data.set_editor_property('vertex_color_import_option',unreal.VertexColorImportOption.REPLACE)
    data.set_editor_property('use_t0_as_ref_pose',False)
    data.set_editor_property('convert_scene_unit',True)
    objs=task(source/(family+'.fbx'),'SK_'+family,ui)
    mesh=next((o for o in objs if isinstance(o,unreal.SkeletalMesh)),None)
    if not mesh: raise RuntimeError(f'No skeletal mesh for {family}: {objs}')
    if mesh.get_name()!='SK_'+family:
        assets.rename_asset(mesh.get_path_name(),ROOT+'/SK_'+family)
    slots=mesh.get_editor_property('materials')
    for i,slot in enumerate(slots):
        name=str(slot.material_slot_name)
        mi=tools.create_asset('MI_'+family+'_'+str(i),ROOT,unreal.MaterialInstanceConstant,unreal.MaterialInstanceConstantFactoryNew())
        parent=coat if family=='Horse' and name.startswith('Coat') else hair if family=='Horse' and name.startswith('Hair') else base
        mel.set_material_instance_parent(mi,parent)
        roughness=.12 if name.startswith('Eye') else .38 if name.startswith('Hoof') else .42 if name.startswith('Hair') else .3 if name.startswith('Metal') else .50 if 'Steel' in name else .92 if 'Cloth' in name or 'Owner' in name else .62
        mel.set_material_instance_scalar_parameter_value(mi,'Roughness',roughness)
        mel.set_material_instance_scalar_parameter_value(mi,'Metallic',.75 if name.startswith('Metal') else .7 if 'Steel' in name else 0)
        slot.set_editor_property('material_interface',mi)
        slots[i]=slot
    mesh.set_editor_property('materials',slots)
    skeleton=mesh.get_editor_property('skeleton')
    for mode in info['clips']:
        options=unreal.FbxImportUI()
        options.set_editor_property('automated_import_should_detect_type',False)
        options.set_editor_property('mesh_type_to_import',unreal.FBXImportType.FBXIT_ANIMATION)
        options.set_editor_property('import_as_skeletal',True)
        options.set_editor_property('import_mesh',False)
        options.set_editor_property('import_animations',True)
        options.set_editor_property('skeleton',skeleton)
        options.anim_sequence_import_data.set_editor_property('convert_scene_unit',True)
        options.anim_sequence_import_data.set_editor_property('use_default_sample_rate',False)
        options.anim_sequence_import_data.set_editor_property('custom_sample_rate',60)
        options.anim_sequence_import_data.set_editor_property('import_bone_tracks',True)
        clips=task(source/(family+'_'+mode+'.fbx'),'A_'+family+'_'+mode,options)
        seq=next((o for o in clips if isinstance(o,unreal.AnimSequence)),None)
        if not seq: raise RuntimeError(f'No animation {family}/{mode}')
        desired=ROOT+'/A_'+family+'_'+mode
        if seq.get_path_name().split('.')[0]!=desired: assets.rename_asset(seq.get_path_name(),desired)
        seq.set_editor_property('enable_root_motion',False)
        # Keep the extremities continuous after animation compression.
        seq.set_editor_property('bone_compression_settings',compression)
        seq.set_editor_property('allow_frame_stripping',False)
        unreal.log('HERO IMPORT clip '+seq.get_path_name())
    assets.save_loaded_asset(mesh)
    unreal.log(f'HERO IMPORT {family}: {len(info["clips"])} clips, {info["triangles"]} triangles')
assets.save_directory(ROOT,only_if_is_dirty=False,recursive=True)
unreal.log('HERO IMPORT COMPLETE')
