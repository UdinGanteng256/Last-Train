"""Build the Tripo-rigged (80-bone), custom-animated, eye-tracking low-poly Shinigami FBX for Unity."""
from collections import Counter
import json
from math import pi, radians, sin, cos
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

# Import Tripo's clean 78-bone biped rig (full body + fingers, grounded rest pose).
bpy.ops.import_scene.fbx(filepath=str(SOURCE / "TripoRigged.fbx"), use_anim=False)
rig = next(o for o in scene.objects if o.type == "ARMATURE")
body = next(o for o in scene.objects if o.type == "MESH")
rig.name = "ShinigamiRig"
body.name = "ShinigamiLowMesh"

rig.data.pose_position = "REST"
bpy.context.view_layer.update()

rest_pts = [body.matrix_local @ v.co for v in body.data.vertices]
floor_z = min(p.z for p in rest_pts)
top_z = max(p.z for p in rest_pts)
raw_height = top_z - floor_z
scale = HEIGHT / raw_height

# Preserve Tripo's 2K color atlas cleanly.
mat = body.data.materials[0]
mat.name = "ShinigamiAtlas"
tex_node = next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE")
src_img = tex_node.image
w, h = src_img.size
pixels = np.empty(w * h * 4, dtype=np.float32)
src_img.pixels.foreach_get(pixels)
arr = pixels.reshape((h, w, 4))

atlas_path = DEST / "ShinigamiAtlas.png"
src_img.filepath_raw = str(atlas_path)
src_img.file_format = "PNG"
src_img.save()
src_img.pack()
bsdf = mat.node_tree.nodes.get("Principled BSDF")
if bsdf:
    bsdf.inputs["Roughness"].default_value = 0.88
    bsdf.inputs["Metallic"].default_value = 0.0

# Detect exact recessed orange-glow center inside each eye socket (raw +X front, +Y left, +Z up).
uv_layer = body.data.uv_layers.active.data
left_glow_pts = []
right_glow_pts = []
for poly in body.data.polygons:
    c = sum((rest_pts[vi] for vi in poly.vertices), Vector()) / len(poly.vertices)
    z_norm = (c.z - floor_z) / raw_height
    if not (0.865 < z_norm < 0.928 and c.x > 0.005 and 0.008 < abs(c.y) < 0.036):
        continue
    uvs = [uv_layer[li].uv for li in poly.loop_indices]
    avg_uv = sum(uvs, Vector((0, 0))) / len(uvs)
    ix = min(w - 1, max(0, int(avg_uv.x * w)))
    iy = min(h - 1, max(0, int(avg_uv.y * h)))
    r, g, b = float(arr[iy, ix, 0]), float(arr[iy, ix, 1]), float(arr[iy, ix, 2])
    if r > 0.25 and r > b * 1.45:
        if c.y > 0:
            left_glow_pts.append(c)
        else:
            right_glow_pts.append(c)

def socket_center_raw(pts, fallback):
    if not pts:
        return Vector(fallback)
    avg = sum(pts, Vector()) / len(pts)
    return Vector((avg.x + 0.0015, avg.y, avg.z))

left_eye_raw = socket_center_raw(left_glow_pts, (0.0130, 0.0236, 0.8978)) + Vector((0.0, 0.0040, 0.0))
right_eye_raw = socket_center_raw(right_glow_pts, (0.0145, -0.0219, 0.9010)) + Vector((0.0, -0.0020, 0.0))

# Rigidify the entire head & hood crown (above z_norm = 0.835) onto Tripo's `Head` bone,
# AND strip leaked arm/hand weights from the central lower robe skirt so raising claws never tugs the robe.
head_vg = body.vertex_groups.get("Head")
pelvis_vg = body.vertex_groups.get("Pelvis") or body.vertex_groups.get("Waist")
arm_names = ("Clavicle", "Upperarm", "Forearm", "Hand", "Thumb", "Index", "Mid", "Ring", "Pinky")
for v, rp in zip(body.data.vertices, rest_pts):
    z_norm = (rp.z - floor_z) / raw_height
    g_items = [(body.vertex_groups[g.group].name, g.weight) for g in v.groups]
    if head_vg is not None and z_norm > 0.835:
        for gname, _ in g_items:
            if gname != "Head":
                body.vertex_groups[gname].remove([v.index])
        head_vg.add([v.index], 1.0, "REPLACE")
    elif pelvis_vg is not None and z_norm < 0.56 and abs(rp.y) < 0.145:
        removed_w = 0.0
        for gname, w_val in g_items:
            if any(k in gname for k in arm_names):
                removed_w += w_val
                body.vertex_groups[gname].remove([v.index])
        if removed_w > 0.0:
            pelvis_vg.add([v.index], removed_w, "ADD")

# Add LeftEye and RightEye non-deforming bones parented to Tripo's Head bone.
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")

head_edit = rig.data.edit_bones["Head"]
for bname, pos in (("LeftEye", left_eye_raw), ("RightEye", right_eye_raw)):
    eb = rig.data.edit_bones.new(bname)
    eb.head = pos
    eb.tail = pos + Vector((0.022, 0.0, 0.0))
    eb.use_deform = False
    eb.parent = head_edit

bpy.ops.object.mode_set(mode="OBJECT")

# Add expressive shape keys (Stare + Grin) on top of the Tripo-skinned mesh.
body.shape_key_add(name="Basis")
stare = body.shape_key_add(name="Stare")
grin = body.shape_key_add(name="Grin")

eye_z_raw = 0.5 * (left_eye_raw.z + right_eye_raw.z)
mouth_z_raw = eye_z_raw - (0.105 / scale)

def smoothstep(val, a, b):
    t = max(0.0, min(1.0, (val - a) / (b - a)))
    return t * t * (3.0 - 2.0 * t)

inv_body = body.matrix_local.inverted()
for i, rp in enumerate(rest_pts):
    if rp.x > 0.005 and abs(rp.y) < 0.055 and (eye_z_raw - 0.029) < rp.z < (eye_z_raw + 0.040):
        brow = smoothstep(rp.z, eye_z_raw + 0.003, eye_z_raw + 0.018) * (1.0 - smoothstep(rp.z, eye_z_raw + 0.024, eye_z_raw + 0.040))
        front = smoothstep(rp.x, 0.008, 0.042)
        lat = 1.0 - smoothstep(abs(rp.y), 0.028, 0.055)
        delta = Vector((0.0022 * brow * front * lat, 0.0, -0.0010 * brow * front * lat))
        stare.data[i].co = inv_body @ (rp + delta)

    if rp.x > 0.005 and abs(rp.y) < 0.045 and (mouth_z_raw - 0.024) < rp.z < (mouth_z_raw + 0.024):
        mv = 1.0 - smoothstep(abs(rp.z - mouth_z_raw), 0.005, 0.022)
        cx = smoothstep(abs(rp.y), 0.007, 0.022) * (1.0 - smoothstep(abs(rp.y), 0.030, 0.045))
        front = smoothstep(rp.x, 0.008, 0.042)
        inf = mv * cx * front
        delta = Vector((0.0, (0.0042 if rp.y >= 0 else -0.0042) * inf, 0.0036 * inf))
        grin.data[i].co = inv_body @ (rp + delta)

# Create 3D pitch-black socket voids (parented to Head) + glowing pinprick pupils (parented to LeftEye/RightEye).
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

def attach_to_bone(obj, bone_name, target_rest_pos):
    b = rig.data.bones[bone_name]
    obj.parent = rig
    obj.parent_type = "BONE"
    obj.parent_bone = bone_name
    obj.matrix_parent_inverse = Matrix.Identity(4)
    bone_tail_mat = Matrix.Translation(b.tail_local) @ b.matrix_local.to_3x3().to_4x4()
    obj.matrix_basis = bone_tail_mat.inverted() @ Matrix.Translation(target_rest_pos)

extra_objs = []
for side_name, socket_name, bone_name, pos in (
    ("LeftPupil", "LeftSocket", "LeftEye", left_eye_raw),
    ("RightPupil", "RightSocket", "RightEye", right_eye_raw),
):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=14, ring_count=8, radius=1.0, location=(0, 0, 0))
    sock = bpy.context.active_object
    sock.name = socket_name
    sock.scale = (0.009 / scale, 0.032 / scale, 0.028 / scale)
    bpy.ops.object.transform_apply(scale=True)
    sock.data.materials.append(socket_mat)
    attach_to_bone(sock, "Head", pos + Vector((0.0005, 0.0, 0.0)))
    extra_objs.append(sock)

    bpy.ops.mesh.primitive_uv_sphere_add(segments=12, ring_count=8, radius=0.0052 / scale, location=(0, 0, 0))
    pupil = bpy.context.active_object
    pupil.name = side_name
    pupil.data.materials.append(pupil_mat)
    attach_to_bone(pupil, bone_name, pos + Vector((0.0052, 0.0, 0.0)))
    extra_objs.append(pupil)

bpy.context.view_layer.update()

# Author TWO clean, grounded horror animations on the 78-bone Tripo skeleton (ZERO marching in place!):
# 1) Shinigami_Idle (72 frames, seamless 3.0s loop): planted feet, tall ominous hunch, slow ghostly breathing,
#    lowered arms with creeping flexing claws and subtle eerie head tilt.
# 2) Shinigami_Loom (36 frames, 1.5s): planted feet, slow forward lean, eerie head tilt, both clawed arms
#    rising and reaching directly toward the player for the 3rd encounter Secret Ending climax.
rig.data.pose_position = "POSE"
rig.animation_data_create()
for pb in rig.pose.bones:
    pb.rotation_mode = "QUATERNION"

def reset_pose():
    for pb in rig.pose.bones:
        pb.location = Vector((0, 0, 0))
        pb.rotation_quaternion = Matrix.Identity(3).to_quaternion()
        pb.scale = Vector((1, 1, 1))

def rot_world_axis(bname, axis, degrees):
    pb = rig.pose.bones.get(bname)
    if not pb:
        return
    bone_rest_q = pb.bone.matrix_local.to_quaternion()
    local_axis = (bone_rest_q.inverted() @ Vector(axis).normalized()).normalized()
    pb.rotation_quaternion = pb.rotation_quaternion @ Matrix.Rotation(radians(degrees), 3, local_axis).to_quaternion()

def aim_bone(bname, target_dir):
    pb = rig.pose.bones.get(bname)
    if not pb:
        return
    bpy.context.view_layer.update()
    rest = pb.bone
    if pb.parent:
        parent_basis = pb.parent.matrix.to_3x3() @ rest.parent.matrix_local.to_3x3().inverted()
    else:
        parent_basis = Matrix.Identity(3)
    local_target = (parent_basis @ rest.matrix_local.to_3x3()).inverted() @ Vector(target_dir).normalized()
    pb.rotation_quaternion = Vector((0, 1, 0)).rotation_difference(local_target)

def curl_fingers(prefix, curl_deg, splay_deg=0.0):
    # Raw space: fingers extend roughly along (+X, +/-Y, -Z); curl gently inward toward palm.
    sign = 1.0 if prefix == "L_" else -1.0
    for fidx, fname in enumerate(("Index", "Mid", "Ring", "Pinky")):
        extra = fidx * 3.0
        rot_world_axis(f"{prefix}{fname}1", (0, -sign, 0), curl_deg * 0.45 + extra * 0.4)
        rot_world_axis(f"{prefix}{fname}2", (0, -sign, 0), curl_deg * 0.75 + extra * 0.5)
        rot_world_axis(f"{prefix}{fname}3", (0, -sign, 0), curl_deg * 0.65)
        if splay_deg != 0.0:
            rot_world_axis(f"{prefix}{fname}1", (0, 0, 1), (fidx - 1.5) * splay_deg * sign)
    rot_world_axis(f"{prefix}Thumb1", (0, 0, sign), -curl_deg * 0.25)
    rot_world_axis(f"{prefix}Thumb2", (0, 0, sign), -curl_deg * 0.35)

ANIM_BONES = [
    "Spine01", "Spine02", "NeckTwist01", "NeckTwist02", "Head",
    "L_Clavicle", "L_Upperarm", "L_Forearm", "L_Hand",
    "R_Clavicle", "R_Upperarm", "R_Forearm", "R_Hand",
] + [f"{p}{f}{n}" for p in ("L_", "R_") for f in ("Thumb", "Index", "Mid", "Ring", "Pinky") for n in (1, 2, 3)]

def key_animated(frame):
    for bname in ANIM_BONES:
        pb = rig.pose.bones.get(bname)
        if pb:
            pb.keyframe_insert("rotation_quaternion", frame=frame)

# --- Clip 1: Shinigami_Idle (72 frames, seamless 3.0s eerie breathing + creeping claws, feet planted!) ---
idle_act = bpy.data.actions.new("Shinigami_Idle")
idle_act.use_fake_user = True
rig.animation_data.action = idle_act

for f in range(1, 73):
    scene.frame_set(f)
    cycle = (f - 1) / 71.0 * 2.0 * pi
    breath = sin(cycle)
    sway = sin(cycle * 0.5 + 0.4) if f < 72 else sin(0.4)
    # Use full-period harmonics so frame 1 == frame 72 with zero loop seam!
    sway = cos(cycle)
    twitch = sin(cycle * 2.0) * 0.5

    reset_pose()
    # Grounded ominous posture: slight forward hunch + slow ghostly breath rise/fall + subtle sway.
    rot_world_axis("Spine01", (0, 1, 0), 5.0 + 1.8 * breath)
    rot_world_axis("Spine01", (1, 0, 0), 1.8 * sway)
    rot_world_axis("Spine02", (0, 1, 0), 6.0 + 2.2 * breath)
    rot_world_axis("Spine02", (0, 0, 1), 2.4 * sway)
    # Counter-lift neck so glowing eyes peer steadily forward under the hood + eerie slow head tilt.
    rot_world_axis("NeckTwist01", (0, 1, 0), -8.0 - 2.5 * breath)
    rot_world_axis("NeckTwist01", (1, 0, 0), 5.5 + 3.0 * sway)
    rot_world_axis("Head", (0, 1, 0), -2.5 - 1.0 * breath)
    rot_world_axis("Head", (1, 0, 0), 2.0 * twitch)

    # Lowered, relaxed haunting arms held slightly forward (no splayed A-pose, no flailing).
    aim_bone("L_Upperarm", (0.28 + 0.04 * breath, 0.24, -0.92))
    aim_bone("L_Forearm", (0.64 + 0.05 * breath, 0.08, -0.76 + 0.04 * breath))
    aim_bone("L_Hand", (0.72, 0.02, -0.69 + 0.06 * breath))

    aim_bone("R_Upperarm", (0.34 - 0.03 * breath, -0.24, -0.91))
    aim_bone("R_Forearm", (0.72 + 0.04 * breath, -0.10, -0.68 + 0.05 * breath))
    aim_bone("R_Hand", (0.80, -0.04, -0.60 + 0.06 * breath))

    curl_fingers("L_", 22.0 + 10.0 * breath, splay_deg=4.0)
    curl_fingers("R_", 24.0 - 9.0 * breath, splay_deg=4.0)
    key_animated(f)

# --- Clip 2: Shinigami_Loom (36 frames, slow menacing reach toward the player on 3rd encounter) ---
loom_act = bpy.data.actions.new("Shinigami_Loom")
loom_act.use_fake_user = True
rig.animation_data.action = loom_act

for f in range(1, 37):
    scene.frame_set(f)
    t = (f - 1) / 35.0
    reach = t * t * (3.0 - 2.0 * t)
    reset_pose()

    # Feet stay planted solidly; upper body leans menacingly forward toward camera.
    rot_world_axis("Spine01", (0, 1, 0), 5.0 + 7.0 * reach)
    rot_world_axis("Spine02", (0, 1, 0), 6.0 + 8.0 * reach)
    rot_world_axis("NeckTwist01", (0, 1, 0), -8.0 - 13.0 * reach)
    rot_world_axis("NeckTwist01", (1, 0, 0), 5.5 + 7.5 * reach)
    rot_world_axis("Head", (0, 1, 0), -2.0)

    # Both skeletal clawed hands slowly rise and reach directly toward the player's face!
    l_up = Vector((0.28, 0.24, -0.92)).lerp(Vector((0.86, 0.24, -0.18)), reach)
    l_fo = Vector((0.64, 0.08, -0.76)).lerp(Vector((0.97, 0.06, 0.14)), reach)
    l_ha = Vector((0.72, 0.02, -0.69)).lerp(Vector((0.96, 0.02, 0.22)), reach)
    aim_bone("L_Upperarm", l_up)
    aim_bone("L_Forearm", l_fo)
    aim_bone("L_Hand", l_ha)

    r_up = Vector((0.34, -0.24, -0.91)).lerp(Vector((0.88, -0.22, -0.12)), reach)
    r_fo = Vector((0.72, -0.10, -0.68)).lerp(Vector((0.97, -0.05, 0.18)), reach)
    r_ha = Vector((0.80, -0.04, -0.60)).lerp(Vector((0.96, -0.02, 0.26)), reach)
    aim_bone("R_Upperarm", r_up)
    aim_bone("R_Forearm", r_fo)
    aim_bone("R_Hand", r_ha)

    # Claws flex open menacingly as they reach forward.
    curl_fingers("L_", 22.0 + 18.0 * reach, splay_deg=4.0 + 6.0 * reach)
    curl_fingers("R_", 24.0 + 16.0 * reach, splay_deg=4.0 + 6.0 * reach)
    key_animated(f)

rig.animation_data.action = idle_act
scene.frame_set(1)

# Scale rig to 1.90 m and rotate -90 deg around Z so front (+X) faces Blender -Y (Unity +Z).
rig.scale = (scale, scale, scale)
rig.rotation_euler = (0.0, 0.0, -pi / 2)
rig.location = (0.0, 0.0, -floor_z * scale)
bpy.context.view_layer.update()

# Compute final mesh stats.
body.data.calc_loop_triangles()
counts = Counter(len(p.vertices) for p in body.data.polygons)
extra_tris = 0
for obj in extra_objs:
    obj.data.calc_loop_triangles()
    extra_tris += len(obj.data.loop_triangles)

summary = {
    "height_m": HEIGHT,
    "rig_source": "TripoRigged (78 Tripo biped bones + LeftEye/RightEye)",
    "bones_total": len(rig.data.bones),
    "body_polygons": sum(counts.values()),
    "body_quads": counts[4],
    "body_triangles": len(body.data.loop_triangles),
    "eye_triangles": extra_tris,
    "total_triangles": len(body.data.loop_triangles) + extra_tris,
    "shape_keys": [k.name for k in body.data.shape_keys.key_blocks],
    "actions": {a.name: [int(a.frame_range[0]), int(a.frame_range[1])] for a in bpy.data.actions},
}
assert summary["total_triangles"] < 15000, summary
(SOURCE / "mesh-check.json").write_text(json.dumps(summary, indent=2) + "\n")

# Save editable .blend and export animated FBX for Unity.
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
    bake_anim=True,
    bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,
    bake_anim_simplify_factor=0.2,
    mesh_smooth_type="FACE",
    path_mode="STRIP",
)

# Render verification shots (grounded Idle + reaching Loom).
scene.render.engine = "BLENDER_EEVEE"
scene.eevee.taa_render_samples = 48
scene.render.resolution_x = 768
scene.render.resolution_y = 768
scene.render.image_settings.file_format = "PNG"
world = bpy.data.worlds.new("ReviewWorld")
scene.world = world
bg = world.node_tree.nodes.get("Background")
bg.inputs[0].default_value = (0.04, 0.045, 0.07, 1.0)
bg.inputs[1].default_value = 0.85

light_data = bpy.data.lights.new("Key", type="AREA")
light_data.energy = 65
light_data.size = 0.9
light = bpy.data.objects.new("Key", light_data)
scene.collection.objects.link(light)
light.location = Vector((0.65, -1.75, 2.2))
light.rotation_euler = (Vector((0, 0, 1.1)) - light.location).to_track_quat("-Z", "Y").to_euler()

cam_data = bpy.data.cameras.new("Cam")
cam_data.lens = 38
cam = bpy.data.objects.new("Cam", cam_data)
scene.collection.objects.link(cam)
scene.camera = cam
cam.location = Vector((0.42, -2.35, 1.18))
cam.rotation_euler = (Vector((0.0, -0.05, 1.05)) - cam.location).to_track_quat("-Z", "Y").to_euler()

rig.animation_data.action = idle_act
scene.frame_set(18)
bpy.context.view_layer.update()
scene.render.filepath = str(REVIEW / "AnimIdle.png")
bpy.ops.render.render(write_still=True)

rig.animation_data.action = loom_act
scene.frame_set(36)
body.data.shape_keys.key_blocks["Stare"].value = 1.0
body.data.shape_keys.key_blocks["Grin"].value = 0.9
bpy.context.view_layer.update()
scene.render.filepath = str(REVIEW / "AnimLoom.png")
bpy.ops.render.render(write_still=True)

print("SHINIGAMI_GROUNDED_ANIM", json.dumps(summary))
