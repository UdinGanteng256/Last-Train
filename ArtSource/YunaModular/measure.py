"""Verify the final FBX in Blender after export. Report standing and loop contact in metres."""
from pathlib import Path
import bpy, json
from mathutils import Vector
base=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
s=bpy.context.scene
s.render.fps=24
bpy.ops.import_scene.fbx(filepath=str(base.parents[1]/'Assets/_Game/Art/YunaModular/YunaModular.fbx'))
r=next(o for o in s.objects if o.type=='ARMATURE')
m=next(o for o in s.objects if o.type=='MESH')
out={}
for act in bpy.data.actions:
    r.animation_data.action=act
    positions=[];floor=[]
    for f in range(int(act.frame_range[0]),int(act.frame_range[1])+1):
        s.frame_set(f)
        ob=m.evaluated_get(bpy.context.evaluated_depsgraph_get())
        floor.append(round(min((ob.matrix_world@Vector(c)).z for c in ob.bound_box),6))
        positions.append([r.matrix_world@b.head for b in r.pose.bones])
    out[act.name]=dict(frames=len(floor),floor_range_m=[min(floor),max(floor)],max_joint_end_difference_m=round(max((a-b).length for a,b in zip(positions[0],positions[-1])),6))
print(out)
(base/'contacts.json').write_text(json.dumps(out,indent=2)+'\n')
