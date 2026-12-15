"""Fit Charakuru's modular hair to the Last Train YunaLow rig and stage Unity assets."""

import argparse
from pathlib import Path
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

from integrate_hair import (
    GUTTER, TILE, pixels, select_components, smoothstep, verify_retained_mesh,
    verify_tile_available,
)


SOURCE = HERE.parent / "YunaModular/Yuna_Modular_FINAL.glb"
BASE_BLEND = HERE / "YunaTail-Juicy.blend"
OLD_TAIL = {684: 1388, 1388: 67, 7025: 124, 7121: 72}
HEAD_COMPONENT = {322: 1899}
SWATCH_WIDTH = 16


def import_hair(path):
    previous = set(bpy.context.scene.objects)
    bpy.ops.import_scene.gltf(filepath=str(path))
    imported = set(bpy.context.scene.objects) - previous
    hair = next(obj for obj in imported if obj.name == "03_Hair_Ponytail")
    texture = next(node.image for node in hair.active_material.node_tree.nodes
                   if node.type == "TEX_IMAGE")
    mesh = bmesh.new()
    mesh.from_mesh(hair.data)
    transform = hair.matrix_world.copy()
    tail_weights = {}
    for vertex in mesh.verts:
        x, y, z = transform @ vertex.co
        fringe = smoothstep(.028, -.046, y)
        tail = smoothstep(.107, .177, y) * (1 - smoothstep(1.48, 1.68, z))
        clearance = .025 * tail
        vertex.co = (1.03 * x, y - .046 - .014 * fringe + clearance,
                     z - .019 - .010 * fringe)
        tail_weights[vertex] = .36 * tail
    for obj in imported:
        bpy.data.objects.remove(obj, do_unlink=True)
    return mesh, texture, tail_weights


def remove_old_hair(mesh):
    tail = select_components(mesh, OLD_TAIL)
    head = select_components(mesh, HEAD_COMPONENT)
    trim = []
    for face in head:
        x, y, z = face.calc_center_median()
        temple_width = .057 if z < 1.46 else .067
        if (z > 1.569 or (z > 1.528 and y < -.107 + .37 * abs(x))
                or (abs(x) > temple_width and y < -.018)
                or (z > 1.454 and y > .013)):
            trim.append(face)
    bmesh.ops.delete(mesh, geom=tail + trim, context="FACES")
    return len(tail), len(trim)


def stage_atlas(atlas, texture, output):
    width, height = atlas.size
    x0, y0, x1, y1 = TILE
    tile_width = x1 - x0 - SWATCH_WIDTH - 2 * GUTTER
    tile_height = y1 - y0 - 2 * GUTTER
    texture.scale(tile_width, tile_height)
    hair_pixels = pixels(texture).reshape(tile_height, tile_width, 4)
    result = pixels(atlas).reshape(height, width, 4)
    result[height - y1:height - y0, x0:x1 - SWATCH_WIDTH, :3] = np.pad(
        hair_pixels[:, :, :3], ((GUTTER, GUTTER), (GUTTER, GUTTER), (0, 0)), mode="edge")
    # Match the original atlas's bright cheek tone on the skin beneath the fringe.
    result[height - y1:height - y0, x1 - SWATCH_WIDTH:x1, :3] = (.981, .874, .882)
    baked = bpy.data.images.new("YunaAtlas.png", width, height, alpha=False)
    result[:, :, 3] = 1
    baked.pixels.foreach_set(result.ravel())
    baked.filepath_raw = str(output)
    baked.file_format = "PNG"
    baked.save()
    baked.pack()
    return baked


def graft(body, hair, tail_weights, atlas_size):
    original = body.data
    mesh = bmesh.new()
    mesh.from_mesh(original)
    source_vertex = mesh.verts.layers.int.new("original_vertex")
    source_face = mesh.faces.layers.int.new("original_face")
    for vertex in mesh.verts:
        vertex[source_vertex] = vertex.index + 1
    for face in mesh.faces:
        face[source_face] = face.index + 1
    tail_removed, crown_removed = remove_old_hair(mesh)
    uv = mesh.loops.layers.uv.active
    verify_tile_available(mesh, uv, *atlas_size)
    deform = mesh.verts.layers.deform.active
    head = body.vertex_groups["Head"].index
    tail = body.vertex_groups["Tail"].index
    part = body.vertex_groups["Part · Ponytail"].index

    def set_weights(vertex, tail_weight=0.0):
        for shape in mesh.verts.layers.shape.values():
            vertex[shape] = vertex.co
        vertex[deform][head] = 1 - tail_weight
        if tail_weight:
            vertex[deform][tail] = tail_weight
            vertex[deform][part] = 1.0

    width, height = atlas_size
    x0, y0, x1, y1 = TILE
    u_span = x1 - x0 - SWATCH_WIDTH - 2 * GUTTER
    v_span = y1 - y0 - 2 * GUTTER
    hair_uv = hair.loops.layers.uv.active
    new_verts = {}
    for source in hair.verts:
        vertex = mesh.verts.new(source.co)
        new_verts[source] = vertex
        set_weights(vertex, tail_weights[source])
    for source in hair.faces:
        face = mesh.faces.new([new_verts[loop.vert] for loop in source.loops])
        face.smooth = True
        source_uv = {new_verts[loop.vert]: loop[hair_uv].uv for loop in source.loops}
        for loop in face.loops:
            u, v = source_uv[loop.vert]
            assert -.001 <= u <= 1.001 and -.001 <= v <= 1.001, (u, v)
            loop[uv].uv = ((x0 + GUTTER + u * u_span) / width,
                           1 - (y1 - GUTTER - v * v_span) / height)

    # Close the head under the modular cap where the baked-in fringe was removed.
    scalp = bmesh.ops.create_uvsphere(mesh, u_segments=32, v_segments=20, radius=1)["verts"]
    for vertex in scalp:
        x, y, z = vertex.co
        depth = .093 if y < 0 else .072
        vertex.co = Vector((x * .077, y * depth - .008, z * .098 + 1.558))
        set_weights(vertex)
    swatch = ((x1 - SWATCH_WIDTH / 2) / width, 1 - (y0 + y1) / (2 * height))
    for face in {face for vertex in scalp for face in vertex.link_faces}:
        face.smooth = True
        for loop in face.loops:
            loop[uv].uv = swatch

    mesh.normal_update()
    edited = original.copy()
    mesh.to_mesh(edited)
    mesh.free()
    vertex_map = [item.value - 1 for item in edited.attributes["original_vertex"].data]
    face_map = [item.value - 1 for item in edited.attributes["original_face"].data]
    verify_retained_mesh(original, edited, vertex_map, face_map)
    for name in ("original_vertex", "original_face"):
        edited.attributes.remove(edited.attributes[name])
    body.data = edited
    edited.calc_loop_triangles()
    print(f"Yuna modular hair: {tail_removed} tail faces and {crown_removed} fused hair faces "
          f"trimmed. Result: {len(edited.loop_triangles)} triangles.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, default=SOURCE)
    parser.add_argument("--stage", type=Path, required=True)
    script_args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    args = parser.parse_args(script_args)
    stage = args.stage.resolve()
    stage.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=str(BASE_BLEND))
    rig = bpy.data.objects["YunaRig"]
    body = bpy.data.objects["YunaLowMesh"]
    atlas_node = next(node for node in body.data.materials[0].node_tree.nodes
                      if node.type == "TEX_IMAGE")
    hair, texture, weights = import_hair(args.source.resolve())
    graft(body, hair, weights, atlas_node.image.size[:])
    hair.free()
    atlas_node.image = stage_atlas(atlas_node.image, texture, stage / "YunaAtlas.png")
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    body.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.wm.save_as_mainfile(filepath=str(stage / "YunaModularHair.blend"), compress=True)
    bpy.ops.export_scene.fbx(
        filepath=str(stage / "YunaLow.fbx"), use_selection=True,
        object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=.2, mesh_smooth_type="FACE", path_mode="STRIP",
    )


if __name__ == "__main__":
    main()
