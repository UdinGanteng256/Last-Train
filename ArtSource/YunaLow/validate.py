from pathlib import Path
from collections import Counter
import json
import bpy
from mathutils import Vector

source=Path.cwd()/'Assets/_Game/Art/YunaLow/YunaLow.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(source))
scene=bpy.context.scene
rig=next(o for o in scene.objects if o.type=='ARMATURE')
mesh=next(o for o in scene.objects if o.type=='MESH')
mesh.data.calc_loop_triangles()
deform={i for i,g in enumerate(mesh.vertex_groups) if g.name in rig.data.bones}
results={
    'polygons':len(mesh.data.polygons),
    'quads':sum(len(p.vertices)==4 for p in mesh.data.polygons),
    'triangles':len(mesh.data.loop_triangles),
    'blend_shapes':list(mesh.data.shape_keys.key_blocks.keys()),
    'deform_bones':len([b for b in rig.data.bones if b.use_deform]),
    'unweighted_vertices':sum(not any(g.group in deform for g in v.groups) for v in mesh.data.vertices),
    'max_influences':max(sum(g.group in deform for g in v.groups) for v in mesh.data.vertices),
    'walk_floor':[],
}
assert rig.data.bones['PhoneGrip'].parent.name=='Right_Hand'
assert results['triangles']==13272 and results['quads']==5934
assert set(results['blend_shapes'])=={'Basis','Relief','Blink'}
assert results['unweighted_vertices']==0 and results['max_influences']<=4
a=next(a for a in bpy.data.actions if 'Walk' in a.name)
rig.animation_data.action=a
print('walk range',a.frame_range[:])
for frame in (round(a.frame_range[0]),*range(6,25,6),round(a.frame_range[1])):
    scene.frame_set(frame)
    obj=mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
    lo=min((obj.matrix_world @ v.co).z for v in obj.data.vertices)
    results['walk_floor'].append([frame,round(lo,5)])
(Path.cwd()/'ArtSource/YunaLow/round-trip.json').write_text(json.dumps(results,indent=2)+'\n')
print(results)
