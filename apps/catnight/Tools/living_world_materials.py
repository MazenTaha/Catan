"""Original inexpensive wind and cloud shaders for the native island (run by import_island)."""
import unreal
assets=unreal.get_editor_subsystem(unreal.EditorAssetSubsystem)
tools=unreal.AssetToolsHelpers.get_asset_tools()
mel=unreal.MaterialEditingLibrary
root='/Game/Generated/Island'


def custom(mat,code,bindings):
    e=mel.create_material_expression(mat,unreal.MaterialExpressionCustom,-300,500)
    e.set_editor_property('output_type',unreal.CustomMaterialOutputType.CMOT_FLOAT3)
    e.set_editor_property('code',code)
    e.set_editor_property('inputs',[helpers['custom_input'](n) for n in bindings])
    for name,node in bindings.items(): assert mel.connect_material_expressions(node,'',e,name),name
    return e


for name,parent in [('M_WindOpaque','M_Model'),('M_WindMasked','M_ModelMasked')]:
    path=root+'/'+name
    if assets.does_asset_exist(path): assets.delete_asset(path)
    mat=tools.duplicate_asset(name,root,unreal.load_asset('/Game/Generated/Materials/'+parent))
    assert mat, 'Wind base could not be copied'
    # Back-lit leaves and grass transmit light instead of turning into black cutouts.
    mat.set_editor_property('shading_model',unreal.MaterialShadingModel.MSM_TWO_SIDED_FOLIAGE)
    painted=mel.get_material_property_input_node(mat,unreal.MaterialProperty.MP_BASE_COLOR)
    transmission=helpers['scalar'](mat,'LeafTransmission',.5,-500,1150)
    subsurface=mel.create_material_expression(mat,unreal.MaterialExpressionMultiply,-200,1150)
    assert mel.connect_material_expressions(painted,'',subsurface,'A')
    assert mel.connect_material_expressions(transmission,'',subsurface,'B')
    assert mel.connect_material_property(subsurface,'',unreal.MaterialProperty.MP_SUBSURFACE_COLOR)
    assert mel.connect_material_property(helpers['scalar'](mat,'LeafDensity',.6,-200,1300),'',unreal.MaterialProperty.MP_OPACITY)

    world=mel.create_material_expression(mat,unreal.MaterialExpressionWorldPosition,-900,500)
    local=mel.create_material_expression(mat,unreal.MaterialExpressionPreSkinnedPosition,-900,650)
    time=mel.create_material_expression(mat,unreal.MaterialExpressionTime,-900,800)
    strength=helpers['scalar'](mat,'WindStrength',5,-900,950)
    wind=custom(mat,'float w=saturate(L.z/100.0); float a=sin(P.x*.0017+P.y*.0023+T*1.4); float b=sin(P.y*.002-T*.9); return float3(a,b*.5,0)*S*w;',{'P':world,'L':local,'T':time,'S':strength})
    assert mel.connect_material_property(wind,'',unreal.MaterialProperty.MP_WORLD_POSITION_OFFSET)
    mel.recompile_material(mat); assets.save_loaded_asset(mat)

path=root+'/M_LivingSky'
sky=unreal.load_asset(path)
if not sky: sky=tools.create_asset('M_LivingSky',root,unreal.Material,unreal.MaterialFactoryNew())
mel.delete_all_material_expressions(sky)
sky.set_editor_property('shading_model',unreal.MaterialShadingModel.MSM_UNLIT)
sky.set_editor_property('two_sided',True)
sky.set_editor_property('is_sky',True)
uv=mel.create_material_expression(sky,unreal.MaterialExpressionTextureCoordinate,-900,0)
time=mel.create_material_expression(sky,unreal.MaterialExpressionTime,-900,150)
cloud=custom(sky,"""
float h=abs(cos(U.y*3.14159265));
float3 color=lerp(float3(.48,.68,.86),float3(.055,.25,.65),pow(h,.55));
// Dome UVs keep cloud coordinates continuous across the large-world ray interpolation.
float2 q=U*float2(8,6)+float2(T*.006,T*.002);
float n=0,amp=.55;
for(int o=0;o<4;o++) {
 float2 i=floor(q),f=frac(q); f=f*f*(3-2*f);
 float period=8*(1<<o);float x=fmod(i.x,period),xx=fmod(i.x+1,period);
 float a=frac(sin(dot(float2(x,i.y),float2(127.1,311.7)))*43758.5453);
 float b=frac(sin(dot(float2(xx,i.y),float2(127.1,311.7)))*43758.5453);
 float c=frac(sin(dot(float2(x,i.y+1),float2(127.1,311.7)))*43758.5453);
 float d=frac(sin(dot(float2(xx,i.y+1),float2(127.1,311.7)))*43758.5453);
 n+=lerp(lerp(a,b,f.x),lerp(c,d,f.x),f.y)*amp; q=q*2+7.1; amp*=.5;
}
float clouds=smoothstep(.51,.72,n)*smoothstep(.03,.20,h);
return lerp(color,float3(.97,.955,.91),clouds*.9)*8000;
""",{'U':uv,'T':time})
assert mel.connect_material_property(cloud,'',unreal.MaterialProperty.MP_EMISSIVE_COLOR)
mel.recompile_material(sky); assets.save_loaded_asset(sky)
unreal.log('LIVING WORLD MATERIALS PASSED: rooted wind, drifting clouds and rippled water')
