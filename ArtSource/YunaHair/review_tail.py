"""Validate the staged graft and render the Blender review views."""

import argparse
from collections import defaultdict
import json
from math import radians
from pathlib import Path
import sys

import bpy
from mathutils import Quaternion, Vector
from mathutils.bvhtree import BVHTree
import numpy as np


CLIPS = {"Yuna_Idle": 73, "Yuna_Walk": 29, "Yuna_Inspect": 49}
# LastTrain.PoseSeatedYuna local rotation offsets.
SEATED = {
    "Hips": (4, 0, 0), "Chest": (10, 0, -3), "Head": (20, 6, 6), "Tail": (-30, 0, 6),
    "Left_UpperLeg": (-80, 0, -5), "Right_UpperLeg": (-75, 0, 5),
    "Left_LowerLeg": (74, 0, 0), "Right_LowerLeg": (69, 0, 0),
    "Left_Foot": (8, 0, 0), "Right_Foot": (6, 0, 0),
    "Left_UpperArm": (-26, 0, 20), "Right_UpperArm": (-22, 0, -20),
    "Left_LowerArm": (-34, 18, 6), "Right_LowerArm": (-30, -16, -6),
    "Left_Hand": (8, 0, -8), "Right_Hand": (8, 0, 8),
}


def weights_for(body, rig, vertices):
    names = {group.index: group.name for group in body.vertex_groups if group.name in rig.data.bones}
    return [
        {names[group.group]: group.weight for group in body.data.vertices[index].groups
         if group.group in names and group.weight > 0.0}
        for index in sorted(vertices)
    ]


def weight_stats(weights):
    maximum_error = max(abs(sum(w.values()) - 1) for w in weights)
    assert maximum_error < 1e-6 and all(1 <= len(w) <= 4 for w in weights)
    return {
        "vertices": len(weights), "unweighted": sum(not w for w in weights),
        "max_influences": max(map(len, weights)), "max_normalization_error": maximum_error,
    }


def tail_components(faces, tail):
    adjacent = defaultdict(list)
    for index in tail:
        face = faces[index]
        for a, b in zip(face, face[1:] + face[:1]):
            adjacent[tuple(sorted((a, b)))].append(index)
    assert all(len(indices) == 2 for indices in adjacent.values()), "Tail has an open or overconnected edge"
    components = []
    remaining = set(tail)
    while remaining:
        head = min(remaining)
        remaining.remove(head)
        component = [head]
        for index in component:
            face = faces[index]
            for a, b in zip(face, face[1:] + face[:1]):
                for neighbor in adjacent[tuple(sorted((a, b)))]:
                    if neighbor in remaining:
                        remaining.remove(neighbor)
                        component.append(neighbor)
        components.append([faces[index] for index in component])
    return components


def verify_pose(body, components, crown, torso, tail_vertices):
    bpy.context.view_layer.update()
    evaluated = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    points = [vertex.co.copy() for vertex in evaluated.data.vertices]
    tail = [BVHTree.FromPolygons(points, faces) for faces in components]
    head = BVHTree.FromPolygons(points, crown)
    back = BVHTree.FromPolygons(points, torso)
    # Test contact from the crown to the tie, sweep and each tress.
    surfaces = [head, *tail]
    connected = [0]
    for index in connected:
        for neighbor in range(1, len(surfaces)):
            if neighbor not in connected and surfaces[index].overlap(surfaces[neighbor]):
                connected.append(neighbor)
    assert len(connected) == len(surfaces), "A tail component lost its attachment"
    assert not any(component.overlap(back) for component in tail), "Tail intersects body"
    return min(back.find_nearest(points[index])[3] for index in tail_vertices)


def set_seated(rig, scene):
    rig.animation_data.action = bpy.data.actions["Yuna_Idle"]
    scene.frame_set(1)
    initial = {bone.name: bone.matrix_basis.copy() for bone in rig.pose.bones}
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis = initial[bone.name]
    for name, angles in SEATED.items():
        x, y, z = map(radians, angles)
        offset = Quaternion((0, 1, 0), y) @ Quaternion((1, 0, 0), x) @ Quaternion((0, 0, 1), z)
        rig.pose.bones[name].rotation_quaternion @= offset


def verify_blend(body, rig, tail_faces):
    mesh = body.data
    faces = [list(face.vertices) for face in mesh.polygons]
    tail_vertices = {i for j in tail_faces for i in faces[j]}
    weights = weights_for(body, rig, tail_vertices)
    tail_stats = weight_stats(weights)
    assert all(set(weight) <= {"Head", "Tail"} for weight in weights)
    tail_stats["head_only_vertices"] = sum(weight == {"Head": 1.0} for weight in weights)
    tail_stats["mixed_vertices"] = sum(len(weight) == 2 for weight in weights)
    tail_stats["max_tail_weight"] = max(weight.get("Tail", 0.0) for weight in weights)

    components = tail_components(faces, tail_faces)
    head, torso = [], []
    for index, face in enumerate(faces):
        if index not in tail_faces:
            region = head if min(mesh.vertices[i].co.z for i in face) >= 1.455 else torso
            region.append(face)
    scene = bpy.context.scene
    motions = {}
    for name, frames in CLIPS.items():
        rig.animation_data.action = bpy.data.actions[name]
        clearance = []
        for frame in range(1, frames + 1):
            scene.frame_set(frame)
            clearance.append(verify_pose(body, components, head, torso, tail_vertices))
        motions[name] = {"frames": frames, "min_vertex_to_body_m": round(min(clearance), 4)}
    set_seated(rig, scene)
    motions["Seated (Blender recreation)"] = {
        "frames": 1,
        "min_vertex_to_body_m": round(verify_pose(body, components, head, torso, tail_vertices), 4),
    }
    return {"tail_weights": tail_stats, "tail_surface_components": len(components), "pose_checks": motions}


def read_fbx(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path), use_image_search=False)
    scene = bpy.context.scene
    rig, = [obj for obj in scene.objects if obj.type == "ARMATURE"]
    body, = [obj for obj in scene.objects if obj.type == "MESH"]
    mesh = body.data
    mesh.calc_loop_triangles()
    structure = {
        "bones": {bone.name: bone.parent.name if bone.parent else None for bone in rig.data.bones},
        "morphs": list(mesh.shape_keys.key_blocks.keys()),
        "actions": {a.name: list(a.frame_range) for a in bpy.data.actions},
        "materials": len(mesh.materials),
        "uv_maps": len(mesh.uv_layers),
    }
    poses = []
    for name, frames in CLIPS.items():
        action = bpy.data.actions[f"YunaRig|YunaRig|{name}"]
        rig.animation_data.action = action
        for frame in range(1, frames + 1):
            scene.frame_set(frame)
            poses.append([[list(row) for row in bone.matrix] for bone in rig.pose.bones])
    atlas = bpy.data.images.load(str(path.with_name("YunaAtlas.png")), check_existing=False)
    width, height = atlas.size
    pixels = np.empty(width * height * 4, np.float32)
    atlas.pixels.foreach_get(pixels)
    return structure, np.array(poses), weight_stats(weights_for(body, rig, range(len(mesh.vertices)))), len(mesh.loop_triangles), pixels.reshape(height, width, 4)


def verify_export(stage, baseline, graft):
    old, old_poses, _, old_triangles, old_atlas = read_fbx(baseline)
    updated, poses, weights, triangles, atlas = read_fbx(stage / "YunaLow.fbx")
    assert old == updated, "FBX rig hierarchy, clips, morphs, materials or UV count changed"
    assert old_triangles == 13272 and triangles == graft["triangles"]
    max_pose_delta = float(np.max(np.abs(old_poses - poses)))
    assert max_pose_delta < 1e-6, "FBX armature motion changed"

    x0, y0, x1, y1 = graft["atlas_tile_px"]
    height = atlas.shape[0]
    assert old_atlas.shape == atlas.shape
    changed = np.any(old_atlas != atlas, axis=2)
    tile_changed = changed[height - y1:height - y0, x0:x1]
    assert 0 < tile_changed.sum() == changed.sum(), "Atlas changed outside the tile"
    return {
        "triangles": triangles, "bone_count": len(updated["bones"]), "bone_parents": updated["bones"],
        "materials": updated["materials"], "uv_maps": updated["uv_maps"], "morphs": updated["morphs"],
        "clips": [name.removeprefix("YunaRig|") for name in updated["actions"] if name.startswith("YunaRig|")],
        "max_animation_matrix_delta": max_pose_delta, "weights": weights,
        "atlas_pixels_changed_outside_tile": int(changed.sum() - tile_changed.sum()),
    }


def point_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def render_views(rig, scene, output):
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 12
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 650
    scene.render.resolution_y = 780
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.view_settings.view_transform = "AgX"
    scene.view_settings.exposure = -.48
    world = bpy.data.worlds.new("Review studio")
    world.use_nodes = True
    scene.world = world
    world.node_tree.nodes["Background"].inputs[0].default_value = (.23, .25, .29, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = .62
    for name, position, power, size in (
        ("Key", (-2, -3, 3), 440, 2.8),
        ("Fill", (2.8, -1.1, 1.8), 250, 2.9),
        ("Rim", (.1, 2.6, 2.3), 380, 2.5),
    ):
        lamp = bpy.data.lights.new(name, "AREA")
        lamp.energy, lamp.size = power, size
        obj = bpy.data.objects.new(name, lamp)
        obj.location = position
        scene.collection.objects.link(obj)
        point_at(obj, (0, 0, 1))
    data = bpy.data.cameras.new("Review camera")
    data.type = "ORTHO"
    camera = bpy.data.objects.new("Review camera", data)
    scene.collection.objects.link(camera)
    scene.camera = camera
    for name, action, frame, view, target, scale in (
        ("Front", "Idle", 1, (0, -3, 0), (0, .06, 1.35), 1.04),
        ("Side", "Idle", 1, (3, 0, 0), (0, .10, 1.35), 1.04),
        ("Back", "Idle", 1, (0, 3, 0), (0, .15, 1.35), 1.04),
        ("ThreeQuarter", "Idle", 1, (-2, -3, .18), (0, .08, 1.35), 1.04),
        ("Crown", "Idle", 1, (-2.8, 1.7, .75), (0, .053, 1.609), .34),
        ("Walk", "Walk", 9, (3, .78, .12), (0, .03, .87), 1.91),
        ("Inspect", "Inspect", 42, (3, -.9, .15), (0, .02, 1.25), 1.22),
        ("Seated", None, 1, (3, -.22, .12), (0, .08, 1.11), 1.39),
    ):
        if action is None:
            set_seated(rig, scene)
        else:
            rig.animation_data.action = bpy.data.actions["Yuna_" + action]
            scene.frame_set(frame)
        camera.location = Vector(target) + Vector(view)
        point_at(camera, target)
        data.ortho_scale = scale
        scene.render.filepath = str(output / (name + ".png"))
        bpy.ops.render.render(write_still=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", type=Path, required=True)
    parser.add_argument("--baseline-fbx", type=Path, required=True)
    parser.add_argument("--review", type=Path, required=True)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    stage, output = args.stage.resolve(), args.review.resolve()
    output.mkdir(parents=True, exist_ok=True)
    graft = json.loads((stage / "graft.json").read_text())
    export = verify_export(stage, args.baseline_fbx.resolve(), graft)
    bpy.ops.wm.open_mainfile(filepath=str(stage / "YunaTail.blend"))
    rig = bpy.data.objects["YunaRig"]
    body = bpy.data.objects["YunaLowMesh"]
    poses = verify_blend(body, rig, set(graft.pop("tail_faces")))
    report = {**graft, **poses, "fbx_round_trip": export}
    (output / "Verification.json").write_text(json.dumps(report, indent=2) + "\n")
    print("YUNA_QA", json.dumps(report))
    render_views(rig, bpy.context.scene, output)


if __name__ == "__main__":
    main()
