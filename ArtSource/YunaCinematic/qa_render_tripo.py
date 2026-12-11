"""Render consistent orthographic checks of the imported Tripo FBX scene."""
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
OUTPUT = ROOT / "QA_Renders"
OUTPUT.mkdir(exist_ok=True)
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x = 900
scene.render.resolution_y = 1200
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.film_transparent = False
scene.view_settings.view_transform = "AgX"
scene.render.image_settings.color_mode = "RGBA"

world = bpy.data.worlds.new("QA World") if not scene.world else scene.world
scene.world = world
world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.19, 0.20, 0.24, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.45

for obj in list(scene.objects):
    if obj.type in {"CAMERA", "LIGHT"}:
        bpy.data.objects.remove(obj, do_unlink=True)

def point_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()

def area(name, location, power, size, color):
    light_data = bpy.data.lights.new(name, "AREA")
    light_data.energy = power
    light_data.shape = "DISK"
    light_data.size = size
    light_data.color = color
    light = bpy.data.objects.new(name, light_data)
    scene.collection.objects.link(light)
    light.location = location
    point_at(light, (0, 0, 0.85))

area("Key", (-2.4, -3.2, 3.0), 520, 2.7, (1.0, 0.84, 0.74))
area("Fill", (2.7, -1.6, 1.8), 320, 2.4, (0.72, 0.80, 1.0))
area("Rim", (0.5, 2.6, 2.4), 480, 2.0, (0.92, 0.84, 1.0))

camera_data = bpy.data.cameras.new("QA Camera")
camera_data.type = "ORTHO"
camera_data.ortho_scale = 2.12
camera = bpy.data.objects.new("QA Camera", camera_data)
scene.collection.objects.link(camera)
scene.camera = camera

views = [
    ("front", (0, -4, 0.88)),
    ("three_quarter", (2.8, -3.2, 0.88)),
    ("side", (4, 0, 0.88)),
    ("back", (0, 4, 0.88)),
]
for name, location in views:
    camera.location = location
    point_at(camera, (0, 0, 0.84))
    scene.render.filepath = str(OUTPUT / f"{name}.png")
    bpy.ops.render.render(write_still=True)

mesh_objects = [obj for obj in scene.objects if obj.type == "MESH" and obj.parent and obj.parent.type == "ARMATURE"]
triangles = 0
for obj in mesh_objects:
    mesh = obj.data
    mesh.calc_loop_triangles()
    triangles += len(mesh.loop_triangles)
depsgraph = bpy.context.evaluated_depsgraph_get()
bounds = [
    matrix @ Vector(corner)
    for obj in mesh_objects
    for matrix in [obj.evaluated_get(depsgraph).matrix_world]
    for corner in obj.bound_box
]
minimum = tuple(min(point[i] for point in bounds) for i in range(3))
maximum = tuple(max(point[i] for point in bounds) for i in range(3))
rig = next((obj for obj in scene.objects if obj.type == "ARMATURE"), None)
print(f"QA_RENDER_OK triangles={triangles} bounds_min={minimum} bounds_max={maximum} bones={len(rig.data.bones) if rig else 0}")
