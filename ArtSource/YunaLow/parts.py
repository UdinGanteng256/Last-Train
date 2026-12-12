"""Export a rest-pose parts study and 4K orthographic turnaround in Blender 5.2."""
from collections import Counter
from math import pi
from pathlib import Path

import bmesh
import bpy

root = Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(root / "YunaLow.blend"))
body = bpy.data.objects["YunaLowMesh"]
rig = bpy.data.objects["YunaRig"]
rig.data.pose_position = "REST"
scene = bpy.context.scene
parts = bpy.data.collections.new("Rest pose parts")
scene.collection.children.link(parts)
parts.hide_render = True
regions = {g.index: g.name.split(" · ")[1] for g in body.vertex_groups if g.name.startswith("Part · ")}
labels = [next(regions[g.group] for g in vertex.groups if g.group in regions) for vertex in body.data.vertices]
owners = [Counter(labels[i] for i in face.vertices).most_common(1)[0][0] for face in body.data.polygons]
for name in sorted(set(owners)):
    piece = body.copy()
    piece.data = body.data.copy()
    piece.name = name
    parts.objects.link(piece)
    piece.shape_key_clear()
    # Assign each polygon exactly once. Preserve the original positions and UVs along cuts.
    bm = bmesh.new()
    bm.from_mesh(piece.data)
    discard = [face for face in bm.faces if owners[face.index] != name]
    bmesh.ops.delete(bm, geom=discard, context="FACES")
    bm.to_mesh(piece.data)
    bm.free()
    print(name, len(piece.data.polygons))
assert sum(len(o.data.polygons) for o in parts.objects) == len(body.data.polygons)
body.hide_set(True)
parts.hide_render = False
body.hide_render = True
bpy.ops.wm.save_as_mainfile(filepath=str(root / "YunaParts.blend"), compress=True)
parts.hide_render = True
body.hide_render = False
body.hide_set(False)
bpy.context.view_layer.update()
for i, angle in enumerate((0, pi / 2, pi, -pi / 2)):
    view = body.copy()
    view.data = body.data
    view.modifiers.clear()
    view.parent = None
    view.location = ((i - 1.5)*1.12, 0, 0)
    view.rotation_euler = (0, 0, angle)
    scene.collection.objects.link(view)
body.hide_render = True
scene.world = bpy.data.worlds.new("Diffuse studio")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.72,.73,.78,1)
camera = bpy.data.objects.new("Turnaround", bpy.data.cameras.new("Turnaround"))
scene.collection.objects.link(camera)
camera.data.type = "ORTHO"
camera.data.ortho_scale = 4.48
camera.location = (0,-6,.865)
camera.rotation_euler = (pi/2,0,0)
scene.camera = camera
scene.render.engine = "CYCLES"
scene.cycles.samples = 3
scene.cycles.use_denoising = True
scene.render.resolution_x = 4096
scene.render.resolution_y = 1728
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = str(root / "Review/Turnaround-4K.png")
bpy.ops.render.render(write_still=True)
