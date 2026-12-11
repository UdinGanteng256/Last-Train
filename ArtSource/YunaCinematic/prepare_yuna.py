"""Normalize the Tripo rig, add a low-cost ponytail chain and export Unity clips."""
import math
from pathlib import Path

import bpy
from mathutils import Quaternion, Vector

BASE = Path(__file__).resolve().parent
PROJECT = BASE.parent.parent
DESTINATION = PROJECT / "Assets/_Game/Art/YunaCinematic/YunaTripo.fbx"
SOURCE = BASE / "Yuna_Nexus_UnityRig.glb"
ATLAS = BASE / "TextureReview/AcceptedAtlas.png"

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(SOURCE))
rig = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
mesh = next(obj for obj in rig.children if obj.type == "MESH")
rig.name = "YunaTripoRig"
mesh.name = "YunaTripoMesh"
scene = bpy.context.scene
scene.render.fps = 30
bpy.context.view_layer.objects.active = rig
for obj in list(scene.objects):
    if obj not in {rig, mesh}:
        bpy.data.objects.remove(obj, do_unlink=True)

def add_bone(name, head, tail, parent):
    bones = rig.data.edit_bones
    bone = bones.new(name)
    bone.head = head
    bone.tail = tail
    bone.parent = bones[parent]
    return bone

bpy.ops.object.mode_set(mode="EDIT")
add_bone("PonytailBase", (-0.012, 0, 0.943), (-0.090, 0, 0.700), "Head")
add_bone("PonytailTip", (-0.090, 0, 0.700), (-0.094, 0, 0.485), "PonytailBase")
bpy.ops.object.mode_set(mode="OBJECT")

def ramp(lo, hi, value):
    return min(max((value - lo) / (hi - lo), 0.0), 1.0)

def weight_ponytail():
    base = mesh.vertex_groups.new(name="PonytailBase")
    tip = mesh.vertex_groups.new(name="PonytailTip")
    count = 0
    for vertex in mesh.data.vertices:
        x, y, z = vertex.co
        influence = ramp(0.043, 0.086, -x) * ramp(0.28, 0.46, z) * (1-ramp(0.072, 0.115, abs(y)))
        influence *= 1-ramp(0.895, 0.952, z)
        if influence < 0.025:
            continue
        mix = 1-ramp(0.58, 0.75, z)
        for group in list(vertex.groups):
            mesh.vertex_groups[group.group].add([vertex.index], group.weight * (1-influence), "REPLACE")
        base.add([vertex.index], influence * (1-mix), "REPLACE")
        tip.add([vertex.index], influence * mix, "REPLACE")
        count += 1
    return count

ponytail_vertices = weight_ponytail()
if ATLAS.is_file():
    external = bpy.data.images.load(str(ATLAS), check_existing=True)
    for material in mesh.data.materials:
        for node in material.node_tree.nodes:
            if node.type == "TEX_IMAGE":
                node.image = external
    external.pack()

# Blender's glTF importer leaves the rig in quaternion mode. Set XYZ explicitly so
# the front-axis correction actually reaches the armature and its skinned child.
rig.rotation_mode = "XYZ"
rig.rotation_euler.z = -math.pi / 2
rig.scale = (1.68,) * 3
rig.animation_data_create()
pose = rig.pose.bones
driven = (
    "Hips", "Spine", "Chest", "UpperChest", "Neck", "Head",
    "Left_UpperArm", "Right_UpperArm", "Left_LowerArm", "Right_LowerArm",
    "Left_UpperLeg", "Right_UpperLeg", "Left_LowerLeg", "Right_LowerLeg",
    "Left_Foot", "Right_Foot", "PonytailBase", "PonytailTip",
)

def rotation(name, axis, degrees):
    q = rig.data.bones[name].matrix_local.to_quaternion()
    local_axis = q.inverted() @ Vector(axis)
    pose[name].rotation_quaternion = Quaternion(local_axis, math.radians(degrees)) @ pose[name].rotation_quaternion

def begin_action(name):
    action = bpy.data.actions.new(name)
    action.use_fake_user = True
    rig.animation_data.action = action
    return action

def reset_pose():
    for name in driven:
        bone = pose[name]
        bone.rotation_mode = "QUATERNION"
        bone.rotation_quaternion = (1, 0, 0, 0)
        bone.location = (0, 0, 0)

def plant_feet():
    bpy.context.view_layer.update()
    animated = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
    floor = min((animated.matrix_world @ Vector(corner)).z for corner in animated.bound_box)
    basis = rig.data.bones["Hips"].matrix_local.to_quaternion().inverted()
    pose["Hips"].location = basis @ Vector((0, 0, -floor/1.68))

def key_pose(frame):
    for name in driven:
        pose[name].keyframe_insert("rotation_quaternion", frame=frame, group=name)
    pose["Hips"].keyframe_insert("location", frame=frame, group="Hips")

idle = begin_action("Yuna_Idle")
for frame in (1, 24, 48, 72, 96):
    scene.frame_set(frame)
    reset_pose()
    breath = math.sin((frame-1)/95 * math.tau)
    rotation("UpperChest", (0, 1, 0), 0.9*breath)
    rotation("Head", (1, 0, 0), 1.5*breath)
    rotation("PonytailBase", (1, 0, 0), 1.3*breath)
    rotation("PonytailTip", (1, 0, 0), 2.2*breath)
    key_pose(frame)

walk = begin_action("Yuna_Walk")
for frame in range(1, 34, 4):
    scene.frame_set(frame)
    reset_pose()
    t = (frame-1)/32 * math.tau
    for side, phase in (("Left", t), ("Right", t+math.pi)):
        swing = math.sin(phase)
        rotation(f"{side}_UpperLeg", (0, 1, 0), -13*swing)
        rotation(f"{side}_LowerLeg", (0, 1, 0), 14*max(0, -swing))
        rotation(f"{side}_Foot", (0, 1, 0), 5*swing-8*max(0, -swing))
        rotation(f"{side}_UpperArm", (0, 1, 0), 11*swing)
        rotation(f"{side}_LowerArm", (0, 1, 0), -4)
    rotation("Chest", (0, 0, 1), 2.1*math.sin(t))
    rotation("PonytailBase", (1, 0, 0), 3.8*math.sin(t-.35))
    rotation("PonytailTip", (1, 0, 0), 5.5*math.sin(t-.85))
    plant_feet()
    key_pose(frame)

inspect = begin_action("Yuna_Inspect")
for frame, pose_amount in ((1, 0), (12, 0.72), (26, 1), (58, 0.93), (90, 1)):
    scene.frame_set(frame)
    reset_pose()
    rotation("UpperChest", (0, 1, 0), 5*pose_amount)
    rotation("Neck", (0, 1, 0), 4*pose_amount)
    rotation("Head", (0, 1, 0), 8*pose_amount)
    rotation("Right_UpperArm", (0, 1, 0), -29*pose_amount)
    rotation("Right_LowerArm", (0, 1, 0), -44*pose_amount)
    rotation("PonytailTip", (0, 1, 0), -3*pose_amount)
    key_pose(frame)

rig.animation_data.action = None
reset_pose()
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
mesh.select_set(True)
bpy.context.view_layer.objects.active = rig
DESTINATION.parent.mkdir(parents=True, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=str(DESTINATION), use_selection=True,
    object_types={"MESH", "ARMATURE"}, apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z", axis_up="Y", bake_space_transform=False,
    add_leaf_bones=False, use_armature_deform_only=False, armature_nodetype="NULL",
    use_triangles=True, use_tspace=True, mesh_smooth_type="FACE",
    bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0,
    path_mode="COPY", embed_textures=True)
rig.animation_data.action = idle
scene.frame_set(1)
bpy.ops.wm.save_as_mainfile(filepath=str(BASE / "YunaTripo.blend"), compress=True)
mesh.data.calc_loop_triangles()
print(f"YUNA_EXPORT_OK tris={len(mesh.data.loop_triangles)} bones={len(rig.data.bones)} ponytail_vertices={ponytail_vertices}")
