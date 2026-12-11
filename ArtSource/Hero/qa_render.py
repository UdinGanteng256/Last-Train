"""Render EEVEE + Wireframe QA contact sheets and closeups for Yuna into ArtSource/Hero/qa_renders/."""
import math
import os
import bpy
from mathutils import Vector

OUT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "qa_renders")
os.makedirs(OUT_DIR, exist_ok=True)


def setup_studio_light():
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x = 900
    sc.render.resolution_y = 1100
    sc.render.resolution_percentage = 100
    sc.view_settings.view_transform = "AgX"
    sc.view_settings.exposure = -0.35

    # Neutral light grey background like reference sheet
    world = bpy.data.worlds.new("QA_World")
    sc.world = world
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs["Color"].default_value = (0.72, 0.74, 0.79, 1.0)
        bg.inputs["Strength"].default_value = 0.55

    # Key, Fill, Rim lights (balanced so pale skin/platinum hair keep subtle shading)
    for name, loc, rot, energy in [
        ("QA_Key", (2.0, -2.5, 2.3), (math.radians(58), 0, math.radians(38)), 42.0),
        ("QA_Fill", (-2.2, -1.8, 1.4), (math.radians(72), 0, math.radians(-50)), 22.0),
        ("QA_Rim", (0.2, 2.4, 2.1), (math.radians(115), 0, math.radians(175)), 34.0),
    ]:
        ldata = bpy.data.lights.new(name, type="AREA")
        ldata.energy = energy
        ldata.size = 2.0
        lobj = bpy.data.objects.new(name, ldata)
        lobj.location = Vector(loc)
        lobj.rotation_euler = rot
        sc.collection.objects.link(lobj)


def look_at(cam_obj, target):
    direction = Vector(target) - cam_obj.location
    cam_obj.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()


def render_views():
    setup_studio_light()
    sc = bpy.context.scene
    cam_data = bpy.data.cameras.new("QA_Cam")
    cam_data.lens = 65
    cam = bpy.data.objects.new("QA_Cam", cam_data)
    sc.collection.objects.link(cam)
    sc.camera = cam

    views = [
        ("01_front.png", (0.0, -3.55, 0.88), (0.0, 0.0, 0.85), 60),
        ("02_three_quarter_front.png", (-2.3, -2.55, 0.94), (0.0, 0.0, 0.85), 60),
        ("03_side_right.png", (-3.55, 0.0, 0.88), (0.0, 0.0, 0.85), 60),
        ("04_back.png", (0.0, 3.55, 0.88), (0.0, 0.0, 0.85), 60),
        ("05_face_closeup.png", (0.28, -0.78, 1.54), (0.0, 0.0, 1.53), 85),
        ("06_skirt_boots.png", (-1.15, -1.35, 0.45), (0.0, -0.03, 0.44), 65),
    ]

    # Set frame 1 of Idle (clean stance)
    arm = bpy.data.objects.get("Yuna_Rig")
    if arm and arm.animation_data:
        arm.animation_data.action = bpy.data.actions.get("Yuna_Idle")
        sc.frame_set(1)

    for fname, loc, tgt, lens in views:
        cam_data.lens = lens
        cam.location = Vector(loc)
        look_at(cam, tgt)
        sc.render.filepath = os.path.join(OUT_DIR, fname)
        bpy.ops.render.render(write_still=True)

    # Also render Walk mid-stride (frame 9) & Inspect (frame 25)
    if arm and arm.animation_data:
        sc.render.resolution_x = 800
        sc.render.resolution_y = 950
        cam_data.lens = 58
        cam.location = Vector((-1.9, -2.2, 0.96))
        look_at(cam, (0.0, 0.0, 0.86))

        arm.animation_data.action = bpy.data.actions.get("Yuna_Walk")
        sc.frame_set(9)
        sc.render.filepath = os.path.join(OUT_DIR, "07_walk_frame9.png")
        bpy.ops.render.render(write_still=True)

        arm.animation_data.action = bpy.data.actions.get("Yuna_Inspect")
        sc.frame_set(25)
        sc.render.filepath = os.path.join(OUT_DIR, "08_inspect_frame25.png")
        bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    render_views()
