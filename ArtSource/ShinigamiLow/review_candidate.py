import json
import math
import os
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parent
FBX = ROOT / "TripoCandidate.fbx"
REFERENCES = ROOT / "References"
REFERENCES.mkdir(parents=True, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(FBX), use_anim=False)
bpy.context.view_layer.update()

mesh_objects = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
if not mesh_objects:
    raise RuntimeError("FBX imported without mesh objects")

mins = Vector((math.inf, math.inf, math.inf))
maxs = Vector((-math.inf, -math.inf, -math.inf))
object_stats = []
total_polygons = 0
total_triangles = 0
polygon_type_counts = {"triangles": 0, "quads": 0, "ngons": 0}
for obj in mesh_objects:
    mesh = obj.data
    mesh.calc_loop_triangles()
    polygons = len(mesh.polygons)
    triangles = len(mesh.loop_triangles)
    total_polygons += polygons
    total_triangles += triangles
    for polygon in mesh.polygons:
        if len(polygon.vertices) == 3:
            polygon_type_counts["triangles"] += 1
        elif len(polygon.vertices) == 4:
            polygon_type_counts["quads"] += 1
        else:
            polygon_type_counts["ngons"] += 1
    object_stats.append({
        "object": obj.name,
        "polygons": polygons,
        "triangles": triangles,
        "vertices": len(mesh.vertices),
    })
    for corner in obj.bound_box:
        world_corner = obj.matrix_world @ Vector(corner)
        mins.x = min(mins.x, world_corner.x)
        mins.y = min(mins.y, world_corner.y)
        mins.z = min(mins.z, world_corner.z)
        maxs.x = max(maxs.x, world_corner.x)
        maxs.y = max(maxs.y, world_corner.y)
        maxs.z = max(maxs.z, world_corner.z)

center = (mins + maxs) * 0.5
dimensions = maxs - mins
stats = {
    "file": "TripoCandidate.fbx",
    "mesh_object_count": len(mesh_objects),
    "mesh_objects": object_stats,
    "polygon_count": total_polygons,
    "polygon_type_counts": polygon_type_counts,
    "triangulated_triangle_count": total_triangles,
    "vertex_count_sum": sum(len(obj.data.vertices) for obj in mesh_objects),
    "bounds_min": [round(v, 6) for v in mins],
    "bounds_max": [round(v, 6) for v in maxs],
    "dimensions": [round(v, 6) for v in dimensions],
    "center": [round(v, 6) for v in center],
    "texture_images": [
        {
            "name": image.name,
            "size": list(image.size[:]),
            "packed": bool(image.packed_file),
        }
        for image in bpy.data.images
    ],
    "blender_version": bpy.app.version_string,
}
(ROOT / "mesh-stats.json").write_text(json.dumps(stats, indent=2) + "\n")
print("SHINIGAMI_STATS=" + json.dumps(stats, sort_keys=True))

# Render four same-scale orthographic views of the exported candidate.
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.eevee.taa_render_samples = 96
scene.render.resolution_x = 1024
scene.render.resolution_y = 1024
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGB"
scene.render.film_transparent = False
scene.render.image_settings.color_depth = "8"
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - Medium High Contrast"

world = bpy.data.worlds.new("Shinigami Reference Background")
scene.world = world
background = world.node_tree.nodes.get("Background")
background.inputs[0].default_value = (0.72, 0.72, 0.72, 1.0)
background.inputs[1].default_value = 1.0

def add_area(name, location, energy, size, color):
    data = bpy.data.lights.new(name, type="AREA")
    data.energy = energy
    data.shape = "DISK"
    data.size = size
    data.color = color
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = location
    obj.rotation_euler = (center - obj.location).to_track_quat("-Z", "Y").to_euler()
    return obj

span = max(dimensions.x, dimensions.y, dimensions.z)
add_area("Key Softbox", center + Vector((span * 1.8, -span * 2.2, span * 2.4)), 420, span * 1.2, (1.0, 1.0, 1.0))
add_area("Fill Softbox", center + Vector((-span * 2.2, -span * 0.7, span * 0.9)), 180, span * 1.6, (0.86, 0.9, 1.0))
add_area("Rim Softbox", center + Vector((span * 0.7, span * 2.0, span * 1.6)), 220, span * 1.3, (1.0, 0.96, 0.9))

camera_data = bpy.data.cameras.new("Orthographic Reference Camera")
camera_data.type = "ORTHO"
camera_data.ortho_scale = max(dimensions.z * 1.12, dimensions.x * 1.2, dimensions.y * 1.2)
camera = bpy.data.objects.new("Orthographic Reference Camera", camera_data)
scene.collection.objects.link(camera)
scene.camera = camera
distance = span * 3.0
views = [
    ("front", Vector((distance, 0, 0))),
    ("right", Vector((0, -distance, 0))),
    ("back", Vector((-distance, 0, 0))),
    ("left", Vector((0, distance, 0))),
]
for label, offset in views:
    camera.location = center + offset
    camera.rotation_euler = (center - camera.location).to_track_quat("-Z", "Y").to_euler()
    scene.render.filepath = str(REFERENCES / (label + ".png"))
    bpy.ops.render.render(write_still=True)

