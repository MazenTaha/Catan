"""Verify the saved editor blockout, not player-controller comfort or final art."""
import json
import math

from quality_slice import MAIN, SHORE, brief, layout
from quality_slice_unreal import LEVEL, ROOT, SCENE, ASSET
from unreal_mcp import UnrealMCP


def main():
    client=UnrealMCP('http://127.0.0.1:8001/mcp')
    def call(group,name,**kwargs):
        data=client.tool('call_tool',{'toolset_name':group,'tool_name':name,'arguments':kwargs})
        return json.loads(next(c['text'] for c in data['content'] if c['type']=='text')).get('returnValue')
    if call(ASSET,'is_dirty',asset_path=LEVEL):
        raise RuntimeError('Save the review map through Unreal first; do not discard authored changes')
    call(SCENE,'load_level',level_path='/Engine/Maps/Entry')
    call(SCENE,'load_level',level_path=LEVEL)
    # name is a tool argument, so pass it through a separate dictionary.
    result=client.tool('call_tool',{'toolset_name':SCENE,'tool_name':'find_actors',
        'arguments':{'name':'Quality_','tag':'','collision_channels':[]}})
    actors=json.loads(next(c['text'] for c in result['content'] if c['type']=='text'))['returnValue']
    expected=len(layout())+3
    if len(actors)!=expected: raise RuntimeError(f'Expected {expected} saved actors, got {len(actors)}')
    points=set()
    for route in [MAIN,SHORE]:
        for a,b in zip(route,route[1:]):
            steps=math.ceil(math.dist(a,b)/2)
            for i in range(steps+1): points.add(tuple(round(a[j]+(b[j]-a[j])*i/steps,4) for j in range(3)))
    samples=[]
    for x,y,z in sorted(points):
        hit=call(SCENE,'trace_world',start={'x':x*100,'y':y*100,'z':z*100+100},
                 end={'x':x*100,'y':y*100,'z':z*100-150})
        error=None if hit is None else abs(100-hit)/100
        samples.append({'pointM':[x,y,z],'surfaceDeltaM':error})
    failures=[s for s in samples if s['surfaceDeltaM'] is None or s['surfaceDeltaM']>.25]
    out=ROOT/'apps/catnight/SourceArt/QualitySlice'
    report=brief();report.update({'unrealLevel':LEVEL,'persistedActors':len(actors),
        'saveVerificationPending':False,'supportSamples':len(samples),'supportFailures':failures,
        'maxSurfaceDeltaM':max(s['surfaceDeltaM'] or 0 for s in samples),
        'scope':'Saved/reloaded editor map and vertical support only. No capsule, camera, locomotion, human comfort or final art acceptance.',
        'playableIntegratedScene':False})
    (out/'blockout-validation.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
    if failures: raise RuntimeError(f'{len(failures)} blockout support failures; inspect {out}')
    review=out/'unreal-review.json'
    data=json.loads(review.read_text(encoding='utf-8'));data['saveVerificationPending']=False
    data['persistedActors']=len(actors);review.write_text(json.dumps(data,indent=2),encoding='utf-8')
    print(f'BLOCKOUT VERIFIED: {len(actors)} saved actors; {len(samples)} support samples; no failures. Not controller clearance.')


if __name__=='__main__': main()
