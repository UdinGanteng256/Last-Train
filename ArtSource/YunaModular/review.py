"""Re-import the Unity FBX and inspect bounds, actions, and orientation."""
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
FBX = ROOT.parent.parent / "Assets/_Game/Art/YunaModular/YunaModular.fbx"
OUTPUT = ROOT / "QA_Renders"
OUTPUT.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(FBX), use_anim=True, automatic_bone_orientation=False)
scene = bpy.context.scene
scene.render.fps=24
for m in bpy.data.materials:
    path=FBX.parent/(m.name+'.png')
    if path.exists():
        n=m.node_tree.nodes.new('ShaderNodeTexImage');n.image=bpy.data.images.load(str(path))
        m.node_tree.links.new(n.outputs[0],m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"])
a=next(o for o in scene.objects if o.type=='ARMATURE')
a.animation_data.action=next(ac for ac in bpy.data.actions if 'Idle' in ac.name)
scene.frame_set(1)
scene.render.engine = "CYCLES"
scene.cycles.samples=3
scene.cycles.use_denoising=True
scene.render.resolution_x = 450
scene.render.resolution_y = 600
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.view_settings.view_transform = "AgX"
world = bpy.data.worlds.new("FBX QA World")
world.use_nodes = True
scene.world = world
world.node_tree.nodes["Background"].inputs[0].default_value = (0.19, 0.20, 0.24, 1)
world.node_tree.nodes["Background"].inputs[1].default_value = 0.45

def point_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()

def area(name, location, power, size, color):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = power
    data.shape = "DISK"
    data.size = size
    data.color = color
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = location
    point_at(obj, (0, 0, 0.84))

area("Key", (-2.4, -3.2, 3.0), 520, 2.7, (1.0, 0.84, 0.74))
area("Fill", (2.7, -1.6, 1.8), 320, 2.4, (0.72, 0.80, 1.0))
area("Rim", (0.5, 2.6, 2.4), 480, 2.0, (0.92, 0.84, 1.0))
camera_data = bpy.data.cameras.new("FBX QA Camera")
camera_data.type = "ORTHO"
camera_data.ortho_scale = 2.12
camera = bpy.data.objects.new("FBX QA Camera", camera_data)
scene.collection.objects.link(camera)
scene.camera = camera

views = [("fbx_front", (0, -4, 0.88)), ("fbx_three_quarter", (2.8, -3.2, 0.88)),
         ("fbx_side", (4, 0, 0.88)), ("fbx_back", (0, 4, 0.88))]
for name, location in views:
    camera.location = location
    point_at(camera, (0, 0, 0.84))
    scene.render.filepath = str(OUTPUT / f"{name}.png")
    bpy.ops.render.render(write_still=True)

armature = next((obj for obj in scene.objects if obj.type == "ARMATURE"), None)
if armature and armature.animation_data:
    camera.location = (2.8, -3.2, 0.88)
    point_at(camera, (0, 0, 0.84))
    for action_name, frame, filename in (("Walk", 9, "fbx_pose_walk.png"),
                                         ("Inspect", 42, "fbx_pose_inspect.png")):
        action = next((item for item in bpy.data.actions if action_name in item.name), None)
        if action:
            armature.animation_data.action = action
            scene.frame_set(frame)
            scene.render.filepath = str(OUTPUT / filename)
            bpy.ops.render.render(write_still=True)

mesh_objects = [obj for obj in scene.objects if obj.type == "MESH"]
for obj in mesh_objects:
    obj.data.calc_loop_triangles()
depsgraph = bpy.context.evaluated_depsgraph_get()
bounds = [
    obj.evaluated_get(depsgraph).matrix_world @ Vector(corner)
    for obj in mesh_objects
    for corner in obj.bound_box
]
minimum = tuple(min(point[i] for point in bounds) for i in range(3))
maximum = tuple(max(point[i] for point in bounds) for i in range(3))
actions = sorted(action.name for action in bpy.data.actions)
materials = sorted({material.name for obj in mesh_objects for material in obj.data.materials if material})
images = sorted({image.name for material in bpy.data.materials if material.node_tree
                 for node in material.node_tree.nodes if node.type == "TEX_IMAGE" and node.image
                 for image in [node.image]})
print(f"FBX_ROUNDTRIP_OK triangles={sum(len(obj.data.loop_triangles) for obj in mesh_objects)} "
      f"bounds_min={minimum} bounds_max={maximum} actions={actions} materials={materials} images={images}")
