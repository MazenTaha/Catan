"""Original native riding horse: anatomical sculpt, strand cards and material detail.

Shares the project's tack tools, never alters the browser horse or imports game assets.
"""
import math
from pathlib import Path
import bpy
import bmesh
import numpy as np
from mathutils import Vector
from common import MeshBuilder, srgb, rng, smooth, tube
import horse

P=horse.P
MID={s:('Forearm' if s[0]=='F' else 'Gaskin')+s for s in ['FL','FR','HL','HR']}


def loft(b,sections,sides=32,steps=5,mat=0,color=(1,1,1)):
    """Measured section surfaces; unlike additive metaballs these keep their authored girth."""
    sections=[np.array(s,dtype=float) for s in sections]
    samples=[]
    for i in range(len(sections)-1):
        a,b0,c,d=sections[max(0,i-1)],sections[i],sections[i+1],sections[min(len(sections)-1,i+2)]
        for j in range(steps):
            t=j/steps
            samples.append((2*b0+(-a+c)*t+(2*a-5*b0+4*c-d)*t*t+(-a+3*b0-3*c+d)*t*t*t)*.5)
    samples.append(sections[-1]);rows=[]
    for i,s in enumerate(samples):
        center=Vector(s[:3]);tangent=Vector(samples[min(i+1,len(samples)-1)][:3])-Vector(samples[max(0,i-1)][:3])
        tangent.normalize();u=Vector((1,0,0));v=tangent.cross(u).normalized()
        row=[]
        for j in range(sides):
            angle=j*math.tau/sides
            p=P(*(center+u*(math.cos(angle)*max(.002,s[3]))+v*(math.sin(angle)*max(.002,s[4]))))
            row.append(b.vert(p,color=color,uv=(i/(len(samples)-1),j/sides)))
        rows.append(row)
    for a,c in zip(rows,rows[1:]):
        for j in range(sides):b.face([a[j],a[(j+1)%sides],c[(j+1)%sides],c[j]],mat=mat)
    b.face(rows[0][::-1],mat=mat);b.face(rows[-1],mat=mat)


def sculpt_body():
    b=MeshBuilder()
    loft(b,[(0,-.65,1.20,.025,.06),(0,-.56,1.22,.16,.22),(0,-.43,1.23,.24,.28),
        (0,-.20,1.20,.275,.285),(0,.06,1.17,.28,.29),(0,.28,1.20,.255,.265),
        (0,.49,1.26,.26,.26),(0,.65,1.29,.19,.18),(0,.755,1.30,.018,.035)])
    # Deep shoulder and sloping neck, with a distinct fine throatlatch below the poll.
    loft(b,[(0,-.43,1.29,.17,.245),(0,-.55,1.43,.165,.23),(0,-.67,1.59,.135,.19),
        (0,-.79,1.75,.105,.145),(0,-.91,1.84,.075,.09)])
    loft(b,[(0,-.90,1.85,.055,.07),(0,-.98,1.81,.100,.105),(0,-1.055,1.72,.092,.10),
        (0,-1.165,1.565,.068,.082),(0,-1.27,1.435,.085,.073),(0,-1.31,1.405,.072,.047)])
    # Jowls and shoulder muscles are small connected forms, never an inflated barrel.
    loft(b,[(0,-.91,1.72,.04,.04),(0,-.98,1.67,.095,.11),(0,-1.045,1.62,.07,.07)])
    for sign in [-1,1]:
        x=sign*.17
        loft(b,[(x,-.34,1.43,.055,.07),(x,-.48,1.21,.085,.10),(x,-.38,1.00,.062,.075),
            (x,-.44,.83,.056,.058),(x,-.505,.58,.042,.043),(x,-.505,.52,.035,.034),
            (x,-.505,.33,.023,.024),(x,-.505,.19,.038,.039),(x,-.53,.11,.027,.03),
            (x,-.55,.06,.029,.032)],sides=24)
        x=sign*.16
        loft(b,[(x,.48,1.41,.07,.08),(x,.49,1.20,.12,.16),(x,.30,.90,.073,.08),
            (x,.48,.73,.061,.055),(x,.65,.52,.04,.045),(x,.635,.44,.027,.028),
            (x,.61,.20,.035,.038),(x,.59,.11,.028,.03),(x,.57,.06,.028,.031)],sides=24)
    ob=b.build('NativeBayBody')
    bm=bmesh.new();bm.from_mesh(ob.data);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(ob.data);bm.free()
    # Voxel union joins anatomical surfaces without the volume inflation of metaball fields.
    bpy.context.view_layer.objects.active=ob;ob.select_set(True)
    mod=ob.modifiers.new('AnatomicalUnion','REMESH');mod.mode='VOXEL';mod.voxel_size=.0065*horse.S;mod.use_smooth_shade=True
    bpy.ops.object.modifier_apply(modifier=mod.name)
    mod=ob.modifiers.new('SurfaceRelax','SMOOTH');mod.factor=.45;mod.iterations=4
    bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.calc_loop_triangles()
    mod=ob.modifiers.new('SurfaceBudget','DECIMATE');mod.ratio=min(1,46000/max(1,len(ob.data.loop_triangles)))
    bpy.ops.object.modifier_apply(modifier=mod.name)
    # A narrow wither ridge and shallow shoulder definition hold up under grazing light.
    for vert in ob.data.vertices:
        p=vert.co/horse.S
        if p.z>1.38 and -.57<p.y<.12:
            vert.co.z+=.045*horse.S*math.exp(-((p.y+.34)/.15)**2-(p.x/.12)**2)*smooth(1.38,1.48,p.z)
    for face in ob.data.polygons:face.use_smooth=True
    for layer in list(ob.data.uv_layers):ob.data.uv_layers.remove(layer)
    # The paint step must create the shader's Color layer, not a second Color.001 layer.
    for layer in list(ob.data.color_attributes):ob.data.color_attributes.remove(layer)
    # Joining uses layer names: share UVMap with the tack/cards so hair is on exported UV0.
    uv=ob.data.uv_layers.new(name='UVMap')
    for face in ob.data.polygons:
        for li in face.loop_indices:
            p=ob.data.vertices[ob.data.loops[li].vertex_index].co/horse.S
            if p.z<.95 and abs(p.y)>.27:
                cx=math.copysign(.17 if p.y<0 else .16,p.x)
                cy=-.468 if p.y<0 else .62
                u=math.atan2(p.x-cx,p.y-cy)/math.tau+.5;v=p.z*1.8
            elif p.y<-.78 and p.z>1.3:
                u=-p.y*2;v=math.atan2(p.x,p.z-1.61)/math.tau+.5
            else:u=-p.y*.85;v=math.atan2(p.x,p.z-1.13)/math.tau+.5
            uv.data[li].uv=(u,v)
    return ob


def coat_color(point):
    p=point/horse.S
    from mathutils import noise
    bay=Vector(srgb('#795139'));dark=Vector(srgb('#272320'))
    flank=.94+.035*noise.noise(p*3.3+Vector((4,7,1)))+.012*noise.noise(p*31)
    black=max(1-smooth(.30,.67,p.z),1-smooth(.08,.22,(p-Vector((0,-1.29,1.45))).length))
    c=bay*flank*(1-black)+dark*black
    # Narrow, uneven star/blaze; pink skin is confined to the soft muzzle.
    width=.009+.005*math.sin((p.z-1.5)*9)
    if p.y<-.99 and 1.54<p.z<1.85 and abs(p.x)<width:c=Vector(srgb('#c4bba5'))
    return tuple(c)


def articulate(arm):
    bpy.context.view_layer.objects.active=arm
    bpy.ops.object.mode_set(mode='EDIT')
    for suffix,midname in MID.items():
        front=suffix[0]=='F';sign=1 if suffix[1]=='L' else -1
        elbow=P(sign*(.17 if front else .16),-.38 if front else .30,.98 if front else .90)
        upper=arm.data.edit_bones['Upper'+suffix];cannon=arm.data.edit_bones['Cannon'+suffix]
        pastern=arm.data.edit_bones['Pastern'+suffix]
        upper.head=P(sign*(.17 if front else .16),-.50 if front else .49,1.14 if front else 1.17)
        cannon.head=P(sign*(.17 if front else .16),-.505 if front else .65,.56 if front else .52)
        cannon.tail=P(sign*(.17 if front else .16),-.505 if front else .61,.18)
        pastern.head=cannon.tail.copy();pastern.tail=P(sign*(.17 if front else .16),-.55 if front else .57,.02)
        joint=arm.data.edit_bones.new(midname);joint.head=elbow;joint.tail=cannon.head.copy();joint.parent=upper
        upper.tail=elbow;cannon.parent=joint
    bpy.ops.object.mode_set(mode='OBJECT')


def weights(p):
    x,y,z=p/horse.S
    if z<1.08 and abs(y)>.27 and abs(x)>.07:
        suffix=('F' if y<0 else 'H')+('L' if x>=0 else 'R')
        body=smooth(.88,1.13,z);top=smooth(.87,1.02,z);knee=smooth(.49,.62,z);fetlock=smooth(.12,.22,z)
        return {'Body':body,'Upper'+suffix:(1-body)*top,MID[suffix]:(1-body)*(1-top)*knee,
                'Cannon'+suffix:(1-body)*(1-top)*(1-knee)*fetlock,'Pastern'+suffix:(1-body)*(1-top)*(1-knee)*(1-fetlock)}
    neck=smooth(-.45,-.92,y);head=smooth(-.86,-1.04,y)
    return {'Body':1-neck,'Neck':neck*(1-head),'Head':neck*head}


def solve_leg(arm,suffix,target):
    names=['Upper'+suffix,MID[suffix],'Cannon'+suffix]
    body=arm.pose.bones['Body'].matrix @ arm.data.bones['Body'].matrix_local.inverted()
    points=[body @ arm.data.bones[n].head_local for n in names]
    points.append(body @ arm.data.bones[names[-1]].tail_local)
    root=points[0].copy();lengths=[arm.data.bones[n].length for n in names];target=Vector(target)
    if (target-root).length>sum(lengths)*.998:target=root+(target-root).normalized()*sum(lengths)*.998
    for _ in range(28):
        points[-1]=target.copy()
        for i in range(2,-1,-1):points[i]=points[i+1]+(points[i]-points[i+1]).normalized()*lengths[i]
        points[0]=root.copy()
        for i in range(3):points[i+1]=points[i]+(points[i+1]-points[i]).normalized()*lengths[i]
        if (points[-1]-target).length<.00005:break
    return names,points


def build_parts(surf):
    """Rounded riding tack and small facial forms, authored for this horse's actual surface."""
    parts={name:MeshBuilder() for name in ['Body','Head','Neck','Tail2']}
    body,head=parts['Body'],parts['Head']
    leather=srgb('#3f2d22');edge=srgb('#765943');iron=srgb('#a49a82')
    # Compact pad follows the back; there are no billboard emblems or dangling triangles.
    ys=[-.23+i*.60/28 for i in range(29)]
    horse.patch(body,surf,ys,[-88+j*176/32 for j in range(33)],lambda y,th:.012,(.42,.42,.42),horse.M_BLANKET,rim=-.002)
    for y in [-.23,.37]:
        points=[]
        for th in [-88+j*176/32 for j in range(33)]:
            p,n=surf.hit(P(0,y,1.17),horse.barrel_dir(th))
            if p is not None:points.append(p+n*.018*horse.S)
        tube(body,points,[.003*horse.S]*len(points),6,lambda t,s:edge,mat=horse.M_TACK)
    # A low dished seat, with rounded pommel/cantle instead of two pointed horns.
    def saddle_offset(y,th):
        return .031+.035*math.exp(-((y+.16)/.055)**2)+.045*math.exp(-((y-.21)/.065)**2)
    horse.patch(body,surf,[-.20+i*.45/28 for i in range(29)],[-49+j*98/28 for j in range(29)],saddle_offset,leather,horse.M_TACK,rim=.014)
    for y in [-.19,.24]:
        points=[]
        for th in [-47+j*94/28 for j in range(29)]:
            p,n=surf.hit(P(0,y,1.17),horse.barrel_dir(th))
            if p is not None:points.append(p+n*(saddle_offset(y,th)+.003)*horse.S)
        tube(body,points,[.005*horse.S]*len(points),8,lambda t,s:edge,mat=horse.M_TACK)
    for sign in [-1,1]:
        # A rounded leather flap follows the barrel instead of hanging as a square plank.
        rows=[];boundary=[]
        for j in range(48):
            a=j*math.tau/48
            boundary.append((.015+.15*math.cos(a),61+25*math.sin(a)))
        for i in range(1,9):
            t=i/8;row=[]
            for y,th in boundary:
                y=.015+(y-.015)*t;th=sign*(61+(th-61)*t)
                p,n=surf.hit(P(0,y,1.17),horse.barrel_dir(th))
                row.append(body.vert(p+n*.027*horse.S,color=leather))
            rows.append(row)
        body.face(rows[0][::-1],mat=horse.M_TACK)
        for a,c in zip(rows,rows[1:]):
            for j in range(48):body.face([a[j],a[(j+1)%48],c[(j+1)%48],c[j]],mat=horse.M_TACK)
        edge_points=[body.verts[i]+P(sign*.002,0,0) for i in rows[-1]]
        tube(body,edge_points+[edge_points[0]],[.0025*horse.S]*49,6,lambda t,s:edge,mat=horse.M_TACK)
    horse.band(body,surf,lambda t:P(0,-.14+.045*t,1.17),Vector((0,1,0)),list(range(65,296,5)),.045,.017,leather)
    for sign in [-1,1]:
        p,n=surf.hit(P(0,.01,1.17),horse.barrel_dir(sign*69))
        top=p+n*.034*horse.S;bottom=P(sign*.40,-.04,.98)
        # Flat stirrup leather, wide face visible from the side.
        mid=top.lerp(bottom,.5)+P(sign*.018,0,0)
        ribbon=parts['Body']
        for a,c in zip([top,mid],[mid,bottom]):
            off=P(0,.011,0);ribbon.poly([a-off,a+off,c+off,c-off],colors=leather,mat=horse.M_TACK)
        ring=[bottom+P(0,.065*math.cos(a),-.052-.052*math.sin(a)) for a in [j*math.tau/28 for j in range(29)]]
        tube(body,ring,[.006*horse.S]*len(ring),8,lambda t,s:iron,mat=6)
        tube(body,[bottom+P(0,-.062,-.104),bottom+P(0,.062,-.104)],[.01*horse.S]*2,8,lambda t,s:iron,mat=6)
    # Hooves have a sloped wall and coronet; lower-leg black points come from the coat.
    for suffix in MID:
        sign=1 if suffix[1]=='L' else -1;front=suffix[0]=='F'
        x=sign*(.17 if front else .16);y=-.55 if front else .57
        b=parts.setdefault('Pastern'+suffix,MeshBuilder())
        rows=[]
        for z,rx,ry,back in [(0,.052,.065,0),(.017,.053,.065,.002),(.070,.041,.049,.012),(.09,.037,.044,.015)]:
            rows.append([b.vert(P(x+math.cos(j*math.tau/28)*rx,y+back+math.sin(j*math.tau/28)*ry,z),color=srgb('#322c25')) for j in range(28)])
        b.face(rows[0][::-1],mat=5);b.face(rows[-1],mat=5)
        for a,c in zip(rows,rows[1:]):
            for j in range(28):b.face([a[j],a[(j+1)%28],c[(j+1)%28],c[j]],mat=5)
    # Small cupped ears, oval eyes, muscular eyelids and recessed nostrils.
    for sign in [-1,1]:
        ear=MeshBuilder()
        loft(ear,[(sign*.057,-.93,1.875,.025,.025),(sign*.071,-.948,1.94,.026,.021),
            (sign*.083,-.97,2.01,.015,.012),(sign*.086,-.978,2.035,.002,.003)],sides=16,steps=3)
        head.merge(ear)
        p,n=surf.hit(P(0,-1.035,1.73),Vector((sign,-.18,.05)).normalized(),.4*horse.S)
        if p is not None:
            tube(head,[p-n*.007*horse.S,p+n*.005*horse.S,p+n*.011*horse.S],[.012*horse.S,.019*horse.S,.006*horse.S],20,lambda t,s:srgb('#171814'),mat=4,cap=True)
            u=Vector((0,1,0));v=n.cross(u).normalized()
            points=[p+n*.004*horse.S+(u*math.cos(a)*.024+v*math.sin(a)*.016)*horse.S for a in [j*math.tau/32 for j in range(33)]]
            tube(head,points,[.0025*horse.S]*len(points),6,lambda t,s:srgb('#433526'),mat=horse.M_COAT)
        p,n=surf.hit(P(0,-1.282,1.445),Vector((sign,-.65,.1)).normalized(),.3*horse.S)
        if p is not None:
            tube(head,[p-n*.005*horse.S,p+n*.001*horse.S],[.016*horse.S,.021*horse.S],18,lambda t,s:srgb('#191c19'),mat=horse.M_TACK,cap=True)
    head_axis=Vector((0,-.34,-.42)).normalized()
    along=lambda t:P(0,-.94-.34*t,1.85-.42*t)
    for pos,angles in [(.10,list(range(-85,86,5))),(.91,list(range(-180,181,5)))]:
        horse.band(head,surf,lambda t:along(pos+.035*t),head_axis,angles,.018,.006,leather)
    # Cheek straps are narrow leather strips conformed to the face, not thick rods.
    for sign in [-1,1]:
        rows=[]
        for i in range(22):
            t=i/21;p,n=surf.hit(along(.10+.82*t),Vector((sign,0,0)),.4*horse.S)
            if p is not None:
                p+=n*.007*horse.S;off=head_axis*.009*horse.S
                rows.append([head.vert(p-off,color=leather),head.vert(p+off,color=leather)])
        for a,c in zip(rows,rows[1:]):head.face([a[0],c[0],c[1],a[1]],mat=horse.M_TACK)
        center=P(sign*.092,-1.29,1.40)
        ring=[center+P(0,.025*math.cos(a),.025*math.sin(a)) for a in [j*math.tau/24 for j in range(25)]]
        tube(head,ring,[.0035*horse.S]*len(ring),7,lambda t,s:iron,mat=6)
    return parts


def hair_cards(parts,surf):
    # Remove the previous solid hair locks; retain ears, fitted tack and the original hooves.
    for b in parts.values():
        keep=[i for i,m in enumerate(b.mat) if m!=horse.M_HAIR]
        for field in ['faces','colors','uvs','mat','smooth']:setattr(b,field,[getattr(b,field)[i] for i in keep])
        used=sorted({v for face in b.faces for v in face});remap={v:i for i,v in enumerate(used)}
        for field in ['verts','vcol','vuv','phase','normals']:setattr(b,field,[getattr(b,field)[i] for i in used])
        b.faces=[tuple(remap[v] for v in face) for face in b.faces]
    r=rng(1807)
    def card(b,pts,width,across):
        rows=[]
        for i,p in enumerate(pts):
            t=i/(len(pts)-1);w=width*(1-.80*t*t)
            rows.append([b.vert(p+across*sign*w*.5,color=(.012,.009,.006),uv=(t,j)) for j,sign in enumerate([-1,1])])
        for a,c in zip(rows,rows[1:]):b.face([a[0],c[0],c[1],a[1]],mat=horse.M_HAIR)
    poll=P(0,-.91,1.90);withers=P(0,-.38,1.49)
    for i in range(360):
        t=r.random();root=poll.lerp(withers,t)
        hit,n=surf.hit(root-P(0,0,.12),Vector((0,.3,1)).normalized(),.4*horse.S)
        if hit is not None:root=hit+n*.004
        root+=P(r.uniform(-.024,.012),r.uniform(-.012,.012),r.uniform(0,.018))
        length=r.uniform(.24,.38)
        pts=[root+P(-.11*math.sin(u*math.pi*.8)-.11*u,.045*u,.045*math.sin(u*math.pi)-length*u*u) for u in [0,.12,.28,.45,.65,.84,1]]
        card(parts.setdefault('Neck',MeshBuilder()),pts,r.uniform(.017,.032),Vector((0,1,.4)).normalized())
    for i in range(65):
        root=P(r.uniform(-.05,.05),-.95,1.90);length=r.uniform(.10,.19)
        card(parts['Head'],[root+P(.025*math.sin(u*math.pi),-u*length,-u*length*.7) for u in [0,.2,.4,.6,.8,1]],.018,Vector((1,0,0)))
    for i in range(420):
        a=r.random()*math.tau;radius=r.uniform(.012,.055)
        root=P(math.cos(a)*radius,.745+math.sin(a)*radius,1.32-r.random()*.08)
        drop=r.uniform(.74,.94);side=Vector((math.cos(a),math.sin(a),0))
        flare=r.uniform(.055,.13)
        pts=[root+P(math.cos(a)*flare*math.sin(u*math.pi*.85),.19*math.sin(u*math.pi*.65)+math.sin(a)*flare*math.sin(u*math.pi),-drop*u) for u in [0,.12,.28,.45,.65,.84,1]]
        card(parts.setdefault('Tail2',MeshBuilder()),pts,r.uniform(.018,.037),side)


def material_regions(ob):
    colors=ob.data.color_attributes.active_color
    for face in ob.data.polygons:
        center=sum((ob.data.vertices[i].co for i in face.vertices),Vector())/len(face.vertices)/horse.S
        if face.material_index==horse.M_TACK:
            c=colors.data[face.loop_start].color
            if center.z<.115:face.material_index=5
            elif center.y<-.90 and 1.69<center.z<1.83 and max(c[:3])<.04:face.material_index=4
            elif min(c[:3])>.1 and max(c[:3])-min(c[:3])<.035:face.material_index=6
        if face.material_index not in [horse.M_HAIR]:
            for li in face.loop_indices:
                p=ob.data.vertices[ob.data.loops[li].vertex_index].co/horse.S
                ob.data.uv_layers.active.data[li].uv=(p.y*2,p.z*2)


def textures(out):
    out=Path(out);n=1024;r=np.random.default_rng(519)
    y,x=np.mgrid[0:n,0:n].astype(np.float32);x/=n;y/=n
    grain=np.zeros((n,n),np.float32)
    for i in range(240):
        row=r.random();phase=r.random()*math.tau
        distance=np.abs(y-row+.0006*np.sin(x*math.tau*3+phase));distance=np.minimum(distance,1-distance)
        grain+=np.exp(-(distance/.0008)**2)*(.4+.6*np.sin(x*math.tau*r.integers(25,65)+phase)**8)
    height=grain*.025+r.random((n,n),dtype=np.float32)*.018
    dx=(np.roll(height,-1,1)-np.roll(height,1,1))*.10;dy=(np.roll(height,-1,0)-np.roll(height,1,0))*.10
    normal=np.stack((-dx,-dy,np.ones_like(dx)),axis=-1);normal/=np.linalg.norm(normal,axis=-1,keepdims=True)
    def save(name,rgb,alpha=None):
        rgba=np.concatenate((rgb,np.ones((n,n,1),np.float32) if alpha is None else alpha[:,:,None]),axis=-1)
        im=bpy.data.images.new(name,width=n,height=n,alpha=True,float_buffer=False);im.colorspace_settings.name='Non-Color'
        im.pixels.foreach_set(rgba.astype(np.float32).ravel());im.filepath_raw=str(out/(name+'.png'));im.file_format='PNG';im.save()
    save('HorseCoatNormal',normal*.5+.5)
    rough=np.clip(.64+height*.2,.60,.72);save('HorseCoatRoughness',np.repeat(rough[:,:,None],3,axis=-1))
    # A dense strand cluster survives minification; isolated subpixel fibres vanished in game.
    coverage=np.zeros((n,n),np.float32)
    for row,width in [(.23,.13),(.53,.12),(.80,.10)]:
        path=row+.008*np.sin(x*math.tau*2+row*15)
        fibre=np.exp(-((y-path)/width)**2)
        tip=np.clip((r.uniform(.76,1)-x)*30,0,1)
        coverage=np.maximum(coverage,fibre*tip)
    shade=.65+.28*np.sin(y*31+1)**2
    save('HorseHairCoverage',np.repeat(shade[:,:,None],3,axis=-1),coverage)


def bind_blender_materials(mats):
    coat=mats[0];nt=coat.node_tree;bsdf=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images['HorseCoatNormal']
    normal=nt.nodes.new('ShaderNodeNormalMap');nt.links.new(tex.outputs['Color'],normal.inputs['Color']);nt.links.new(normal.outputs['Normal'],bsdf.inputs['Normal'])
    rough=nt.nodes.new('ShaderNodeTexImage');rough.image=bpy.data.images['HorseCoatRoughness'];nt.links.new(rough.outputs['Color'],bsdf.inputs['Roughness'])
    hair=mats[1];nt=hair.node_tree;bsdf=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    tex=nt.nodes.new('ShaderNodeTexImage');tex.image=bpy.data.images['HorseHairCoverage'];nt.links.new(tex.outputs['Alpha'],bsdf.inputs['Alpha'])
    hair.surface_render_method='DITHERED'
    for name in ['HorseCoatNormal','HorseCoatRoughness','HorseHairCoverage']:
        bpy.data.images[name].filepath='//'+name+'.png'
