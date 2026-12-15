from math import sin, cos, radians
from pathlib import Path
import bpy
from mathutils import Vector

out = Path(__file__).parent
scene = bpy.context.scene
scene.world = bpy.data.worlds.new("Yuna QA world")
scene.world.use_nodes = True
world = next(n for n in scene.world.node_tree.nodes if n.type == "BACKGROUND")
world.inputs["Color"].default_value = (.36, .4, .49, 1)
world.inputs["Strength"].default_value = .42

def area(name, xyz, strength, size):
    light = bpy.data.lights.new(name, "AREA")
    light.energy = strength
    light.shape = "DISK"
    light.size = size
    obj = bpy.data.objects.new(name, light)
    scene.collection.objects.link(obj)
    obj.location = xyz
    obj.rotation_euler = (Vector((0,0,1.30)) - obj.location).to_track_quat("-Z", "Y").to_euler()

area("Key", (-2,-3,4), 210, 3)
area("Fill", (2,1.5,3), 190, 2.7)
camera = bpy.data.objects.new("Yuna QA camera", bpy.data.cameras.new("Yuna QA camera"))
scene.collection.objects.link(camera)
scene.camera = camera
scene.render.engine = "CYCLES"
scene.cycles.samples = 12
scene.cycles.use_denoising = True
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.view_settings.view_transform = "AgX"

def shot(name, angle, center, size, scale):
    angle = radians(angle)
    target = Vector(center)
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = scale
    camera.location = target + Vector((sin(angle)*4,-cos(angle)*4,.12))
    camera.rotation_euler = (target-camera.location).to_track_quat("-Z","Y").to_euler()
    scene.render.resolution_x, scene.render.resolution_y = size
    scene.render.filepath = str(out / f"{name}.png")
    bpy.ops.render.render(write_still=True)

if __name__ == "__main__":
    bpy.data.objects["YunaRig"].data.pose_position = "REST"
    for name, angle in (("front",0), ("side",90), ("rear",180)):
        shot(f"baseline-{name}",angle,(0,.038,1.24),(440,660),1.12)
