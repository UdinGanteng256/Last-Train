"""Blender 5.2. Run in background with --factory-startup. Rebuild from untouched modular GLB and Tripo motion."""
from pathlib import Path
from math import sin,cos,pi,atan2,radians
import bpy, numpy as np, bmesh
from mathutils import Vector,Matrix,Quaternion
base=Path(__file__).resolve().parent
dest=base.parents[1]/'Assets/_Game/Art/YunaModular'
dest.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.fps=24
bpy.ops.import_scene.fbx(filepath=str(base/'TripoWalk.fbx'))
src=next(o for o in scene.objects if o.type=='ARMATURE')
motion=[]
for frame in range(1,29):
    scene.frame_set(frame)
    motion.append({b.name:src.matrix_world@b.head for b in src.pose.bones})
for o in list(scene.objects): bpy.data.objects.remove(o,do_unlink=True)
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
bpy.ops.import_scene.gltf(filepath=str(base/'Yuna_Modular_FINAL.glb'))
parts=sorted(list(scene.objects),key=lambda o:o.name)
assert len(parts)==11
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active=parts[0]
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
# Preserve head resolution. Combine four independently unwrapped clothing maps in padded quadrants.
def canvas(n): return np.ones((n,n,4),np.float32)
def tile(i,size):
    img=next(n.image for n in parts[i].active_material.node_tree.nodes if n.type=='TEX_IMAGE')
    img.scale(size,size)
    data=np.empty(size*size*4,np.float32)
    img.pixels.foreach_get(data)
    return data.reshape(size,size,4)
maps=[tile(3,2048),canvas(2048),canvas(1024)]
for i,(x,y) in enumerate([(0,0),(1024,0),(0,1024),(1024,1024)]):
    maps[1][y:y+1024,x:x+1024]=np.pad(tile([4,5,6,8][i],1008),((8,8),(8,8),(0,0)),mode='edge')
# Object-space height and wrapped angle drive a thigh band, calf sheen and fine woven thread.
y,x=np.mgrid[:1024,:1024]
h=(y-8)/1008*1.1
sheen=np.cos((x-512)/1008*2*pi)**8
thread=1.1*np.sin(2*pi*x/4)*np.sin(2*pi*y/5)
shade=10*sheen+thread+4*np.cos((h-.35)*14)
for k,c in enumerate([65,59,74]):
    maps[2][:,:,k]=np.where(h>.737,[244,208,200][k],np.where(h>.687,[36,32,46][k]+3*sheen+thread+np.where((abs(h-.693)<.0018)|(abs(h-.731)<.0018),16,0),c+shade))/255
for j,c in enumerate([(244,208,200),(30,29,44),(215,218,238)]):
    maps[2][880:1000,40+j*180:170+j*180,:3]=np.array(c)/255
mats=[]
for label,pix in zip(['Portrait','Wardrobe','Hosiery'],maps):
    im=bpy.data.images.new(label,width=len(pix),height=len(pix),alpha=False)
    im.pixels.foreach_set(pix.ravel()); im.update()
    im.filepath_raw=str(dest/(label+'.png'));im.file_format='PNG';im.save();im.pack()
    mat=bpy.data.materials.new(label);mat.use_nodes=True
    node=mat.node_tree.nodes.new('ShaderNodeTexImage');node.image=im
    mat.node_tree.links.new(node.outputs[0],mat.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
    mats.append(mat)
def ramp(x,a,b):
    f=max(0,min(1,(x-a)/(b-a)))
    return f*f*(3-2*f)
def skin(o,v,weights):
    s=sum(w for n,w in weights if w>.009)
    for name,w in weights:
        if w>.009:
            g=o.vertex_groups.get(name) or o.vertex_groups.new(name=name)
            g.add([v.index],w/s,'REPLACE')
for i,o in enumerate(parts):
    bpy.context.view_layer.objects.active=o
    bm=bmesh.new();bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.000005)
    # Preserve separation where several garment layers share the same coordinates.
    bmesh.ops.split_edges(bm,edges=[e for e in bm.edges if len(e.link_faces)>2])
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(o.data);bm.free()
    ratio=[1,1,1,.81,.48,.239,.22,.06,.34,.34,.115][i]
    if ratio<1:
        mod=o.modifiers.new('Selective reduction','DECIMATE');mod.ratio=ratio
        bpy.ops.object.modifier_apply(modifier=mod.name)
    mesh=o.data
    mesh.materials.clear();mesh.materials.append(mats[0 if i==3 else 1 if i in (4,5,6,8,9) else 2])
    uv=mesh.uv_layers.active or mesh.uv_layers.new()
    uv.name='UVMap'
    for p in mesh.polygons:
        p.use_smooth=True
        for corner,li in enumerate(p.loop_indices):
            loop=uv.data[li]
            if i==2:
                x,y,z=mesh.vertices[mesh.loops[li].vertex_index].co
                center=(.108 if x>0 else -.12)*min(1,max(.65,1.45-z))
                loop.uv=((8+1008*(.5+atan2(x-center,.045-y)/(2*pi)))/1024,(8+1008*z/1.1)/1024)
            elif i in (4,5,6,8,9):
                j={4:0,5:1,6:2,8:3,9:3}[i]
                u,v=loop.uv
                loop.uv=((8+1008*u+1024*(j%2))/2048,(8+1008*v+1024*(j//2))/2048)
            elif i!=3:
                loop.uv=((100+180*({7:1,10:2}.get(i,0))+(-8,8,0)[corner])/1024,.92+(-.01,-.01,.01)[corner])
        a,b,c=[uv.data[l].uv.copy() for l in p.loop_indices]
        if abs((b-a).cross(c-a))<1e-12:
            for l,off in zip(p.loop_indices,[(0,0),(.0001,0),(0,.0001)]):
                uv.data[l].uv=a+Vector(off)
    for v in mesh.vertices:
        # Lift the overlapping inner fold at the centre of the front waistband.
        if i==6 and (v.co-Vector((-.001239,-.053808,1.128672))).length<.0001:
            v.co.z+=.0017
        x,y,z=v.co; a=abs(x);s='Left_' if x>0 else 'Right_'
        if i<2: w=[(s+'Hand',1)]
        if i==2:
            k=ramp(z,.41,.57);hip=ramp(z,.865,1.0);foot=1-ramp(z,.17,.25)
            w=[(s+'LowerLeg',1-k-foot),(s+'UpperLeg',k-hip),('Hips',hip),(s+'Foot',foot)]
        if i in (3,10): w=[('Head',1)]
        if i==4:
            t=ramp(y,.112,.175)*(1-ramp(z,1.47,1.62))
            w=[('Head',1-t),('Tail',t)]
        if i==5:
            arm=ramp(a,.103,.198)*ramp(z,1.25,1.34);elbow=ramp(a,.296,.384);wrist=ramp(a,.487,.535)
            chest=ramp(z,1.08,1.29)
            w=[('Hips',(1-arm)*(1-chest)),('Chest',(1-arm)*chest),(s+'UpperArm',arm*(1-elbow)),(s+'LowerArm',arm*(elbow-wrist)),(s+'Hand',arm*wrist)]
        if i in (6,7):
            t=(1-ramp(z,.825,.981))*.86
            left=ramp(x,-.055,.055)
            w=[('Hips',1-t),('Left_UpperLeg',t*left),('Right_UpperLeg',t*(1-left))]
        if i in (8,9): w=[(('Right_' if i==8 else 'Left_')+'Foot',1)]
        skin(o,v,w)
    print(o.name,len(mesh.polygons))
bpy.ops.object.select_all(action='SELECT')
bpy.context.view_layer.objects.active=parts[3]
bpy.ops.object.join()
body=bpy.context.object;body.name='YunaModularMesh'
bpy.ops.object.material_slot_remove_unused()
print('mesh',len(body.data.vertices),len(body.data.polygons),[m.name for m in body.data.materials])
bpy.ops.object.select_all(action='DESELECT')
arm=bpy.data.armatures.new('YunaRig')
rig=bpy.data.objects.new('YunaRig',arm);scene.collection.objects.link(rig)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
def bone(n,h,t,parent=None):
    b=arm.edit_bones.new(n);b.head=h;b.tail=t
    if parent:b.parent=arm.edit_bones[parent]
bone('Hips',(0,.04,.938),(0,.04,1.06))
bone('Chest',(0,.04,1.06),(0,.04,1.432),'Hips')
bone('Head',(0,.04,1.432),(0,.04,1.66),'Chest')
bone('Tail',(0,.166,1.606),(0,.224,1.26),'Head')
for side,d in [('Left_',1),('Right_',-1)]:
    hip=(d*.073,.043,.938);knee=(d*.101,.028,.495);foot=(d*.118,.056,.176)
    bone(side+'UpperLeg',hip,knee,'Hips');bone(side+'LowerLeg',knee,foot,side+'UpperLeg')
    bone(side+'Foot',foot,(d*.118,-.103,.027),side+'LowerLeg')
    shoulder=(d*.142,.05,1.356);elbow=(d*.341,.058,1.35);wrist=(d*.528,.061,1.35)
    bone(side+'UpperArm',shoulder,elbow,'Chest');bone(side+'LowerArm',elbow,wrist,side+'UpperArm')
    bone(side+'Hand',wrist,(d*.648,.061,1.35),side+'LowerArm')
bone('PhoneGrip',(-.602,.062,1.323),(-.602,.062,1.37),'Right_Hand')
bpy.ops.object.mode_set(mode='OBJECT')
body.parent=rig;body.modifiers.new('Skin','ARMATURE').object=rig
rig.animation_data_create()
def point(name,direction):
    b=rig.pose.bones[name];rest=b.bone
    parent=b.parent.matrix.to_3x3()@rest.parent.matrix_local.to_3x3().inverted() if b.parent else Matrix.Identity(3)
    basis=parent@rest.matrix_local.to_3x3()
    b.rotation_quaternion=Vector((0,1,0)).rotation_difference(basis.inverted()@Vector(direction).normalized())
    bpy.context.view_layer.update()
def delta(n1,n2):
    v=sample[n2]-sample[n1]
    return Vector((v.y,-v.x,v.z)).normalized()
def mix(a,b,f):return Vector(a).lerp(Vector(b),f)
def pitch(n,ang):
    b=rig.pose.bones[n]
    b.rotation_quaternion=Quaternion(b.bone.matrix_local.to_quaternion().inverted()@Vector((1,0,0)),radians(ang))
actions=[]
for action,count in [('Idle',73),('Walk',29),('Inspect',49)]:
    act=bpy.data.actions.new('Yuna_'+action);actions.append(act);act.use_fake_user=True;rig.animation_data.action=act
    floors=[]
    for f in range(1,count+1,1 if action=='Walk' else 4):
        scene.frame_set(f)
        for b in rig.pose.bones:b.matrix_basis=Matrix.Identity(4)
        sample=motion[(f-1)%28];t=(f-1)/(count-1)*2*pi
        walk=action=='Walk';reach=ramp(f,1,20) if action=='Inspect' else 0
        pitch('Chest',.8*sin(t)+2*reach)
        pitch('Head',1.1*sin(t-.3)+11*reach)
        pitch('Tail',(-3 if walk else -1.1)*sin(t-.55)-6*reach)
        bpy.context.view_layer.update()
        for s,d in [('Left_',1),('Right_',-1)]:
            upper=Vector((d*.19,0,-1));lower=Vector((d*.16,-.12,-1))
            if walk:
                upper.y=delta(s+'UpperArm',s+'LowerArm').y*.84
                lower.y=delta(s+'LowerArm',s+'Hand').y*.80-.08
                thigh=delta(s+'UpperLeg',s+'LowerLeg');shin=delta(s+'LowerLeg',s+'Foot')
                thigh.x=d*.052;shin.x=d*.043
                point(s+'UpperLeg',thigh);point(s+'LowerLeg',shin)
                toe=delta(s+'Foot',s+'Toes')
                a=atan2(-toe.z,-toe.y)-.99
                point(s+'Foot',(0,-cos(.753+.68*a),-sin(.753+.68*a)))
            if d<0:
                upper=mix(upper,(-.19,-.47,-.86),reach)
                lower=mix(lower,(.49,-.70,.52),reach)
            point(s+'UpperArm',upper);point(s+'LowerArm',lower)
            if d<0 and reach:point(s+'Hand',mix(lower,(.53,-.26,.81),reach))
        if walk:
            dg=bpy.context.evaluated_depsgraph_get()
            obj=body.evaluated_get(dg)
            floor=min(c[2] for c in obj.bound_box)
            hip=rig.pose.bones['Hips']
            hip.location=hip.bone.matrix_local.to_quaternion().inverted()@Vector(((sample['Hips'].y+.012)*1.2,0,-floor))
            floors.append(round(floor,3))
        for b in rig.pose.bones:
            if b.name!='PhoneGrip':b.keyframe_insert('rotation_quaternion',frame=f)
        rig.pose.bones['Hips'].keyframe_insert('location',frame=f)
    print(action,floors)
rig.animation_data.action=actions[0];scene.frame_set(1);bpy.context.view_layer.update()
body.select_set(True)
bpy.ops.wm.save_as_mainfile(filepath=str(base/'YunaModular.blend'),compress=True)
bpy.ops.export_scene.fbx(filepath=str(dest/'YunaModular.fbx'),use_selection=True,object_types={'ARMATURE','MESH'},add_leaf_bones=False,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.18,mesh_smooth_type='FACE',path_mode='STRIP')
