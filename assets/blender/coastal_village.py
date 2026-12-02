"""Original coastal focal assets, using the owner's cottage/tree/shore references.

Generated output is separate from manually authored sources. Metres, Z up, front -Y.
"""
from pathlib import Path
import sys, math, json
import bpy, bmesh
from mathutils import Matrix, Vector

sys.path.insert(0,str(Path(__file__).resolve().parent))
from common import new_scene, srgb
from props import Kit,T,cube,cyl,ico,lathe,mats,M_WOOD,M_STONE,M_LEAF,M_CLOTH,M_OWNER,M_GLOW
from concept_kit import house,furniture,beam,box
import sheep

OUT=Path(__file__).resolve().parents[2]/'apps/catnight/SourceArt/Coast'
C=srgb


def cottage(materials):
    root=house('CoastalCottage',materials,8,7,3.6,6.6,owner=(1,1,1))
    # The room has an open door; it is physical geometry, never a sealed proxy box.
    door=list(root.children)[0];door.rotation_euler.z=math.radians(-110)
    parts=[root,door]
    for name,kind,w,d,h,p in [
        ('CoastBed','bed',1.45,2.1,1.1,(-2.55,1.5,.28)),
        ('CoastTable','table',1.5,1.1,.8,(2.3,.8,.28)),
        ('CoastChair','chair',.55,.55,1.05,(2.3,-.3,.28)),
        ('CoastShelf','shelf',1.5,.45,1.75,(0,2.9,.28))]:
        ob=furniture(name,materials,kind,w,d,h);ob.location=p;parts.append(ob)
    room=Kit(481,ao=.13)
    # Interior structure and belongings share the same warm timber and painted material family.
    for x in [-3.8,0,3.8]:
        beam(room,(x,-3.25,3.45),(x,3.25,3.45),.18,.22)
    for x in [-3.78,3.78]:
        for y in [-2.8,0,2.8]:beam(room,(x,y,.28),(x,y,3.45),.16,.16)
    beam(room,(-3.8,3.28,2.35),(3.8,3.28,2.35),.15,.18)
    box(room,(0,.3,.28),(2.65,3.6,.004),C('#953f32'),M_CLOTH,0)
    for x in [-1.22,1.22]:box(room,(x,.3,.284),(.06,3.4,.002),C('#c7ac71'),M_CLOTH,0)
    for y in [-1.37,1.97]:box(room,(0,y,.284),(2.5,.06,.002),C('#c7ac71'),M_CLOTH,0)
    for row in range(3):
        for j in range(7):
            box(room,(-.54+j*.16,2.82,.38+row*.583),(.12,.23,.24+(j%3)*.035),
                C(['#7d3931','#405c63','#85743f','#4d6943'][j%4]),M_CLOTH,.008)
    for p in [(2.68,.9,1.08),(-.45,2.84,2.12)]:
        room.add(lathe([(.12,0),(.16,.06),(.14,.22),(.07,.3),(.08,.32)],16,False,True),T(p),C('#b7784d'),M_STONE)
    box(room,(2.05,.65,1.085),(.45,.32,.035),C('#d7c5a0'),M_STONE,.03)
    room.add(ico(1,2,(.22,.13,.09),.08,9),T((2.05,.65,1.15)),C('#bd873d'),M_STONE)
    room.add(cyl(.035,.03,.2,10),T((2.48,.38,1.09)),C('#eed5a1'),M_CLOTH)
    room.add(ico(.035,1,(.6,.6,1.6)),T((2.48,.38,1.31)),C('#f6c36f'),M_GLOW)
    parts.append(room.build('CoastRoomDetails',materials))
    # Remove the old bracket pennant; ownership is communicated by the actual game UI.
    bm=bmesh.new();bm.from_mesh(root.data)
    gone=[v for v in bm.verts if v.co.x < -4.12 and v.co.z < 3.2]
    bmesh.ops.delete(bm,geom=gone,context='VERTS');bm.to_mesh(root.data);bm.free()
    for face in root.data.polygons:
        if face.material_index==M_CLOTH:face.material_index=M_OWNER
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action='DESELECT')
    for ob in parts: ob.select_set(True)
    bpy.context.view_layer.objects.active=root;bpy.ops.object.join()
    return root


def tree(name,materials,pink=False):
    k=Kit(917 if pink else 304,ao=.10,ao_h=1.4)
    def limb(points,radii):
        # Tapered, offset rings give the trunk and branches a continuous organic silhouette.
        bm=bmesh.new();rings=[];sides=12
        for j,(p,r) in enumerate(zip(points,radii)):
            rings.append([bm.verts.new(Vector(p)+Vector((math.cos(i*math.tau/sides),math.sin(i*math.tau/sides),0))*r*(1+.10*math.sin(i*3.1+j))) for i in range(sides)])
        for a,b in zip(rings,rings[1:]):
            for i in range(sides): bm.faces.new((a[i],a[(i+1)%sides],b[(i+1)%sides],b[i]))
        bm.faces.new(tuple(reversed(rings[0])));bm.faces.new(rings[-1]);bm.normal_update()
        k.add(bm,color=C('#805a35'),mat=M_WOOD,flat=False,jit=.03)
    height=8 if pink else 13
    trunk=[(0,0,0),(.3,-.1,1.5),(.1,.15,3),(-.5,.35,4.6),(-.3,.3,6.7),(.2,.4,height*.8)]
    limb(trunk,[.85,.65,.53,.45,.28,.09] if not pink else [.43,.35,.29,.23,.15,.05])
    for i in range(9):
        a=i*math.tau/9
        limb([(0,0,.3),(math.cos(a)*1.1,math.sin(a)*1.1,.2),(math.cos(a)*2,math.sin(a)*2,0)], [.32,.20,.015])
    for i in range(10 if pink else 16):
        a=i*2.39996;reach=(3.2 if pink else 5.0)*k.r.uniform(.6,1.15)
        start=Vector(trunk[2+i%3])
        # Staggered low boughs and a high central crown avoid the flat umbrella silhouette.
        top=height*(.43+.42*((i*7)%16)/15)
        end=Vector((math.cos(a)*reach,math.sin(a)*reach,top))
        middle=start.lerp(end,.55)+Vector((0,0,.5))
        limb([start,middle,end],[.23 if pink else .39,.18,.035])
        for j in range(5):
            p=end+Vector((k.r.uniform(-1.1,1.1),k.r.uniform(-1.1,1.1),k.r.uniform(-.6,1.1)))
            limb([middle,middle.lerp(p,.6)+Vector((0,0,.35)),p],[.12,.07,.012])
            radius=k.r.uniform(.95,1.6)*( .8 if pink else 1)
            color=C('#b66f86') if pink else C(['#536b30','#6c8135','#7c8c3d','#9c9b42'][i%4])
            k.add(ico(radius*.82,2,(1.15,.95,k.r.uniform(.75,1.15)),.3,i+j),T(p),color,M_LEAF,flat=True,jit=.055)
            # Individual folded leaves break the canopy's ball-like edge.
            for leaf in range(100):
                aa=k.r.random()*math.tau;z=k.r.uniform(-1,1);rr=math.sqrt(1-z*z)*radius
                normal=Vector((math.cos(aa)*rr,math.sin(aa)*rr,z*radius))
                centre=p+normal
                normal.normalize()
                u=normal.cross(Vector((0,0,1))).normalized()*k.r.uniform(.18,.31)
                v=normal.cross(u).normalized()*.14
                tint=C('#df9faf') if pink else C('#8d9c4c') if leaf%3 else C('#b4aa52')
                k.b.poly([centre-u,centre-v,centre+u+normal*.06],tint,mat=M_LEAF,smooth=False)
                k.b.poly([centre-u,centre+u+normal*.06,centre+v],tint,mat=M_LEAF,smooth=False)
    return k.build(name,materials)


def prop(name,materials):
    k=Kit(715,ao=.15)
    if name=='StoneWall':
        for row in range(3):
            for col in range(5):
                box(k,(-1+(col+.5)*.4+(row%2)*.05,0,row*.25),(.39,.42,.24),C('#a5a28f'),M_STONE,.055)
        box(k,(0,0,.75),(2.1,.50,.12),C('#c0b7a0'),M_STONE,.055)
    elif name=='SlateOutcrop':
        for i in range(6):
            k.add(ico(1,1,(k.r.uniform(1,2),k.r.uniform(.7,1.3),k.r.uniform(1.3,2.7)),.16,i),
                  T((k.r.uniform(-1.3,1.3),k.r.uniform(-.6,.6),1.2)),C('#7d8b91') if i%2 else C('#a4aa9d'),M_STONE)
    else:
        bm=bmesh.new();rings=[]
        outline=[(math.cos(i*math.tau/7)*k.r.uniform(.23,.30),math.sin(i*math.tau/7)*k.r.uniform(.18,.24)) for i in range(7)]
        for z in [0,.035]:rings.append([bm.verts.new((x,y,z)) for x,y in outline])
        bm.faces.new(tuple(reversed(rings[0])));bm.faces.new(rings[1])
        for i in range(7):bm.faces.new((rings[0][i],rings[0][(i+1)%7],rings[1][(i+1)%7],rings[1][i]))
        bm.normal_update();bmesh.ops.bevel(bm,geom=list(bm.edges),offset=.012,segments=1,affect='EDGES')
        k.add(bm,color=C('#b7aa8f'),mat=M_STONE,jit=.04)
    return k.build(name,materials)


def main():
    OUT.mkdir(parents=True,exist_ok=True);new_scene('Coastal village original models');materials=mats()
    objects=[cottage(materials),tree('HearthOak',materials),tree('BlossomTree',materials,True)]
    objects += [prop(n,materials) for n in ['StoneWall','SlateOutcrop','PavingStone']]
    fleece=sheep.build()
    flock=sheep.build_far(fleece)
    for part in fleece.children_recursive:bpy.data.objects.remove(part,do_unlink=True)
    bpy.data.objects.remove(fleece,do_unlink=True)
    flock.name='CoastSheep'
    for part in flock.children_recursive:part.name=part.name.removesuffix('Far')
    objects.append(flock)
    manifest={'units':'metres','front':'-Y in Blender, force front X on Unreal import','models':{},
              'references':['03-cottages','02-trees','07-rocks','12-harbours'],
              'editableGenerated':'coast-generated.blend','manualSource':'coast-authored.blend is never overwritten'}
    for ob in objects:
        bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
        for part in ob.children_recursive:part.select_set(True)
        bpy.ops.export_scene.fbx(filepath=str(OUT/(ob.name+'.fbx')),use_selection=True,object_types={'MESH'},
            axis_forward='-Y',axis_up='Z',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',
            bake_anim=False,path_mode='AUTO',mesh_smooth_type='FACE',colors_type='LINEAR')
        manifest['models'][ob.name]={'vertices':len(ob.data.vertices),'triangles':sum(len(p.vertices)-2 for p in ob.data.polygons)}
    bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'coast-generated.blend'))
    (OUT/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
    print('COAST BLENDER: '+str(manifest['models']))


if __name__=='__main__':main()
