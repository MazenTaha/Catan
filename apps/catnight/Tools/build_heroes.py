"""Rebuild the owner's knight/horse concepts as native skinned FBX assets and baked loops.

Run with Blender -b -P this_file. Only SourceArt/Heroes is written; browser assets stay intact.
Original parametric meshes from assets/blender are the source, not downloaded character packs.
"""
from pathlib import Path
import sys, math, json, hashlib
import bpy
from mathutils import Vector, Matrix

REPO = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(REPO / 'assets/blender'))
import common, knight, horse, native_horse_art

OUT = REPO / 'apps/catnight/SourceArt/Heroes'
OUT.mkdir(parents=True, exist_ok=True)
FPS = 60
REPORT = {'schema': 1, 'units': 'metres in Blender; centimetres in Unreal', 'source': 'Original parametric meshes and owner-supplied concept sheets', 'models': {}}


def key(ob, frame):
    for bone in ob.pose.bones:
        bone.keyframe_insert('location', frame=frame, group=bone.name)
        bone.keyframe_insert('rotation_quaternion', frame=frame, group=bone.name)
        bone.keyframe_insert('scale', frame=frame, group=bone.name)


def reset(arm):
    for p in arm.pose.bones:
        p.rotation_mode = 'QUATERNION'
        p.matrix_basis = Matrix.Identity(4)


def pose_segment(arm, name, head, tail):
    """World-space bone placement; children are solved in parent order, without Euler flips."""
    p = arm.pose.bones[name]
    p.matrix = Matrix.LocRotScale(Vector(head), Vector((0, 1, 0)).rotation_difference(Vector(tail)-Vector(head)), Vector((1, 1, 1)))
    bpy.context.view_layer.update()


def chain(a, target, l1, l2, pole):
    a, target, pole = Vector(a), Vector(target), Vector(pole)
    delta = target-a
    d = max(.001, min(delta.length, l1+l2-.0001))
    n = delta.normalized()
    bend = (pole-a)-n*(pole-a).dot(n)
    bend.normalize()
    along = (l1*l1-l2*l2+d*d)/(2*d)
    joint = a+n*along+bend*math.sqrt(max(0, l1*l1-along*along))
    return joint, a+n*d


def limb(arm, upper, lower, end, target, pole):
    a = arm.pose.bones[upper].head.copy()
    knee, ankle = chain(a, target, arm.data.bones[upper].length, arm.data.bones[lower].length, pole)
    pose_segment(arm, upper, a, knee)
    pose_segment(arm, lower, knee, ankle)
    return ankle


def select(arm, meshes=True):
    bpy.ops.object.select_all(action='DESELECT')
    arm.select_set(True)
    if meshes:
        for child in arm.children:
            if child.type == 'MESH': child.select_set(True)
    bpy.context.view_layer.objects.active = arm


def fbx(arm, name, anim=False):
    select(arm, not anim)
    bpy.ops.export_scene.fbx(filepath=str(OUT / (name+'.fbx')), use_selection=True,
        object_types={'ARMATURE','MESH'} if not anim else {'ARMATURE'}, add_leaf_bones=False,
        axis_forward='-Y', axis_up='Z', apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
        bake_anim=anim, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_step=1, bake_anim_simplify_factor=0, path_mode='AUTO', mesh_smooth_type='FACE',
        colors_type='LINEAR')  # Unreal's skeletal FBX importer stores colour bytes without sRGB decoding.


def normalize_weights(mesh, arm):
    for v in mesh.data.vertices:
        groups = [(g.group, g.weight) for g in v.groups if mesh.vertex_groups[g.group].name in arm.data.bones and g.weight > .00001]
        groups = sorted(groups, key=lambda g: -g[1])[:4]
        total = sum(w for _,w in groups)
        if not total: raise RuntimeError(f'Unweighted vertex: {mesh.name}/{v.index}')
        for g in list(v.groups): mesh.vertex_groups[g.group].remove([v.index])
        for index, w in groups: mesh.vertex_groups[index].add([v.index], w/total, 'REPLACE')


def join(arm, objs, name):
    bpy.ops.object.select_all(action='DESELECT')
    for ob in objs: ob.select_set(True)
    bpy.context.view_layer.objects.active=objs[0]
    bpy.ops.object.join()
    mesh=objs[0]; mesh.name=name
    mesh.parent=arm
    for mod in list(mesh.modifiers): mesh.modifiers.remove(mod)
    mesh.modifiers.new('Skin','ARMATURE').object=arm
    normalize_weights(mesh, arm)
    mesh.data.validate()
    mesh.data.calc_loop_triangles()
    return mesh


def socket_bones(arm, points):
    select(arm,False); bpy.ops.object.mode_set(mode='EDIT')
    for name,(pos,parent) in points.items():
        bone=arm.data.edit_bones.new(name); bone.head=pos; bone.tail=Vector(pos)+Vector((0,0,.025)); bone.parent=arm.data.edit_bones[parent]
    bpy.ops.object.mode_set(mode='OBJECT')


def native_knight():
    common.new_scene('NativeKnight')
    mats=[common.material('Steel', rough=.37, metal=.72), common.material('Dark',rough=.85),
          common.material('Cloth',rough=.96,double=True),common.material('Owner',rough=.94,double=True),common.material('Skin',rough=.65)]
    parts=knight.body_pieces()
    # Art-pack armet: peaked crown, narrow eye opening, projecting visor and riveted cheek plates.
    b=common.MeshBuilder()
    knight.shell(b,[knight.ring(1.55,.092,.10,.10),knight.ring(1.61,.115,.125,.115),
        knight.ring(1.72,.13,.13,.12),knight.ring(1.80,.09,.08,.09),knight.ring(1.87,.012,.015,.025)],sides=12,cap_top=True)
    knight.shell(b,[knight.ring(1.57,.075,.13,.08,keel=.02),knight.ring(1.64,.12,.17,.105,keel=.025),
        knight.ring(1.685,.13,.16,.11,keel=.02)],sides=12,arc=(-95,95),edge_dark=.12)
    knight.shell(b,[knight.ring(1.69,.123,.153,.11),knight.ring(1.705,.13,.155,.11)],mat=knight.M_DARK,color=knight.SLIT,sides=12,arc=(-85,85))
    def visor_surface(x,z):
        rings=[(1.57,.075,.13,.02),(1.64,.12,.17,.025),(1.685,.13,.16,.02)]
        lo,hi=(rings[0],rings[1]) if z<=1.64 else (rings[1],rings[2])
        t=(z-lo[0])/(hi[0]-lo[0]); rx=lo[1]+(hi[1]-lo[1])*t; ry=lo[2]+(hi[2]-lo[2])*t; keel=lo[3]+(hi[3]-lo[3])*t
        c=math.sqrt(max(0,1-(x/rx)**2))
        return Vector((x,-ry*c-keel*c**12-.002,z))
    for side in (-1,1):
        for z in (1.60,1.625,1.65):
            p=visor_surface(side*.055,z)
            common.tube(b,[p,p+Vector((0,-.004,0))],[.005,.005],8,lambda t,s:knight.BRASS,cap=True)
        for j in range(4):
            p=visor_surface(side*(.025+j*.021),1.64)
            common.tube(b,[p,p+Vector((0,-.001,0))],[.003,.003],6,lambda t,s:knight.SLIT,mat=knight.M_DARK,cap=True)
        p=Vector((side*.127,0,1.70))
        common.tube(b,[p,p+Vector((side*.006,0,0))],[.015,.015],12,lambda t,s:knight.BRASS,cap=True)
    common.tube(b,[Vector((0,-.015,1.87)),Vector((0,-.08,1.80)),Vector((0,-.133,1.72))],[.004,.004,.004],6,lambda t,s:knight.STEEL_DK,cap=True)
    parts.append((b,lambda p:{'Head':1}))
    # Art-pack articulated fingers and brass knuckles, rather than rounded mitts.
    for side,sign in [('L',1),('R',-1)]:
        hand=common.MeshBuilder()
        for j in range(4):
            x=sign*(.232+j*.014)
            common.tube(hand,[Vector((x,-.045,.84)),Vector((x,-.052,.785)),Vector((x,-.022,.758))],
                [.009,.01,.007],6,lambda t,s:knight.STEEL,cap=True)
        parts.append((hand,lambda p,side=side:{'Hand'+side:1}))
    body=knight.make('KnightNative',parts,mats)
    arm=knight.build_armature()
    # Retire the back cape completely, including its deformation chain.
    select(arm,False); bpy.ops.object.mode_set(mode='EDIT')
    for bone in list(arm.data.edit_bones):
        if bone.name.startswith('Cape'):arm.data.edit_bones.remove(bone)
    sheath=arm.data.edit_bones.new('Scabbard')
    sheath.head=(.215,.07,.9);sheath.tail=(.245,.26,.3);sheath.parent=arm.data.edit_bones['Hips']
    bpy.ops.object.mode_set(mode='OBJECT')
    # Keep the hanging sheath clear of knees and ground in crouch, instead of a rigid hip pole.
    adjacency=[[] for _ in body.data.vertices]
    for edge in body.data.edges:
        a,b=edge.vertices;adjacency[a].append(b);adjacency[b].append(a)
    unseen=set(range(len(adjacency)))
    while unseen:
        todo=[unseen.pop()];component=[]
        while todo:
            i=todo.pop();component.append(i)
            for j in adjacency[i]:
                if j in unseen:unseen.remove(j);todo.append(j)
        points=[body.data.vertices[i].co for i in component]
        if min(v.x for v in points)>.17 and max(v.z for v in points)<.98:
            center=sum(points,Vector())/len(points)
            a=Vector((.215,.07,.9));d=Vector((.03,.19,-.6))
            if (center-(a+d*max(0,min(1,(center-a).dot(d)/d.length_squared)))).length<.10:
                group=body.vertex_groups.get('Scabbard') or body.vertex_groups.new(name='Scabbard')
                for i in component:
                    for g in list(body.data.vertices[i].groups):body.vertex_groups[g.group].remove([i])
                    group.add([i],1,'REPLACE')
    socket_bones(arm,{'GripL':((.253,-.008,.836),'HandL'),'GripR':((-.253,-.008,.836),'HandR'),'Forward':((0,-.5,1),'Hips')})
    mesh=join(arm,[body],'KnightNative')
    # Warm worn steel and olive cloth follow the owner's turnaround, retaining brass edging.
    col=mesh.data.color_attributes.active_color
    for poly in mesh.data.polygons:
        name=mesh.data.materials[poly.material_index].name
        for li in poly.loop_indices:
            c=col.data[li].color; rgb=list(c[:3])
            if name.startswith('Steel') and rgb[2]>rgb[0]*1.04:
                lum=sum(rgb)/3; rgb=[lum*1.02,lum*.98,lum*.90]
            elif name.startswith('Cloth'): rgb=[rgb[0]*.32,rgb[1]*.39,rgb[2]*.17]
            elif name.startswith('Owner'): rgb=[rgb[0]*.45,rgb[1]*.035,rgb[2]*.055]
            col.data[li].color=(*rgb,1)
    return arm,mesh


def native_horse():
    common.new_scene('NativeHorse')
    native_horse_art.textures(OUT)
    mats=[common.material('Coat',rough=.64),common.material('Hair',rough=.52,double=True),common.material('Tack',rough=.62,double=True),common.material('Owner_Blanket',rough=.95,double=True),
          common.material('Eye',rough=.12),common.material('Hoof',rough=.38),common.material('Metal',rough=.3,metal=.75)]
    native_horse_art.bind_blender_materials(mats)
    body=native_horse_art.sculpt_body()
    horse.paint_body(body); body.data.materials.append(mats[0])
    parts=native_horse_art.build_parts(horse.Surface(body))
    native_horse_art.hair_cards(parts,horse.Surface(body))
    arm=horse.build_armature()
    native_horse_art.articulate(arm)
    # Deterministic four-segment leg skinning, including forearms and gaskins.
    horse.assign(body,native_horse_art.weights)
    objs=[body]
    for name,b in parts.items():
        if name=='Reins': continue  # runtime hand-to-bit straps; no duplicate resting loop
        ob=b.build('Horse_'+name,mats)
        native_horse_art.material_regions(ob)
        horse.assign(ob,lambda p,name=name:{name:1})
        objs.append(ob)
    mesh=join(arm,objs,'HorseNative')
    seat=max(v.co.z for v in mesh.data.vertices if abs(v.co.x)<.05 and abs(v.co.y)<.05)+.025
    socket_bones(arm,{'Seat':((0,0,seat),'Body'),'BitL':(horse.P(.092,-1.29,1.4),'Head'),'BitR':(horse.P(-.092,-1.29,1.4),'Head'),'Forward':((0,-.5,1),'Body')})
    col=mesh.data.color_attributes.active_color
    for poly in mesh.data.polygons:
        name=mesh.data.materials[poly.material_index].name
        for li in poly.loop_indices:
            c=col.data[li].color; rgb=list(c[:3]); v=mesh.data.vertices[mesh.data.loops[li].vertex_index].co
            if name.startswith('Coat'):
                rgb=list(native_horse_art.coat_color(v))
            elif name.startswith('Owner'): rgb=[rgb[0]*.45,rgb[1]*.035,rgb[2]*.055]
            col.data[li].color=(*rgb,1)
    return arm,mesh


def foot_path(t,stride,lift,duty):
    t=t%1
    if t<duty: return stride*(.5-t/duty),0
    s=(t-duty)/(1-duty)
    return -stride*.5+stride*s,lift*math.sin(math.pi*s)


def knight_pose(arm,t,mode):
    from mathutils import Quaternion
    reset(arm)
    crouch=mode.startswith('Crouch'); riding=mode.startswith('Ride')
    moving=mode in ('Walk','Run','CrouchWalk','RideWalk','RideGallop')
    run=mode=='Run'; cycle=math.tau*t
    stride=.48 if crouch else .98 if run else .72 if moving else 0
    duty=.68 if crouch else .32 if run else .58
    targets={}
    for side,sign,phase in [('L',1,0),('R',-1,.5)]:
        f,h=foot_path(t+phase,stride,.065 if crouch else .28 if run else .12,duty) if moving else (0,0)
        targets[side]=Vector((sign*.11,-f,.09+h))
    if riding: drop=0  # The native saddle constraint uses the reference hips anchor.
    elif crouch: drop=-.28+.006*math.sin(2*cycle)
    elif moving:
        # The pelvis rises over a planted leg and lowers only as that leg reaches forward/back.
        # A permanent 10-24 cm hip drop made every stride look like a squat.
        heights=[.09+.805]
        for side in ('L','R'):
            p=targets[side]; heights.append(p.z+math.sqrt(max(.01,.805**2-p.y**2)))
        drop=min(heights)-.9
    else: drop=.002*math.sin(cycle)
    hips=arm.pose.bones['Hips']
    hips.matrix=Matrix.Translation((0,0,drop)) @ arm.data.bones['Hips'].matrix_local
    bpy.context.view_layer.update()  # Child world poses must see this frame's hips, not the previous key.
    sheath_head=Vector((.215,.07,.9+drop))
    sheath_direction=Vector((.32,.24,-.49)) if riding else Vector((.03,.52,-.35)) if crouch else Vector((.03,.27,-.57)) if run else Vector((.03,.19,-.6))
    pose_segment(arm,'Scabbard',sheath_head,sheath_head+sheath_direction.normalized()*Vector((.03,.19,-.6)).length)
    lean=.20 if crouch else .12 if run else .025 if moving else 0
    arm.pose.bones['Spine'].rotation_quaternion=Quaternion((1,0,0),lean)
    bpy.context.view_layer.update()
    for side,sign,phase in [('L',1,0),('R',-1,.5)]:
        target=Vector((sign*.43,-.04,.315)) if riding else targets[side]
        pole=(sign*.75,-.30,.55) if riding else (sign*.11,-1,.50)
        ankle=limb(arm,'Thigh'+side,'Shin'+side,'Foot'+side,target,pole)
        pose_segment(arm,'Foot'+side,ankle,ankle+Vector((0,-.19,-.06)))
        swing=math.cos(cycle+phase*math.tau) if moving else 0
        if riding: target=Vector((sign*.17,-.43,1.08)); elbow=(sign*.55,.02,1.1)
        elif crouch: target=Vector((sign*.24,-.26+.055*swing,.71)); elbow=(sign*.36,.04,.88)
        elif run: target=Vector((sign*.24,-.16+.24*swing,.99+drop*.5)); elbow=(sign*.35,.15,1.04+drop*.5)
        else: target=Vector((sign*.25,.02+.16*swing,.85+drop)); elbow=(sign*.28,.05,1.08+drop)
        wrist=limb(arm,'Arm'+side,'ForeArm'+side,'Hand'+side,target,elbow)
        hand_direction=Vector((0,-.10,-.025)) if riding else (wrist-arm.pose.bones['ForeArm'+side].head).normalized()*.12
        pose_segment(arm,'Hand'+side,wrist,wrist+hand_direction)


def horse_pose(arm,t,mode):
    from mathutils import Quaternion
    reset(arm); moving=mode!='Idle'; gallop=mode=='Gallop'
    cycle=t*math.tau
    offsets={'FL':0,'HR':.25,'FR':.5,'HL':.75} if not gallop else {'HL':0,'HR':.12,'FL':.48,'FR':.60}
    targets={}; drop=.003*math.sin(cycle)
    for suffix,offset in offsets.items():
        front=suffix[0]=='F'; sign=1 if suffix[1]=='L' else -1
        f,h=foot_path(t+offset,.90 if gallop else .84,.30 if gallop else .16,.26 if gallop else .58) if moving else (0,0)
        rest=arm.data.bones['Pastern'+suffix].head_local
        target=rest+Vector((0,-f,h));targets[suffix]=target
        if moving:
            bone=arm.data.bones['Upper'+suffix]
            reach=(bone.length+arm.data.bones[native_horse_art.MID[suffix]].length+arm.data.bones['Cannon'+suffix].length)*.996
            horizontal=(Vector((bone.head_local.x,bone.head_local.y,0))-Vector((target.x,target.y,0))).length
            drop=min(drop,target.z+math.sqrt(max(.01,reach**2-horizontal**2))-bone.head_local.z)
    arm.pose.bones['Body'].location.z=drop
    bpy.context.view_layer.update()
    for suffix in offsets:
        x,y,z=targets[suffix]; front=suffix[0]=='F'
        names,points=native_horse_art.solve_leg(arm,suffix,(x,y,z))
        for i,name in enumerate(names):pose_segment(arm,name,points[i],points[i+1])
        ankle=points[-1]
        u=((t+offsets[suffix])%1-(.26 if gallop else .58))/(1-(.26 if gallop else .58))
        roll=.40*math.sin(math.pi*u) if moving and u>0 else 0
        tip=Quaternion((1,0,0),roll) @ Vector((0,-.035,-.16*horse.S))
        pose_segment(arm,'Pastern'+suffix,ankle,ankle+tip)
    for name,axis,angle in [('Neck',(1,0,0),.025*math.sin(cycle)),('Head',(1,0,0),.035*math.sin(cycle+.3)),('Tail',(0,1,0),.06*math.sin(cycle)),('Tail2',(0,1,0),.09*math.sin(cycle-.7))]:
        arm.pose.bones[name].rotation_quaternion=Quaternion(axis,angle)


def build(family,make,pose,clips):
    arm,mesh=make(); sc=bpy.context.scene; sc.render.fps=FPS; sc.unit_settings.system='METRIC'; sc.unit_settings.scale_length=1
    if family=='Horse':
        assert len(mesh.data.uv_layers)==1,'Body, tack and hair must share exported UV0'
        hair_uv=[tuple(mesh.data.uv_layers[0].data[li].uv) for p in mesh.data.polygons if mesh.data.materials[p.material_index].name.startswith('Hair') for li in p.loop_indices]
        assert max(u for u,v in hair_uv)-min(u for u,v in hair_uv)>.9 and max(v for u,v in hair_uv)-min(v for u,v in hair_uv)>.9,'Hair coverage needs varying strand UVs'
    reset(arm); arm.animation_data_clear()
    common.bake_ao([mesh],strength=.28,distance=.12 if family=='Knight' else .20,samples=16)
    fbx(arm,family)
    info={'triangles':len(mesh.data.loop_triangles),'vertices':len(mesh.data.vertices),'bones':len(arm.data.bones),'materials':len(mesh.data.materials),'clips':{},'anchors':{b.name:[round(float(v),5) for v in b.head_local] for b in arm.data.bones if b.name in ('Hips','Seat','BitL','BitR','GripL','GripR')}}
    for mode,duration in clips.items():
        n=round(duration*FPS); sc.frame_start=1; sc.frame_end=n+1
        action=bpy.data.actions.new(family+'_'+mode); action.use_fake_user=True; arm.animation_data_create(); arm.animation_data.action=action
        stance_error=0
        first_pose=None
        for frame in range(1,n+2):
            sc.frame_set(frame); pose(arm,(frame-1)/n,mode); key(arm,frame)
            if first_pose is None:first_pose={b.name:b.matrix.copy() for b in arm.pose.bones}
            if family=='Knight' and mode in ('Walk','Run','CrouchWalk'):
                duty=.32 if mode=='Run' else .68 if mode=='CrouchWalk' else .58
                for side,offset in [('L',0),('R',.5)]:
                    if ((frame-1)/n+offset)%1 < duty:
                        stance_error=max(stance_error,abs(arm.pose.bones['Foot'+side].head.z-.09))
            if family=='Horse' and mode!='Idle':
                offsets={'FL':0,'HR':.25,'FR':.5,'HL':.75} if mode=='Walk' else {'HL':0,'HR':.12,'FL':.48,'FR':.60}
                for side,offset in offsets.items():
                    if ((frame-1)/n+offset)%1 < (.58 if mode=='Walk' else .26):
                        stance_error=max(stance_error,abs(arm.pose.bones['Pastern'+side].head.z-.18*horse.S))
        for bone in arm.pose.bones:
            first=first_pose[bone.name];last=bone.matrix
            distance=(first.translation-last.translation).length
            angle=2*math.acos(min(1,abs(first.to_quaternion().dot(last.to_quaternion()))))
            if distance>.0001 or angle>.003:raise RuntimeError(f'{family}/{mode}/{bone.name} open loop: {distance}m {angle}rad')
        if stance_error>.025: raise RuntimeError(f'{family}/{mode} stance foot error {stance_error}')
        # Every clip closes exactly; all skinned bone channels are baked, no DCC constraints required.
        sc.frame_set(1); fbx(arm,family+'_'+mode,True)
        info['clips'][mode]={'seconds':n/FPS,'frames':n+1,'max_stance_ankle_error_m':round(stance_error,6)}
    select(arm); bpy.ops.wm.save_as_mainfile(filepath=str(OUT/(family+'.blend')))
    REPORT['models'][family]=info
    print('HERO BUILD',family,json.dumps(info))


build('Knight',native_knight,knight_pose,{'Idle':2,'Walk':.75,'Run':.52,'CrouchIdle':2,'CrouchWalk':1,'RideIdle':2,'RideWalk':1,'RideGallop':.6})
build('Horse',native_horse,horse_pose,{'Idle':2,'Walk':1,'Gallop':.6})
for sheet in ('00-knight.png','17-animals.png','19-customization.png'):
    path=REPO/'assets/concepts/references'/sheet
    REPORT.setdefault('references',[]).append({'file':str(path.relative_to(REPO)).replace('\\','/'),'sha256':hashlib.sha256(path.read_bytes()).hexdigest()})
(OUT/'manifest.json').write_text(json.dumps(REPORT,indent=2)+'\n',encoding='utf-8')
print('HERO BUILD COMPLETE')
