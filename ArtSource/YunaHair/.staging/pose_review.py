import json
from mathutils.bvhtree import BVHTree
from pathlib import Path
import sys
import bpy

sys.path.insert(0, str(Path(__file__).parent))
from shots import shot

scene = bpy.context.scene
rig = bpy.data.objects["YunaRig"]
body = bpy.data.objects["YunaLowMesh"]
hair = bpy.data.objects["YunaHairMesh"]
backing = bpy.data.objects["YunaForeheadBacking"]
keys = body.data.shape_keys.key_blocks
assert all(obj.parent == rig and obj.modifiers["Skin"].object == rig for obj in (body, hair, backing))
assert {a.name for a in bpy.data.actions} == {"Yuna_Idle", "Yuna_Walk", "Yuna_Inspect"}
assert [k.name for k in keys] == ["Basis", "Relief", "Blink"]
assert all(image.packed_file for image in bpy.data.images if image.source == "FILE" and image.users)
for vertex in hair.data.vertices:
    assert abs(sum(weight.weight for weight in vertex.groups) - 1.0) < 1e-6
basis = keys["Basis"]

# Probe the hair against the clothed body below the shoulder line. Head-to-cap contact is intentional.
def clearance():
    dg = bpy.context.evaluated_depsgraph_get()
    h_eval, b_eval = (obj.evaluated_get(dg) for obj in (hair, body))
    hm, bm = h_eval.to_mesh(), b_eval.to_mesh()
    try:
        h_points = [h_eval.matrix_world @ v.co for v in hm.vertices]
        b_points = [b_eval.matrix_world @ v.co for v in bm.vertices]
        hm.calc_loop_triangles()
        bm.calc_loop_triangles()
        h_low = [tuple(tri.vertices) for tri in hm.loop_triangles if max(h_points[i].z for i in tri.vertices) < 1.35]
        b_low = [tuple(tri.vertices) for tri in bm.loop_triangles if min(b_points[i].z for i in tri.vertices) < 1.35]
        h_bvh = BVHTree.FromPolygons(h_points, h_low, all_triangles=True)
        b_bvh = BVHTree.FromPolygons(b_points, b_low, all_triangles=True)
        return len(h_bvh.overlap(b_bvh))
    finally:
        h_eval.to_mesh_clear()
        b_eval.to_mesh_clear()

stats = {}
for clip, last in (("Idle",73),("Walk",29),("Inspect",49)):
    rig.animation_data.action = bpy.data.actions["Yuna_" + clip]
    samples = {}
    for frame in range(1, last+1):
        scene.frame_set(frame)
        samples[frame] = clearance()
    stats[clip] = {"frames":len(samples),"contact_frames":sum(n>0 for n in samples.values()), "max_triangle_pairs":max(samples.values())}

for name in ("Blink","Relief"):
    stats[name] = {"moving_vertices":sum((v.co - base.co).length>1e-6 for v,base in zip(keys[name].data,basis.data))}
    assert stats[name]["moving_vertices"] > 0

rig.data.pose_position = "REST"
for name, angle in (("Front",0), ("Profile",90), ("Back",180)):
    shot(name, angle, (0,.038,1.24), (440,660), 1.12)

rig.data.pose_position = "POSE"
rig.animation_data.action = bpy.data.actions["Yuna_Inspect"]
scene.frame_set(33)
shot("Inspect", -32, (0,.038,1.24), (440,660), 1.12)

rig.animation_data.action = bpy.data.actions["Yuna_Idle"]
scene.frame_set(1)
for value in (0.0,1.0):
    keys["Blink"].value = value
    bpy.context.view_layer.update()
    shot("Eyes-" + ("open" if value==0.0 else "closed"), 0, (0,-.025,1.533), (440,440), .33)
keys["Blink"].value = 0.0

body.hide_render = True
backing.hide_render = True
wire = hair.modifiers.new("Review wire", "WIREFRAME")
wire.use_replace = True
wire.thickness = .00065
shot("Wire", -145, (0,.09,1.28), (440,660), 1.05)

print("YUNA_CLIPS", json.dumps(stats))
