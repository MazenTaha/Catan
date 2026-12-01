"""Import the original focal coast kit, preserving every other generated asset family."""
from pathlib import Path
import json,gc
import unreal

project=Path(unreal.Paths.project_dir()).resolve();root='/Game/Generated/Coast'
manifest=json.loads((project/'SourceArt/Coast/manifest.json').read_text())
assets=unreal.get_editor_subsystem(unreal.EditorAssetSubsystem);tools=unreal.AssetToolsHelpers.get_asset_tools()
mel=unreal.MaterialEditingLibrary;assets.make_directory(root)
world=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
unreal.SystemLibrary.execute_console_command(world,'Interchange.FeatureFlags.Import.FBX 0')
base=unreal.load_asset(root+'/M_Coast')
if not base:base=tools.create_asset('M_Coast',root,unreal.Material,unreal.MaterialFactoryNew())
mel.delete_all_material_expressions(base);base.set_editor_property('two_sided',True)
base.set_editor_property('used_with_instanced_static_meshes',True)
vc=mel.create_material_expression(base,unreal.MaterialExpressionVertexColor,-300,0)
color=mel.create_material_expression(base,unreal.MaterialExpressionVectorParameter,-600,150)
color.set_editor_property('parameter_name','Color');color.set_editor_property('default_value',unreal.LinearColor(1,1,1,1))
paint=mel.create_material_expression(base,unreal.MaterialExpressionMultiply,-100,0)
assert mel.connect_material_expressions(vc,'',paint,'A')
assert mel.connect_material_expressions(color,'RGB',paint,'B')
assert mel.connect_material_property(paint,'',unreal.MaterialProperty.MP_BASE_COLOR)
for name,value,prop in [('Roughness',.82,unreal.MaterialProperty.MP_ROUGHNESS),('Metallic',0,unreal.MaterialProperty.MP_METALLIC)]:
 p=mel.create_material_expression(base,unreal.MaterialExpressionScalarParameter,-300,200 if name=='Roughness' else 300)
 p.set_editor_property('parameter_name',name);p.set_editor_property('default_value',value)
 assert mel.connect_material_property(p,'',prop)
mel.recompile_material(base);assets.save_loaded_asset(base)
materials={}
for slot in ['Wood','Stone','Metal','Brass','Cloth','Glow','Water','Foliage','Owner_Field','Tint_Cloth']:
 path=root+'/MI_'+slot;mi=unreal.load_asset(path)
 if not mi:mi=tools.create_asset('MI_'+slot,root,unreal.MaterialInstanceConstant,unreal.MaterialInstanceConstantFactoryNew())
 mel.set_material_instance_parent(mi,base)
 mel.set_material_instance_scalar_parameter_value(mi,'Roughness',.4 if slot in ['Metal','Brass'] else .85)
 mel.set_material_instance_scalar_parameter_value(mi,'Metallic',.65 if slot in ['Metal','Brass'] else 0)
 if slot=='Owner_Field':mel.set_material_instance_vector_parameter_value(mi,'Color',unreal.LinearColor(.09,.17,.23,1))
 assets.save_loaded_asset(mi);materials[slot]=mi
for name in manifest['models']:
 prior=unreal.load_asset(root+'/SM_'+name) if assets.does_asset_exist(root+'/SM_'+name) else None
 if prior:
  previous=prior.get_editor_property('asset_import_data')
  if str(previous.get_class().get_name())=='InterchangeAssetImportData':
   previous=None;prior=None;gc.collect();unreal.SystemLibrary.collect_garbage()
   assert assets.delete_asset(root+'/SM_'+name), 'Could not replace the incorrectly scaled generated import'
  else:
   previous.set_editor_property('convert_scene_unit',True)
   assets.save_loaded_asset(prior)
 ui=unreal.FbxImportUI();ui.set_editor_property('automated_import_should_detect_type',False)
 ui.set_editor_property('mesh_type_to_import',unreal.FBXImportType.FBXIT_STATIC_MESH)
 ui.set_editor_property('import_as_skeletal',False);ui.set_editor_property('import_mesh',True)
 ui.set_editor_property('import_materials',False);ui.set_editor_property('import_textures',False)
 data=ui.static_mesh_import_data;data.set_editor_property('combine_meshes',True)
 data.set_editor_property('convert_scene_unit',True)
 data.set_editor_property('force_front_x_axis',True);data.set_editor_property('auto_generate_collision',False)
 data.set_editor_property('vertex_color_import_option',unreal.VertexColorImportOption.REPLACE)
 task=unreal.AssetImportTask();task.filename=str(project/'SourceArt/Coast'/(name+'.fbx'))
 task.destination_path=root;task.destination_name='SM_'+name;task.automated=True;task.replace_existing=True;task.save=True
 task.factory=unreal.FbxFactory();task.options=ui;tools.import_asset_tasks([task])
 mesh=unreal.load_asset(root+'/SM_'+name);assert mesh,name
 assert mesh.get_num_vertices(0)>0, name
 for i,slot in enumerate(mesh.static_materials):
  key=str(slot.material_slot_name)
  mesh.set_material(i,materials.get(key,materials['Stone']))
 body=mesh.get_editor_property('body_setup');assert body,name
 body.set_editor_property('double_sided_geometry',True)
 body.set_editor_property('collision_trace_flag',unreal.CollisionTraceFlag.CTF_USE_COMPLEX_AS_SIMPLE)
 assets.save_loaded_asset(mesh)
 bounds=mesh.get_bounding_box();size=bounds.max-bounds.min
 limits={'CoastalCottage':(600,800),'HearthOak':(1000,1600),'BlossomTree':(600,1100),'StoneWall':(70,110),'SlateOutcrop':(300,700),'PavingStone':(2,6)}
 low,high=limits[name]
 assert low<size.z<high,f'Unexpected metre conversion: {name} {size}'
 unreal.log(f'COAST ASSET {name}: {size}; exact static mesh collision')
assets.save_directory(root,only_if_is_dirty=False,recursive=True)
unreal.log('COAST IMPORT PASSED: six original models and physical cottage shell')
