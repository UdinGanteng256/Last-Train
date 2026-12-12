"""Bind the exported Tripo quad mesh and reuse the validated Tripo walk cycle."""
from collections import Counter
from math import atan2, cos, pi, radians, sin
from pathlib import Path
import json

import bpy
from mathutils import Matrix, Quaternion, Vector

SOURCE = Path(__file__).resolve().parent
DEST = SOURCE.parents[1] / "Assets/_Game/Art/YunaLow"
HEIGHT = 1.73
DEST.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.render.fps = 24

bpy.ops.import_scene.fbx(filepath=str(SOURCE.parent / "YunaModular/TripoWalk.fbx"))
donor = next(obj for obj in scene.objects if obj.type == "ARMATURE")
stride = []
for frame in range(1, 29):
    scene.frame_set(frame)
    stride.append({bone.name: donor.matrix_world @ bone.head for bone in donor.pose.bones})
for obj in list(scene.objects):
    bpy.data.objects.remove(obj, do_unlink=True)
for clip in list(bpy.data.actions):
    bpy.data.actions.remove(clip)

bpy.ops.import_scene.fbx(filepath=str(SOURCE / "TripoCandidate.fbx"))
hero = next(obj for obj in scene.objects if obj.type == "MESH")
source_to_front = Matrix.Rotation(-pi / 2, 4, "Z") @ hero.matrix_world
points = [source_to_front @ vert.co for vert in hero.data.vertices]
floor = min(p.z for p in points)
scale = HEIGHT / (max(p.z for p in points) - floor)
hero.parent = None
hero.matrix_world = Matrix.Identity(4)
hero.name = "YunaLowMesh"

def meters(point):
    x, y, z = point
    return Vector((x, y + .055, z - floor)) * scale

for vertex, point in zip(hero.data.vertices, points):
    vertex.co = meters(point)

material = hero.data.materials[0]
material.name = "YunaAtlas"
texture = next(node.image for node in material.node_tree.nodes if node.type == "TEX_IMAGE")
texture.filepath_raw = str(DEST / "YunaAtlas.png")
texture.file_format = "PNG"
texture.save()
texture.pack()
shader = material.node_tree.nodes.get("Principled BSDF")
shader.inputs["Roughness"].default_value = .9
shader.inputs["Metallic"].default_value = 0

arm = bpy.data.armatures.new("YunaRig")
rig = bpy.data.objects.new("YunaRig", arm)
scene.collection.objects.link(rig)
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.object.mode_set(mode="EDIT")

def bone(name, start, end, parent=None):
    node = arm.edit_bones.new(name)
    node.head, node.tail = meters(start), meters(end)
    if parent:
        node.parent = arm.edit_bones[parent]

bone("Hips", (0,-.033,.552), (0,-.048,.646))
bone("Chest", (0,-.048,.646), (0,-.051,.807), "Hips")
bone("Head", (0,-.051,.807), (0,-.05,.955), "Chest")
bone("Tail", (0,.010,.958), (0,.171,.682), "Head")
for side, sign in (("Left_",1), ("Right_",-1)):
    hip, knee, ankle = (sign*.054,-.052,.522), (sign*.045,-.061,.295), (sign*.043,-.049,.101)
    shoulder = (sign*.077,-.056,.788)
    elbow = (sign*.157,-.067,.682)
    wrist = (sign*.226,-.083,.576)
    palm = (sign*.244,-.085,.548)
    bone(side+"UpperLeg", hip, knee, "Hips")
    bone(side+"LowerLeg", knee, ankle, side+"UpperLeg")
    bone(side+"Foot", ankle, (sign*.044,-.125,.021), side+"LowerLeg")
    bone(side+"UpperArm", shoulder, elbow, "Chest")
    bone(side+"LowerArm", elbow, wrist, side+"UpperArm")
    bone(side+"Hand", wrist, palm, side+"LowerArm")
    bone(side+"Fingers", palm, (sign*.274,-.087,.51), side+"Hand")
    bone(side+"Thumb", (sign*.237,-.093,.557), (sign*.238,-.102,.523), side+"Hand")
bone("PhoneGrip", (-.254,-.063,.54), (-.254,-.063,.565), "Right_Hand")
bpy.ops.object.mode_set(mode="OBJECT")
arm.bones["PhoneGrip"].use_deform = False
hero.parent = rig
hero.modifiers.new("Skin", "ARMATURE").object = rig

def ease(value, start, end):
    t = max(0, min(1, (value-start)/(end-start)))
    return t * t * (3-2*t)

groups = {b.name: hero.vertex_groups.new(name=b.name) for b in arm.bones if b.use_deform}
parts = {name: hero.vertex_groups.new(name="Part · "+name) for name in
         ("Head", "Ponytail", "Sweater", "Skirt", "Stockings", "Boots", "Hands")}
for vertex, (x,y,z) in zip(hero.data.vertices, points):
    side = "Left_" if x >= 0 else "Right_"
    lateral = abs(x)
    # Keep the narrow face-framing locks on the head and the rear ponytail on its own chain.
    arm_threshold = .073 + max(0, .755-z)*.54
    if z > .805:
        weight = ease(z,.805,.837)
        weights, part = {"Head": weight, "Chest": 1-weight}, "Head"
    elif z > .490:
        torso = ease(z,.545,.674)
        skirt = (1-ease(z,.490,.572))*.31*ease(lateral,.01,.055)
        weights = {"Chest": torso, "Hips": (1-torso)*(1-skirt),
                   side+"UpperLeg": (1-torso)*skirt}
        part = "Sweater" if z > .636 else "Skirt"
    else:
        thigh = ease(z,.265,.322)
        foot = 1-ease(z,.08,.125)
        weights, part = {side+"UpperLeg": thigh, side+"LowerLeg": (1-thigh)*(1-foot),
                         side+"Foot": foot}, "Boots" if z < .124 else "Stockings"
    arm_mix = ease(lateral, arm_threshold-.017, arm_threshold+.017)
    arm_mix *= ease(z,.480,.503) * (1-ease(z,.782,.820))
    arm_mix *= 1-ease(y,-.014,.018)
    if arm_mix > 0:
        elbow = 1-ease(z,.646,.713)
        palm = 1-ease(z,.556,.602)
        fingers = 1-ease(z,.527,.551)
        thumb = (1-ease(lateral,.238,.250)) * (1-ease(y,-.093,-.083))
        arm_weights = {side+"UpperArm": (1-elbow)*(1-palm),
                       side+"LowerArm": elbow*(1-palm),
                       side+"Hand": palm*(1-fingers),
                       side+"Fingers": palm*fingers*(1-thumb),
                       side+"Thumb": palm*fingers*thumb}
        weights = {n: w*(1-arm_mix) for n,w in weights.items()}
        weights.update({n: w*arm_mix for n,w in arm_weights.items()})
        if arm_mix > .5:
            part = "Hands" if z < .577 else "Sweater"
    tail_mix = ease(y,.015,.068) * ease(z,.365,.420)
    if tail_mix > 0:
        weights = {n: w*(1-tail_mix) for n,w in weights.items()}
        weights["Tail"] = tail_mix
        if tail_mix > .5:
            part = "Ponytail"
    retained = sorted(((n,w) for n,w in weights.items() if w > .005), key=lambda x: -x[1])[:4]
    total = sum(w for _,w in retained)
    for name, weight in retained:
        groups[name].add([vertex.index], weight/total, "REPLACE")
    parts[part].add([vertex.index], 1, "REPLACE")

# A small mouth-corner and cheek lift for relief. The atlas is retained.
hero.shape_key_add(name="Basis")
relief = hero.shape_key_add(name="Relief")
for vertex, (x,y,z) in zip(relief.data, points):
    amount = ease(abs(x),.006,.019) * (1-ease(abs(x),.025,.038))
    amount *= 1-ease(abs(z-.857),.004,.015)
    amount *= 1-ease(y,-.108,-.083)
    vertex.co.z += scale*.006*amount

# Compress the painted iris into a closed line while retaining the face UVs.
blink = hero.shape_key_add(name="Blink")
for vertex, (x,y,z) in zip(blink.data, points):
    eye = ease(abs(x),.008,.016) * (1-ease(abs(x),.034,.052))
    eye *= 1-ease(y,-.113,-.077)
    if .855 < z < .905:
        compressed = .880 + (z-.880)*.11
        influence = eye * ease(z,.855,.873) * (1-ease(z,.891,.905))
        vertex.co.z += (compressed-z) * influence * scale

def aim(name, direction):
    pose = rig.pose.bones[name]
    rest = pose.bone
    parent_basis = pose.parent.matrix.to_3x3() @ rest.parent.matrix_local.to_3x3().inverted()
    local_target = (parent_basis @ rest.matrix_local.to_3x3()).inverted() @ Vector(direction).normalized()
    pose.rotation_quaternion = Vector((0,1,0)).rotation_difference(local_target)
    bpy.context.view_layer.update()

def pitch(name, degrees):
    pose = rig.pose.bones[name]
    axis = pose.bone.matrix_local.to_quaternion().inverted() @ Vector((1,0,0))
    pose.rotation_quaternion = Quaternion(axis, radians(degrees))

def vector(sample, start, end):
    p = sample[end] - sample[start]
    return Vector((p.y,-p.x,p.z)).normalized()

rig.animation_data_create()
clips = []
for state, frames in (("Idle",73), ("Walk",29), ("Inspect",49)):
    action = bpy.data.actions.new("Yuna_"+state)
    action.use_fake_user = True
    clips.append(action)
    rig.animation_data.action = action
    for frame in range(1,frames+1):
        scene.frame_set(frame)
        sample = stride[(frame-1)%28]
        cycle = (frame-1)/(frames-1)*2*pi
        reach = ease(frame,1,20) if state == "Inspect" else 0
        walk = state == "Walk"
        for pose in rig.pose.bones:
            pose.matrix_basis = Matrix.Identity(4)
        pitch("Chest",.8*sin(cycle)+1.6*reach)
        pitch("Head",sin(cycle-.3)+9*reach)
        pitch("Tail",(-3 if walk else -1.25)*sin(cycle-.55)-3*reach)
        bpy.context.view_layer.update()
        for side, s in (("Left_",1), ("Right_",-1)):
            upper, lower = Vector((s*.21,0,-1)), Vector((s*.12,-.12,-1))
            if walk:
                upper.y = vector(sample,side+"UpperArm",side+"LowerArm").y*.76
                lower.y = vector(sample,side+"LowerArm",side+"Hand").y*.82-.1
                thigh = vector(sample,side+"UpperLeg",side+"LowerLeg")
                shin = vector(sample,side+"LowerLeg",side+"Foot")
                thigh.x, shin.x = s*.04, s*.034
                aim(side+"UpperLeg",thigh)
                aim(side+"LowerLeg",shin)
                toes = vector(sample,side+"Foot",side+"Toes")
                angle = .8 + .65*(atan2(-toes.z,-toes.y)-.99)
                aim(side+"Foot",(0,-cos(angle),-sin(angle)))
            if s < 0:
                upper = upper.lerp(Vector((-.17,-.32,-.94)),reach)
                lower = lower.lerp(Vector((.38,-.74,.55)),reach)
            aim(side+"UpperArm",upper)
            aim(side+"LowerArm",lower)
            wrist = lower.lerp(Vector((.42,-.20,.88)),reach) if s < 0 else lower
            aim(side+"Hand",wrist)
        pitch("Right_Fingers", -44*reach)
        pitch("Right_Thumb", 20*reach)
        bpy.context.view_layer.update()
        if walk:
            floor_z = min(corner[2] for corner in hero.evaluated_get(bpy.context.evaluated_depsgraph_get()).bound_box)
            hips = rig.pose.bones["Hips"]
            hips.location = hips.bone.matrix_local.to_quaternion().inverted() @ Vector(((sample["Hips"].y+.012)*1.05,0,-floor_z))
        for pose in rig.pose.bones:
            if pose.name != "PhoneGrip":
                pose.keyframe_insert("rotation_quaternion",frame=frame)
        rig.pose.bones["Hips"].keyframe_insert("location",frame=frame)

rig.animation_data.action = clips[0]
scene.frame_set(1)
bpy.ops.object.select_all(action="DESELECT")
for obj in (rig,hero):
    obj.select_set(True)
bpy.context.view_layer.objects.active = rig
hero.data.calc_loop_triangles()
counts = Counter(len(p.vertices) for p in hero.data.polygons)
summary = {"faces":sum(counts.values()), "quads":counts[4], "triangles":len(hero.data.loop_triangles),
           "unweighted_vertices":sum(not any(g.group < len(groups) for g in v.groups) for v in hero.data.vertices)}
assert summary["triangles"] < 15000 and summary["unweighted_vertices"] == 0, summary
(SOURCE/"mesh-check.json").write_text(json.dumps(summary,indent=2)+"\n")
bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE/"YunaLow.blend"),compress=True)
bpy.ops.export_scene.fbx(filepath=str(DEST/"YunaLow.fbx"),use_selection=True,object_types={"ARMATURE","MESH"},
    add_leaf_bones=False,apply_scale_options="FBX_SCALE_ALL",axis_forward="-Z",axis_up="Y",
    bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=.2,
    mesh_smooth_type="FACE",path_mode="STRIP")
print("YUNA_LOW", summary)
