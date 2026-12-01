"""Build the shared greybox through the isolated Unreal editor's MCP.

python assets/blender/quality_slice_unreal.py --url http://127.0.0.1:8001/mcp
Creates an editor-only review map; never changes the playable 19-hex island.
"""
import argparse
import json
from pathlib import Path
import sys

from quality_slice import brief

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'apps/catnight/Tools'))
from unreal_mcp import UnrealMCP

SCENE='editor_toolset.toolsets.scene.SceneTools'
ASSET='editor_toolset.toolsets.asset.AssetTools'
OBJECT='editor_toolset.toolsets.object.ObjectTools'
LEVEL='/Game/Generated/Island/Review/QualitySliceV1'


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--url',default='http://127.0.0.1:8001/mcp')
    args=parser.parse_args()
    client=UnrealMCP(args.url)
    def call(group,tool_name,**kwargs):
        result=client.tool('call_tool',{'toolset_name':group,'tool_name':tool_name,'arguments':kwargs})
        return json.loads(next(c['text'] for c in result['content'] if c['type']=='text')).get('returnValue')
    def xform(p=(0,0,0),size=(1,1,1),pitch=0,yaw=0):
        return dict(location=dict(zip('xyz',[v*100 for v in p])),scale=dict(zip('xyz',size)),
                    rotation=dict(pitch=pitch,yaw=yaw,roll=0))
    # The public asset-save MCP API does not persist map packages. Seed with the commandlet;
    # save populated maps with the editor's Save command and verify them after reloading.
    if not call(ASSET,'exists',path=LEVEL):
        raise RuntimeError('Seed the blank map with quality_slice_seed.py first')
    call(SCENE,'load_level',level_path=LEVEL)
    existing=call(SCENE,'find_actors',name='',tag='',collision_channels=[])
    defaults={'WorldSettings','Brush_0','BuoyancyManager_0','DefaultPhysicsVolume_0',
              'GameplayDebuggerPlayerManager_0','ChaosDebugDrawActor','AbstractNavData-Default'}
    if any(a['refPath'].rsplit('.',1)[-1] not in defaults for a in existing):
        raise RuntimeError('Review map contains authored actors; preserve it and choose a new version')
    created=[]
    for p in brief()['parts']:
        actor=call(SCENE,'add_to_scene_from_asset',asset_path='/Engine/BasicShapes/'+p['shape'],
                   name='Quality_'+p['name'],xform=xform(p['p'],p['size'],p['pitch'],p['yaw']),snap_to_ground=False)
        if not actor: raise RuntimeError('Could not place '+p['name'])
        created.append(actor)
    for kind,pitch,yaw in [('DirectionalLight',-35,-45),('SkyAtmosphere',0,0),('SkyLight',0,0)]:
        actor=call(SCENE,'add_to_scene_from_class',actor_type={'refPath':'/Script/Engine.'+kind},
                   name='Quality_'+kind,xform=xform((0,0,30),pitch=pitch,yaw=yaw),snap_to_ground=False)
        assert actor,kind
        if kind in ('DirectionalLight','SkyLight'):
            component=json.loads(call(OBJECT,'get_properties',instance=actor,properties=['lightComponent']))['lightComponent']
            values={'mobility':'Movable'}
            if kind=='DirectionalLight': values.update({'intensity':5,'bAtmosphereSunLight':True})
            assert call(OBJECT,'set_properties',instance=component,values=json.dumps(values))
    current=call(SCENE,'get_current_level')
    if LEVEL not in json.dumps(current): raise RuntimeError('Unexpected current review level')
    out=ROOT/'apps/catnight/SourceArt/QualitySlice'
    out.mkdir(parents=True,exist_ok=True)
    report=brief();report.update({'unrealLevel':LEVEL,'actors':created,'playableIntegratedScene':False,'saveVerificationPending':True,
        'note':'Editor composition/scale blockout. Grey primitives; not accepted art or a controller clearance test.'})
    # Keep the camera settled while capturing; compare Blender's colored overview separately.
    for name,pose in [('unreal-overview',xform((5,-60,55),pitch=-40,yaw=86)),
                      ('unreal-doorway',xform((-13,0,1.8),pitch=0,yaw=-120))]:
        client.capture_viewport(out/(name+'.png'),{'captureTransform':pose},warmup_frames=64)
    report['supportChecks']='Not yet performed: editor geometry is not integrated player collision.'
    (out/'unreal-review.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    print('QUALITY SLICE MCP: '+LEVEL+'; '+str(len(created))+' placeholder actors; save and reload in the editor to verify persistence')


if __name__=='__main__': main()
