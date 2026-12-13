"""Build the rigged, eye-tracking low-poly Shinigami FBX and 2K atlas for Unity."""
from collections import Counter
import json
from math import pi
from pathlib import Path

import bpy
from mathutils import Matrix, Vector
import numpy as np

SOURCE = Path(__file__).resolve().parent
DEST = SOURCE.parents[1] / "Assets/_Game/Art/ShinigamiLow"
REVIEW = SOURCE / "Review"
HEIGHT = 1.90

DEST.mkdir(parents=True, exist_ok=True)
REVIEW.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 24

bpy.ops.import_scene.fbx(filepath=str(SOURCE / "TripoCandidate.fbx"), use_anim=False)
body = next(obj for obj in scene.objects if obj.type == "MESH")

# Align raw +X front to Blender -Y front (exports to +Z in Unity, matching YunaLow).
source_to_front = Matrix.Rotation(-pi / 2, 4, "Z") @ body.matrix_world
raw_pts = [source_to_front @ v.co for v in body.data.vertices]
floor_z = min(p.z for p in raw_pts)
top_z = max(p.z for p in raw_pts)
scale = HEIGHT / (top_z - floor_z)

body.parent = None
body.matrix_world = Matrix.Identity(4)
body.name = "ShinigamiLowMesh"

norm_pts = [Vector((p.x, p.y, (p.z - floor_z) / (top_z - floor_z))) for p in raw_pts]
world_pts = [Vector((p.x, p.y, p.z - floor_z)) * scale for p in raw_pts]
for v, wp in zip(body.data.vertices, world_pts):
    v.co = wp

# Preserve Tripo's clean 2K texture atlas untouched (smooth bone-to-socket shading);
# 3D recessed dark socket voids + glowing pinprick pupils provide artifact-free eye tracking.
mat = body.data.materials[0]
mat.name = "ShinigamiAtlas"
tex_node = next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE")
src_img = tex_node.image
w, h = src_img.size
pixels = np.empty(w * h * 4, dtype=np.float32)
src_img.pixels.foreach_get(pixels)
arr = pixels.reshape((h, w, 4))

uv_layer = body.data.uv_layers.active.data
left_socket_pts = []
right_socket_pts = []
for poly in body.data.polygons:
    c_norm = sum((norm_pts[vi] for vi in poly.vertices), Vector()) / len(poly.vertices)
    if not (0.865 < c_norm.z < 0.928 and c_norm.y < -0.005 and 0.007 < abs(c_norm.x) < 0.036):
        continue
    uvs = [uv_layer[li].uv for li in poly.loop_indices]
    avg_uv = sum(uvs, Vector((0, 0))) / len(uvs)
    ix = min(w - 1, max(0, int(avg_uv.x * w)))
    iy = min(h - 1, max(0, int(avg_uv.y * h)))
    r, g, b = float(arr[iy, ix, 0]), float(arr[iy, ix, 1]), float(arr[iy, ix, 2])
    lum = 0.299 * r + 0.587 * g + 0.114 * b
    if (r > 0.25 and r > b * 1.45) or lum < 0.34:
        c_world = sum((world_pts[vi] for vi in poly.vertices), Vector()) / len(poly.vertices)
        if c_norm.x > 0:
            left_socket_pts.append(c_world)
        else:
            right_socket_pts.append(c_world)

atlas_path = DEST / "ShinigamiAtlas.png"
src_img.filepath_raw = str(atlas_path)
src_img.file_format = "PNG"
src_img.save()
src_img.pack()
bsdf = mat.node_tree.nodes.get("Principled BSDF")
if bsdf:
    bsdf.inputs["Roughness"].default_value = 0.88
    bsdf.inputs["Metallic"].default_value = 0.0

def socket_center(pts, fallback):
    if not pts:
        return Vector(fallback)
    avg = sum(pts, Vector()) / len(pts)
    # Place pinprick pupil deep inside the recessed hollow eye socket.
    front_y = min(p.y for p in pts)
    return Vector((avg.x, front_y + 0.015, avg.z))

left_eye_pos = socket_center(left_socket_pts, (0.042, -0.048, 1.712))
right_eye_pos = socket_center(right_socket_pts, (-0.040, -0.048, 1.714))

# Build Generic Armature: Root -> Spine -> Head -> LeftEye / RightEye
arm = bpy.data.armatures.new("ShinigamiRig")
rig = bpy.data.objects.new("ShinigamiRig", arm)
scene.collection.objects.link(rig)
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")

def add_bone(name, head, tail, parent=None, deform=True):
    b = arm.edit_bones.new(name)
    b.head = Vector(head)
    b.tail = Vector(tail)
    b.use_deform = deform
    if parent:
        b.parent = arm.edit_bones[parent]
    return b

add_bone("Root", (0, 0, 0), (0, 0, 0.95), None, True)
add_bone("Spine", (0, 0, 0.95), (0, -0.005, 1.54), "Root", True)
add_bone("Head", (0, -0.008, 1.54), (0, -0.008, 1.88), "Spine", True)
add_bone("LeftEye", left_eye_pos, left_eye_pos + Vector((0, -0.04, 0)), "Head", False)
add_bone("RightEye", right_eye_pos, right_eye_pos + Vector((0, -0.04, 0)), "Head", False)
bpy.ops.object.mode_set(mode="OBJECT")

body.parent = rig
body.modifiers.new("Skin", "ARMATURE").object = rig

def smoothstep(val, a, b):
    t = max(0.0, min(1.0, (val - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)

vg_root = body.vertex_groups.new(name="Root")
vg_spine = body.vertex_groups.new(name="Spine")
vg_head = body.vertex_groups.new(name="Head")

for v, wp in zip(body.data.vertices, world_pts):
    z = wp.z
    head_w = smoothstep(z, 1.48, 1.62)
    spine_w = smoothstep(z, 0.85, 1.08) * (1.0 - head_w)
    root_w = max(0.0, 1.0 - head_w - spine_w)
    if head_w > 0.001:
        vg_head.add([v.index], head_w, "REPLACE")
    if spine_w > 0.001:
        vg_spine.add([v.index], spine_w, "REPLACE")
    if root_w > 0.001:
        vg_root.add([v.index], root_w, "REPLACE")

# Add expressive shape keys: Stare (intense brow/socket focus) and Grin (wider unsettling smile).
body.shape_key_add(name="Basis")
stare = body.shape_key_add(name="Stare")
grin = body.shape_key_add(name="Grin")

eye_z = 0.5 * (left_eye_pos.z + right_eye_pos.z)
mouth_z = eye_z - 0.105

for i, wp in enumerate(world_pts):
    # Stare: slight forward brow tension and wider eye socket rim.
    if wp.y < -0.01 and abs(wp.x) < 0.11 and (eye_z - 0.055) < wp.z < (eye_z + 0.075):
        brow_band = smoothstep(wp.z, eye_z + 0.005, eye_z + 0.035) * (1.0 - smoothstep(wp.z, eye_z + 0.045, eye_z + 0.075))
        front_falloff = 1.0 - smoothstep(wp.y, -0.085, -0.015)
        lat_falloff = 1.0 - smoothstep(abs(wp.x), 0.055, 0.105)
        stare.data[i].co.y -= 0.007 * brow_band * front_falloff * lat_falloff
        stare.data[i].co.z -= 0.005 * brow_band * front_falloff * lat_falloff

    # Grin: widen and subtly lift the lower jaw/mouth corners.
    if wp.y < -0.01 and abs(wp.x) < 0.085 and (mouth_z - 0.045) < wp.z < (mouth_z + 0.045):
        mouth_v = (1.0 - smoothstep(abs(wp.z - mouth_z), 0.010, 0.042))
        corner_x = smoothstep(abs(wp.x), 0.014, 0.042) * (1.0 - smoothstep(abs(wp.x), 0.058, 0.085))
        front_falloff = 1.0 - smoothstep(wp.y, -0.085, -0.015)
        influence = mouth_v * corner_x * front_falloff
        grin.data[i].co.x += (0.008 if wp.x >= 0 else -0.008) * influence
        grin.data[i].co.z += 0.007 * influence

# Add deep pitch-black 3D socket voids (parented to Head) + glowing pinprick pupils (parented to LeftEye/RightEye).
socket_mat = bpy.data.materials.new("ShinigamiSocketVoid")
socket_mat.use_nodes = True
s_bsdf = socket_mat.node_tree.nodes.get("Principled BSDF")
if s_bsdf:
    s_bsdf.inputs["Base Color"].default_value = (0.008, 0.007, 0.012, 1.0)
    s_bsdf.inputs["Roughness"].default_value = 1.0

pupil_mat = bpy.data.materials.new("ShinigamiPupilGlow")
pupil_mat.use_nodes = True
p_bsdf = pupil_mat.node_tree.nodes.get("Principled BSDF")
if p_bsdf:
    p_bsdf.inputs["Base Color"].default_value = (1.0, 0.87, 0.49, 1.0)
    p_bsdf.inputs["Emission Color"].default_value = (1.0, 0.87, 0.49, 1.0)
    p_bsdf.inputs["Emission Strength"].default_value = 3.8

extra_objs = []
pupil_objs = []
for side_name, socket_name, bone_name, pos in (
    ("LeftPupil", "LeftSocket", "LeftEye", left_eye_pos),
    ("RightPupil", "RightSocket", "RightEye", right_eye_pos),
):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=8, radius=1.0, location=(0, 0, 0))
    sock = bpy.context.active_object
    sock.name = socket_name
    sock.scale = (0.024, 0.011, 0.026)
    bpy.ops.object.transform_apply(scale=True)
    sock.data.materials.append(socket_mat)
    sock.parent = rig
    sock.parent_type = "BONE"
    sock.parent_bone = "Head"
    sock.matrix_parent_inverse = Matrix.Identity(4)
    sock.matrix_world = Matrix.Translation(pos + Vector((0.0, 0.007, 0.0)))
    extra_objs.append(sock)

    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.0052, location=(0, 0, 0))
    pupil = bpy.context.active_object
    pupil.name = side_name
    pupil.data.materials.append(pupil_mat)
    pupil.parent = rig
    pupil.parent_type = "BONE"
    pupil.parent_bone = bone_name
    pupil.matrix_parent_inverse = Matrix.Identity(4)
    pupil.matrix_world = Matrix.Translation(pos + Vector((0.0, -0.004, 0.0)))
    pupil_objs.append(pupil)
    extra_objs.append(pupil)

bpy.context.view_layer.update()

# Compute final mesh stats.
body.data.calc_loop_triangles()
counts = Counter(len(p.vertices) for p in body.data.polygons)
pupil_tris = 0
for p_obj in extra_objs:
    p_obj.data.calc_loop_triangles()
    pupil_tris += len(p_obj.data.loop_triangles)

summary = {
    "height_m": HEIGHT,
    "body_polygons": sum(counts.values()),
    "body_quads": counts[4],
    "body_triangles": len(body.data.loop_triangles),
    "pupil_triangles": pupil_tris,
    "total_triangles": len(body.data.loop_triangles) + pupil_tris,
    "left_eye_world": [round(v, 4) for v in left_eye_pos],
    "right_eye_world": [round(v, 4) for v in right_eye_pos],
    "shape_keys": [k.name for k in body.data.shape_keys.key_blocks],
    "bones": [b.name for b in arm.bones],
}
assert summary["total_triangles"] < 15000, summary
(SOURCE / "mesh-check.json").write_text(json.dumps(summary, indent=2) + "\n")

# Save editable .blend and export FBX for Unity.
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "ShinigamiLow.blend"), compress=True)
bpy.ops.object.select_all(action="DESELECT")
for obj in (rig, body, *extra_objs):
    obj.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(
    filepath=str(DEST / "ShinigamiLow.fbx"),
    use_selection=True,
    object_types={"ARMATURE", "MESH"},
    add_leaf_bones=False,
    apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z",
    axis_up="Y",
    bake_anim=False,
    mesh_smooth_type="FACE",
    path_mode="STRIP",
)

# Render a crisp face close-up verification image so we confirm eye sockets + glowing pupils before Unity import.
scene.render.engine = "BLENDER_EEVEE"
scene.eevee.taa_render_samples = 48
scene.render.resolution_x = 768
scene.render.resolution_y = 768
scene.render.image_settings.file_format = "PNG"
world = bpy.data.worlds.new("ReviewWorld")
scene.world = world
bg = world.node_tree.nodes.get("Background")
bg.inputs[0].default_value = (0.04, 0.045, 0.07, 1.0)
bg.inputs[1].default_value = 0.8

light_data = bpy.data.lights.new("Key", type="AREA")
light_data.energy = 38
light_data.size = 0.6
light = bpy.data.objects.new("Key", light_data)
scene.collection.objects.link(light)
light.location = Vector((0.35, -0.85, 1.95))
light.rotation_euler = (Vector((0, -0.04, 1.68)) - light.location).to_track_quat("-Z", "Y").to_euler()

cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 55
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
face_target = Vector((0.0, -0.04, 1.69))
cam.location = Vector((0.05, -0.62, 1.72))
cam.rotation_euler = (face_target - cam.location).to_track_quat("-Z", "Y").to_euler()

scene.render.filepath = str(REVIEW / "FaceCenter.png")
bpy.ops.render.render(write_still=True)

# Pose eyes shifted + Stare/Grin expression active for second review shot.
body.data.shape_keys.key_blocks["Stare"].value = 1.0
body.data.shape_keys.key_blocks["Grin"].value = 0.8
for p_obj in pupil_objs:
    p_obj.location.x += 0.009
scene.render.filepath = str(REVIEW / "FaceGazeSide.png")
bpy.ops.render.render(write_still=True)

print("SHINIGAMI_LOW", json.dumps(summary))
