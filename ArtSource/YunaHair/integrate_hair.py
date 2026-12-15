"""Graft the existing Tripo ponytail onto YunaLow and stage the Unity assets."""

import argparse
from itertools import combinations
import json
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
import numpy as np


ROOT = Path(__file__).resolve().parent
BASELINE = ROOT.parent / "YunaLow" / "YunaLow.blend"
DEST = ROOT.parents[1] / "Assets/_Game/Art/YunaLow"
# Atlas pixels, measured from the upper left. This room comes from the removed tail.
TILE = (615, 754, 878, 957)
GUTTER = 8
REPAIR_STRIP = 24
SILVER = np.array([218, 207, 202]) / 255


def face_components(mesh):
    unseen = set(mesh.faces)
    for first in mesh.faces:
        if first not in unseen:
            continue
        unseen.remove(first)
        faces = [first]
        for face in faces:
            for edge in face.edges:
                for neighbor in edge.link_faces:
                    if neighbor in unseen:
                        unseen.remove(neighbor)
                        faces.append(neighbor)
        yield faces


def select_components(mesh, expected):
    mesh.faces.index_update()
    components = {faces[0].index: faces for faces in face_components(mesh)}
    for first, count in expected.items():
        if first not in components or len(components[first]) != count:
            raise ValueError(f"Source topology changed near face {first}")
    return [face for first in expected for face in components[first]]


def smoothstep(start, end, x):
    t = min(1.0, max(0.0, (x - start) / (end - start)))
    return t * t * (3.0 - 2.0 * t)


def crown_fit(point):
    x, y, z = point
    # Seat the tie into the existing crown. Give the hanging locks room to swing at the back.
    clearance = .075 * (1.0 - smoothstep(.12, .83, z))
    lift = .019 * smoothstep(.82, .95, z) - .012 * smoothstep(.965, 1.0, z)
    return Vector((.69 * x, .68 * y + .075 + clearance, .80 * z + .927 + lift))


def tail_weight(source_height):
    # Keep the root rigid with the crown and limit how far the long tips swing
    # forward during the seated Tail rotation.
    upper_blend = 1.0 - smoothstep(.60, .87, source_height)
    return (.34 + .12 * smoothstep(.12, .43, source_height)) * upper_blend


def smooth_root_fold(mesh):
    center = Vector((0, .155, 1.661))
    strengths = {
        vertex: (1.0 - smoothstep(.035, .106, (vertex.co - center).length))
        * smoothstep(.084, .133, vertex.co.y)
        for vertex in mesh.verts if vertex.co.y > .084 and (vertex.co - center).length < .106
    }
    # Relax the reconstructed fold into the sweep and preserve the tie and lower locks.
    for factor in (.53, .53, .53, .42, .42, -.36, .38, -.29):
        positions = {}
        for vertex, strength in strengths.items():
            neighbors = [edge.other_vert(vertex).co for edge in vertex.link_edges]
            average = sum(neighbors, Vector()) / len(neighbors)
            positions[vertex] = vertex.co + (average - vertex.co) * strength * factor
        for vertex, position in positions.items():
            vertex.co = position


def fill_tail_holes(mesh, repair):
    # Fill source boundary loops. The tie also has an open front ring, buried against the crown.
    boundary = [edge for edge in mesh.edges if edge.is_boundary]
    patched = bmesh.ops.holes_fill(mesh, edges=boundary, sides=32)["faces"]
    for face in patched:
        face.smooth = True
        face[repair] = 1
    # These loops cross existing diagonals. Use independent centers for their fans.
    bmesh.ops.poke(mesh, faces=patched)
    bmesh.ops.recalc_face_normals(mesh, faces=list(mesh.faces))


def repair_tail(mesh):
    repair = mesh.faces.layers.int.new("tail_repair")
    for edge in sorted(mesh.edges, key=lambda item: (-item.calc_length(), item.index)):
        faces = list(edge.link_faces)
        if len(faces) <= 2:
            continue
        winding = {loop.face: loop.vert for loop in edge.link_loops}
        keep = max(combinations(faces, 2), key=lambda pair: (
            winding[pair[0]] != winding[pair[1]],
            pair[0].normal.dot(pair[1].normal),
            sum(face.calc_area() for face in pair),
        ))
        for face in faces:
            if face not in keep:
                mesh.faces.remove(face)
    for edge in list(mesh.edges):
        if edge.is_wire:
            mesh.edges.remove(edge)
    for vertex in list(mesh.verts):
        if not vertex.link_edges:
            mesh.verts.remove(vertex)
    fill_tail_holes(mesh, repair)
    # Tripo's root fold contains a twisted strip that defeats normal recalculation.
    twisted = {face for edge in mesh.edges if edge.is_manifold and not edge.is_contiguous
               for face in edge.link_faces}
    bmesh.ops.delete(mesh, geom=list(twisted), context="FACES")
    fill_tail_holes(mesh, repair)
    return {
        "open_edges": sum(edge.is_boundary for edge in mesh.edges),
        "overconnected_edges": sum(len(edge.link_faces) > 2 for edge in mesh.edges),
        "inconsistent_winding_edges": sum(edge.is_manifold and not edge.is_contiguous for edge in mesh.edges),
        "degenerate_faces": sum(face.calc_area() < 1e-10 for face in mesh.faces),
    }


def extract_tail():
    before = set(bpy.context.scene.objects)
    bpy.ops.import_scene.fbx(filepath=str(ROOT / "YunaHair-Tripo.fbx"))
    imported = set(bpy.context.scene.objects) - before
    hair, = [obj for obj in imported if obj.type == "MESH"]
    texture = next(node.image for node in hair.data.materials[0].node_tree.nodes if node.type == "TEX_IMAGE")
    mesh = bmesh.new()
    mesh.from_mesh(hair.data)
    # The tie, main sweep and two long tresses are edge-connected components.
    keep = set(select_components(mesh, {190: 124, 208: 1337, 281: 67, 501: 72}))
    loose_tress = {vertex.index for face in select_components(mesh, {281: 67}) for vertex in face.verts}
    transform = Matrix.Rotation(-np.pi / 2, 4, "Z") @ hair.matrix_world
    weight = mesh.verts.layers.float.new("tail_weight")
    for vertex in mesh.verts:
        source = transform @ vertex.co
        vertex.co = crown_fit(source)
        if vertex.index in loose_tress:
            # Bury the left tress's cut upper end inside the main sweep.
            blend = smoothstep(.42, .62, source.z)
            vertex.co += blend * Vector((.022, .007, .036))
            source.z += blend * .036 / .80
        vertex[weight] = tail_weight(source.z)
    bmesh.ops.delete(mesh, geom=[face for face in mesh.faces if face not in keep], context="FACES")
    mesh.normal_update()
    quality = repair_tail(mesh)
    smooth_root_fold(mesh)
    assert not any(quality.values()) and all(face.calc_area() >= 1e-10 for face in mesh.faces), quality
    for obj in imported:
        bpy.data.objects.remove(obj, do_unlink=True)
    return mesh, texture, quality


def atlas_uv(uv, width, height):
    x0, y0, x1, y1 = TILE
    u = (x0 + GUTTER + uv.x * (x1 - x0 - 2 * GUTTER - REPAIR_STRIP)) / width
    v = 1.0 - (y1 - GUTTER - uv.y * (y1 - y0 - 2 * GUTTER)) / height
    return u, v


def repair_uv(corner, width, height):
    _, y0, x1, y1 = TILE
    # The new cap triangles share a flat silver swatch with its own mip gutter.
    x, y = ((-2, -2), (2, -2), (0, 2))[corner]
    return (x1 - REPAIR_STRIP / 2 + x) / width, 1 - ((y0 + y1) / 2 + y) / height


def verify_tile_available(mesh, uv, width, height):
    x0, y0, x1, y1 = TILE
    guard = 8
    for face in mesh.faces:
        points = [Vector((loop[uv].uv.x * width, (1.0 - loop[uv].uv.y) * height)) for loop in face.loops]
        # Separating-axis test against the padded tile. Tripo's UV faces are triangulated
        # as a fan here to test concave UV quads conservatively as well.
        for idx in range(1, len(points) - 1):
            triangle = (points[0], points[idx], points[idx + 1])
            axes = [Vector((1, 0)), Vector((0, 1))]
            for a, b in zip(triangle, triangle[1:] + triangle[:1]):
                axes.append(Vector((b.y - a.y, a.x - b.x)))
            corners = [Vector((x, y)) for x in (x0 - guard, x1 + guard) for y in (y0 - guard, y1 + guard)]
            for axis in axes:
                poly = [point.dot(axis) for point in triangle]
                tile = [point.dot(axis) for point in corners]
                if max(poly) < min(tile) or max(tile) < min(poly):
                    break
            else:
                raise ValueError(f"Atlas tile overlaps retained UV face {face.index}")


def graft(body, tail, atlas_size):
    original = body.data
    mesh = bmesh.new()
    mesh.from_mesh(original)
    source_index = mesh.verts.layers.int.new("original_vertex")
    source_face = mesh.faces.layers.int.new("original_face")
    for vertex in mesh.verts:
        vertex[source_index] = vertex.index + 1
    for face in mesh.faces:
        face[source_face] = face.index + 1
    old_tail = select_components(mesh, {684: 797, 698: 81})
    removed = sum(len(face.verts) - 2 for face in old_tail)
    bmesh.ops.delete(mesh, geom=old_tail, context="FACES")

    uv = mesh.loops.layers.uv.active
    verify_tile_available(mesh, uv, *atlas_size)
    tail_uv = tail.loops.layers.uv.active
    repair = tail.faces.layers.int["tail_repair"]
    tail_weight_layer = tail.verts.layers.float["tail_weight"]
    weights = mesh.verts.layers.deform.active
    head_id = body.vertex_groups["Head"].index
    tail_id = body.vertex_groups["Tail"].index
    part_id = body.vertex_groups["Part · Ponytail"].index
    new_vertices = {}
    for source in tail.verts:
        vertex = mesh.verts.new(source.co)
        for layer in mesh.verts.layers.shape.values():
            vertex[layer] = source.co
        weight = source[tail_weight_layer]
        vertex[weights][head_id] = 1.0 - weight
        if weight:
            vertex[weights][tail_id] = weight
        vertex[weights][part_id] = 1.0
        new_vertices[source] = vertex
    for source in tail.faces:
        face = mesh.faces.new([new_vertices[vertex] for vertex in source.verts])
        face.smooth = True
        source_uv = {loop.vert: loop[tail_uv].uv for loop in source.loops}
        for corner, (loop, vertex) in enumerate(zip(face.loops, source.verts)):
            loop[uv].uv = (repair_uv(corner, *atlas_size) if source[repair]
                           else atlas_uv(source_uv[vertex], *atlas_size))

    edited = original.copy()
    mesh.to_mesh(edited)
    mesh.free()
    vertex_map = [item.value - 1 for item in edited.attributes["original_vertex"].data]
    face_map = [item.value - 1 for item in edited.attributes["original_face"].data]
    verify_retained_mesh(original, edited, vertex_map, face_map)
    for name in ("original_vertex", "original_face"):
        edited.attributes.remove(edited.attributes[name])
    body.data = edited
    return removed, [index for index, old_index in enumerate(face_map) if old_index < 0]


def verify_retained_mesh(original, edited, vertex_map, face_map):
    assert list(original.shape_keys.key_blocks.keys()) == list(edited.shape_keys.key_blocks.keys())
    for key in edited.shape_keys.key_blocks:
        before = original.shape_keys.key_blocks[key.name]
        for vertex, old_index in zip(edited.vertices, vertex_map):
            expected = before.data[old_index].co if old_index >= 0 else vertex.co
            assert (key.data[vertex.index].co - expected).length < 1e-7, key.name

    for vertex, old_index in zip(edited.vertices, vertex_map):
        if old_index < 0:
            continue
        old = original.vertices[old_index]
        assert vertex.co == old.co
        assert {g.group: g.weight for g in vertex.groups} == {g.group: g.weight for g in old.groups}

    normals = [(0, 0, 0)] * len(edited.loops)
    for face, old_index in zip(edited.polygons, face_map):
        if old_index < 0:
            continue
        old = original.polygons[old_index]
        assert face.material_index == old.material_index and face.use_smooth == old.use_smooth
        assert len(old.vertices) == len(face.vertices)
        old_loops = {original.loops[index].vertex_index: index for index in old.loop_indices}
        for index in face.loop_indices:
            old_loop = old_loops[vertex_map[edited.loops[index].vertex_index]]
            assert edited.uv_layers.active.uv[index].vector == original.uv_layers.active.uv[old_loop].vector
            normals[index] = original.corner_normals[old_loop].vector[:]
    edited.normals_split_custom_set(normals)
    for face, old_index in zip(edited.polygons, face_map):
        if old_index >= 0:
            for index in face.loop_indices:
                assert edited.corner_normals[index].vector.dot(Vector(normals[index])) > .9999


def pixels(image):
    width, height = image.size
    array = np.empty(width * height * 4, dtype=np.float32)
    image.pixels.foreach_get(array)
    return array.reshape(height, width, 4)


def bake_atlas(material, candidate, output):
    node = next(node for node in material.node_tree.nodes if node.type == "TEX_IMAGE")
    atlas = node.image
    width, height = atlas.size
    original = pixels(atlas)
    result = original.copy()
    source = pixels(candidate)[:, :, :3]
    x0, y0, x1, y1 = TILE

    # Resample the full source UV square with clamped gutters and a silver grade
    # sampled from the legacy tail and tie in Yuna's original atlas.
    nx, ny = x1 - x0 - 2 * GUTTER - REPAIR_STRIP, y1 - y0 - 2 * GUTTER
    sx = np.clip((np.arange(x1 - x0 - REPAIR_STRIP) - GUTTER + .5) / nx * source.shape[1] - .5, 0, source.shape[1] - 1)
    sy = np.clip((np.arange(y1 - y0) - GUTTER + .5) / ny * source.shape[0] - .5, 0, source.shape[0] - 1)
    # A box filter integrates the source texels represented by one output pixel.
    rgb = np.zeros((len(sy), len(sx), 3), dtype=np.float32)
    for offset_y in (-.375, -.125, .125, .375):
        yy = np.clip(np.rint(sy + offset_y * source.shape[0] / ny).astype(int), 0, source.shape[0] - 1)
        for offset_x in (-.375, -.125, .125, .375):
            xx = np.clip(np.rint(sx + offset_x * source.shape[1] / nx).astype(int), 0, source.shape[1] - 1)
            rgb += source[yy[:, None], xx[None, :]] / 16
    luminance = rgb @ np.array([.2126, .7152, .0722])
    result[height - y1:height - y0, x0:x1 - REPAIR_STRIP, :3] = np.clip(
        SILVER + .56 * (luminance[:, :, None] - .745), .52, .99
    )
    result[height - y1:height - y0, x1 - REPAIR_STRIP:x1, :3] = SILVER
    assert result.shape == original.shape
    baked = bpy.data.images.new("YunaAtlas.png", width, height, alpha=False)
    baked.pixels.foreach_set(result.ravel())
    baked.filepath_raw = str(output)
    baked.file_format = "PNG"
    baked.save()
    baked.pack()
    baked.filepath = "//../../Assets/_Game/Art/YunaLow/YunaAtlas.png"
    node.image = baked


def save_blend_and_fbx(rig, body, output):
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.object.select_all(action="DESELECT")
    for obj in (rig, body):
        obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.wm.save_as_mainfile(filepath=str(output / "YunaTail.blend"), compress=True, relative_remap=False)
    bpy.ops.export_scene.fbx(
        filepath=str(output / "YunaLow.fbx"), use_selection=True, object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=.2,
        mesh_smooth_type="FACE", path_mode="STRIP",
    )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", type=Path, required=True)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
    output = args.stage.resolve()
    if output == DEST or output == BASELINE.parent:
        parser.error("Stage to a separate directory")
    output.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=str(BASELINE))
    rig = bpy.data.objects["YunaRig"]
    body = bpy.data.objects["YunaLowMesh"]
    atlas = next(node.image for node in body.data.materials[0].node_tree.nodes if node.type == "TEX_IMAGE")
    tail, candidate, quality = extract_tail()
    tail_triangles = sum(len(face.verts) - 2 for face in tail.faces)
    removed, tail_faces = graft(body, tail, atlas.size[:])
    tail.free()
    bake_atlas(body.data.materials[0], candidate, output / "YunaAtlas.png")
    body.data.calc_loop_triangles()
    summary = {
        "triangles": len(body.data.loop_triangles),
        "removed_triangles": removed,
        "tail_triangles": tail_triangles,
        "tail_topology": quality,
        "tail_faces": tail_faces,
        "atlas_tile_px": TILE,
    }
    assert summary["triangles"] == 13272 - removed + tail_triangles < 15000
    assert len(body.data.materials) == len(body.data.uv_layers) == 1
    save_blend_and_fbx(rig, body, output)
    (output / "graft.json").write_text(json.dumps(summary, indent=2) + "\n")
    print("YUNA_TAIL", {key: value for key, value in summary.items() if key != "tail_faces"})


if __name__ == "__main__":
    main()
