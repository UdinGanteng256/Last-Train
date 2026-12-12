from pathlib import Path
import bpy
from mathutils import Vector
root=Path.cwd()/'ArtSource/YunaLow'
bpy.ops.wm.open_mainfile(filepath=str(root/'YunaLow.blend'))
scene=bpy.context.scene
a=bpy.data.objects['YunaRig']
body=bpy.data.objects['YunaLowMesh']
out=root/'Review'
out.mkdir(exist_ok=True)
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


for label,state,frame,close,blink in [
    ('Idle','Idle',1,False,0),('Walk','Walk',9,False,0),('Grip','Inspect',42,False,0),
    ('EyesOpen','Idle',1,True,0),('EyesClosed','Idle',1,True,1)]:
    a.animation_data.action=bpy.data.actions['Yuna_'+state]
    scene.frame_set(frame)
    body.data.shape_keys.key_blocks['Blink'].value=blink
    body.data.shape_keys.key_blocks['Relief'].value=.65 if blink else 0
    camera.location = (0,-3.7,1.57) if close else (1.55,-4,1.05)
    point_at(camera,(0,-.04,1.57) if close else (0,0,.865))
    camera_data.ortho_scale=.38 if close else 1.94
    scene.render.filepath=str(out/(label+'.png'))
    bpy.ops.render.render(write_still=True)
