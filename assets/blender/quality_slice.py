"""Editable scale/composition blockout, shared by Blender and Unreal MCP.

Not production art or a replacement strategy layout. Coordinates/dimensions are metres.
Blender: blender -b -P assets/blender/quality_slice.py
"""
from pathlib import Path
import json
import math
import sys

PALETTE = {
    'land': (.28, .39, .20, 1), 'water': (.035, .30, .41, 1),
    'path': (.64, .48, .28, 1), 'plaster': (.82, .72, .48, 1),
    'roof': (.46, .19, .095, 1), 'timber': (.24, .14, .07, 1),
    'leaf': (.15, .29, .12, 1), 'rock': (.30, .35, .39, 1),
    'hero': (.65, .72, .76, 1),
}
MAIN = [(-20,-7,0), (-6,4,0), (10,10,0), (25,20,0),
        (35,25,0), (55,25,4), (55,40,4), (37,40,8)]
SHORE = [(-6,4,0), (-6,-19,0), (-22,-27,0), (-22,-42,0)]


def layout():
    parts = []
    def add(name, shape, p, size, mat, pitch=0, yaw=0):
        parts.append(dict(name=name,shape=shape,p=p,size=size,material=mat,pitch=pitch,yaw=yaw))
    def box(name,p,size,mat,**kw): add(name,'Cube',p,size,mat,**kw)
    box('Land_mass',(15,10,-.5),(110,80,1),'land')
    box('Water_placeholder',(10,-55,-.7),(130,50,.2),'water')
    # Open doorway and room: block out the useful threshold before furniture.
    box('Cottage_floor',(-20,-12,.1),(8,10,.2),'timber')
    for x in [-24, -16]: box('Cottage_side_'+str(x),(x,-12,1.8),(.25,10,3.6),'plaster')
    box('Cottage_back',(-20,-17,1.8),(8,.25,3.6),'plaster')
    for x in [-22.35,-17.65]: box('Door_side_'+str(x),(x,-7,1.8),(3.3,.25,3.6),'plaster')
    box('Door_lintel',(-20,-7,3.05),(1.4,.25,1.1),'plaster')
    for x, pitch in [(-22,35),(-18,-35)]:
        box('Roof_'+str(x),(x,-12,4.9),(4.9,10.6,.25),'roof',pitch=pitch)
    box('Porch',(-20,-5.7,.05),(3,2.6,.1),'timber')
    box('Landing_deck',(-22,-34.5,-.05),(3,16.2,.3),'timber')
    for y in [-28,-34,-40]:
        for x in [-23.1,-20.9]: add('Landing_support_'+str((x,y)),'Cylinder',(x,y,-1.2),(.35,.35,2.6),'timber')
    # Path boxes are dimensioned ramps, not a promise of tested runtime collision.
    for route_name,route in [('Main',MAIN),('Shore',SHORE[:-1])]:
        for i,(a,b) in enumerate(zip(route,route[1:])):
            dx,dy,dz=[b[j]-a[j] for j in range(3)]
            run=math.hypot(dx,dy); length=math.sqrt(run*run+dz*dz)
            width=2.5 if dz else 3
            box(route_name+'_path_'+str(i),tuple((a[j]+b[j])/2 for j in range(3)),
                (length+.15,width,.16),'path',pitch=math.degrees(math.atan2(dz,run)),yaw=math.degrees(math.atan2(dy,dx)))
    box('Upper_turn',(58.5,32.5,1.9),(7,19,3.8),'rock')
    box('Lookout_mass',(33,40,3.8),(8,9,7.6),'rock')
    box('Lookout_platform',(33,40,8),(8,6,.2),'timber')
    # Keep the route open; tree blobs establish masses and clearings only.
    for i,(x,y,r,h) in enumerate([(-8,11,4.5,9),(7,18,3.5,8),(18,7,3,7),
                                (21,29,4,9),(30,13,3,7),(32,34,3.5,8)]):
        add('Tree_trunk_'+str(i),'Cylinder',(x,y,h*.3),(.7,.7,h*.6),'timber')
        add('Tree_canopy_'+str(i),'Sphere',(x,y,h*.75),(r*2,r*1.8,h*.65),'leaf')
    add('Human_180cm','Cylinder',(-18,-4,.9),(.55,.55,1.8),'hero')
    return parts


def brief():
    segments = [math.dist(a,b) for route in [MAIN,SHORE] for a,b in zip(route,route[1:])]
    return dict(stage='scale/composition blockout; not finished art or a playable integrated scene',
                units='metres',routeLengthM=sum(segments),main=MAIN,shore=SHORE,
                mainWidthM=3,climbWidthM=2.5,doorWidthM=1.4,doorHeightM=2.5,
                highestRiseM=8,steepestRampDegrees=math.degrees(math.atan2(4,18)),
                parts=layout())


def build_blender():
    import bpy
    from mathutils import Vector
    root=Path(__file__).resolve().parents[2]
    out=root/'apps/catnight/SourceArt/QualitySlice'
    out.mkdir(parents=True,exist_ok=True)
    if (out/'quality_slice.blend').exists() and '--refresh-generated' not in sys.argv:
        raise RuntimeError('Editable blockout already exists. Preserve manual edits; use --refresh-generated only for disposable generator output.')
    bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
    materials={}
    for name,color in PALETTE.items():
        m=bpy.data.materials.new(name);m.diffuse_color=color;m.use_nodes=True
        shader=m.node_tree.nodes.get('Principled BSDF')
        shader.inputs['Base Color'].default_value=color
        shader.inputs['Roughness'].default_value=.8
        materials[name]=m
    for p in layout():
        if p['shape']=='Cube': bpy.ops.mesh.primitive_cube_add(size=1)
        elif p['shape']=='Cylinder': bpy.ops.mesh.primitive_cylinder_add(vertices=16,radius=.5,depth=1)
        else: bpy.ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=8,radius=.5)
        o=bpy.context.object;o.name=p['name'];o.location=p['p'];o.dimensions=p['size']
        o.rotation_euler=(0,math.radians(-p['pitch']),math.radians(p['yaw']))
        o.data.materials.append(materials[p['material']])
    bpy.ops.object.light_add(type='SUN',location=(0,0,30))
    bpy.context.object.rotation_euler=(.45,-.4,-.5);bpy.context.object.data.energy=2
    bpy.ops.object.camera_add(location=(-87,-105,105))
    camera=bpy.context.object;camera.rotation_euler=(Vector((10,5,2))-camera.location).to_track_quat('-Z','Y').to_euler()
    camera.data.type='ORTHO';camera.data.ortho_scale=165
    scene=bpy.context.scene;scene.camera=camera;scene.world.color=(.18,.18,.18)
    scene.render.engine='BLENDER_EEVEE_NEXT' if bpy.app.version<(4,2,0) else 'CYCLES'
    if scene.render.engine=='CYCLES': scene.cycles.samples=16
    scene.render.resolution_x=1280;scene.render.resolution_y=960;scene.render.resolution_percentage=100
    scene.render.filepath=str(out/'blockout.png')
    (out/'layout.json').write_text(json.dumps(brief(),indent=2),encoding='utf-8')
    bpy.ops.wm.save_as_mainfile(filepath=str(out/'quality_slice.blend'))
    bpy.ops.render.render(write_still=True)
    print('QUALITY SLICE BLOCKOUT: '+str(out))


if __name__=='__main__': build_blender()
