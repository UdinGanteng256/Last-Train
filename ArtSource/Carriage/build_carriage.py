"""
The Last Train - modular carriage visual kit.

Builds the assembled carriage and a module library in Blender, exports
Unity-ready FBX, draws QA renders and writes a QA report.

Run:
  /Applications/Blender.app/Contents/MacOS/Blender -b --factory-startup \
      --python ArtSource/Carriage/build_carriage.py -- [--skip-renders]

Axis contract (Blender -> Unity FBX default conversion):
  Blender +X -> Unity +X   (transverse, +/-1.45 m)
  Blender +Y -> Unity -Z   (longitudinal, +/-7 m)
  Blender +Z -> Unity +Y   (floor surface 0, ceiling 2.55 m)
"""

import bpy
import bmesh
import math
import os
import sys
import time
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

# --------------------------------------------------------------------------
# paths / constants
# --------------------------------------------------------------------------

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.abspath(os.path.join(HERE, "..", ".."))
UNITY_DIR = os.path.join(PROJECT, "Assets", "_Game", "Art", "Carriage")
UNITY_FBX = os.path.join(UNITY_DIR, "Carriage.fbx")
MODULE_FBX = os.path.join(HERE, "exports", "Carriage_Modules.fbx")
BLEND_OUT = os.path.join(HERE, "Carriage.blend")
RENDER_DIR = os.path.join(HERE, "renders")
REPORT_OUT = os.path.join(HERE, "QA.md")

ARGS = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
SKIP_RENDERS = "--skip-renders" in ARGS

# carriage dimensions (metres)
XW = 1.45          # inner wall plane
WF = 1.40          # wall band inner face
YEND = 7.0         # half length
CEIL = 2.55        # interior ceiling surface
BAY = 1.8
BAY_CENTERS = [-4.5, -2.7, -0.9, 0.9, 2.7, 4.5]
SEAT_ZONE = 5.4
PORTAL_Y = 5.45
DOOR_HALF = 0.525  # clear opening 1.05 m
DOOR_H = 2.05
SEAT_FRONT = 0.75
END_IN = 6.86
END_OUT = 7.0

CAM_BOX = (-0.6, 0.7, -6.5, 6.5, 0.02, 2.30)  # x0,x1,y0,y1,z0,z1 (Blender)

# --------------------------------------------------------------------------
# materials
# --------------------------------------------------------------------------

# name, hex (sRGB), roughness, metallic, emission hex, emission strength, alpha
MATERIAL_SPECS = [
    ("M_Carriage_Floor",      "#141824", 0.42, 0.05, None,      0.0, 1.0),
    ("M_Carriage_Runner",     "#2E3652", 0.88, 0.00, None,      0.0, 1.0),
    ("M_Carriage_WallLower",  "#222A3D", 0.78, 0.05, None,      0.0, 1.0),
    ("M_Carriage_WallUpper",  "#1A2033", 0.82, 0.02, None,      0.0, 1.0),
    ("M_Carriage_Ceiling",    "#D9D4CA", 0.90, 0.00, None,      0.0, 1.0),
    ("M_Carriage_Steel",      "#343C55", 0.42, 0.65, None,      0.0, 1.0),
    ("M_Carriage_Rack",       "#46506B", 0.50, 0.35, None,      0.0, 1.0),
    ("M_Carriage_Chrome",     "#A7AFC0", 0.24, 0.90, None,      0.0, 1.0),
    ("M_Carriage_SeatCushion","#6E79A3", 0.95, 0.00, None,      0.0, 1.0),
    ("M_Carriage_SeatShell",  "#2A3149", 0.60, 0.18, None,      0.0, 1.0),
    ("M_Carriage_SeatWelt",   "#C9C3B6", 0.85, 0.00, None,      0.0, 1.0),
    ("M_Carriage_Glass",      "#1E2B45", 0.10, 0.00, None,      0.0, 0.22),
    ("M_Carriage_LampDiffuser","#FFD9A8", 0.95, 0.00, "#FFD9A8", 4.0, 1.0),
    ("M_Carriage_LampHousing","#262C3D", 0.55, 0.35, None,      0.0, 1.0),
    ("M_Carriage_DoorFrame",  "#3A4358", 0.38, 0.55, None,      0.0, 1.0),
    ("M_Carriage_ClockFace",  "#E6E0D8", 0.65, 0.00, None,      0.0, 1.0),
    ("M_Carriage_PosterAccent","#7F8AB8", 0.90, 0.00, None,     0.0, 1.0),
]

FLOOR = "M_Carriage_Floor"
RUNNER = "M_Carriage_Runner"
WALL_LOW = "M_Carriage_WallLower"
WALL_UP = "M_Carriage_WallUpper"
CEILING = "M_Carriage_Ceiling"
STEEL = "M_Carriage_Steel"
RACK = "M_Carriage_Rack"
CHROME = "M_Carriage_Chrome"
CUSHION = "M_Carriage_SeatCushion"
SEAT_SHELL = "M_Carriage_SeatShell"
WELT = "M_Carriage_SeatWelt"
GLASS = "M_Carriage_Glass"
DIFFUSER = "M_Carriage_LampDiffuser"
LAMP_HOUSING = "M_Carriage_LampHousing"
DOOR_FRAME = "M_Carriage_DoorFrame"
CLOCK_FACE = "M_Carriage_ClockFace"
POSTER_ACCENT = "M_Carriage_PosterAccent"


def srgb_to_linear(value):
    value = value / 255.0
    return value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4


def hex_to_linear_rgba(hex_color, alpha=1.0):
    h = hex_color.lstrip("#")
    return (
        srgb_to_linear(int(h[0:2], 16)),
        srgb_to_linear(int(h[2:4], 16)),
        srgb_to_linear(int(h[4:6], 16)),
        alpha,
    )


def build_materials():
    mats = {}
    for name, hex_color, rough, metal, emis, strength, alpha in MATERIAL_SPECS:
        mat = bpy.data.materials.new(name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes["Principled BSDF"]
        bsdf.inputs["Base Color"].default_value = hex_to_linear_rgba(hex_color, alpha)
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metal
        bsdf.inputs["Alpha"].default_value = alpha
        if name == DIFFUSER:
            bsdf.inputs["Specular IOR Level"].default_value = 0.0
        if emis:
            bsdf.inputs["Emission Color"].default_value = hex_to_linear_rgba(emis)
            bsdf.inputs["Emission Strength"].default_value = strength
        mat.diffuse_color = hex_to_linear_rgba(hex_color, alpha)
        mat.use_backface_culling = False
        if alpha < 1.0:
            try:
                mat.surface_render_method = "BLENDED"
                mat.use_transparent_shadow = True
            except Exception:
                pass
            try:
                mat.blend_method = "BLEND"
            except Exception:
                pass
        mat["expected_srgb"] = hex_color
        mats[name] = mat
    return mats


# --------------------------------------------------------------------------
# mesh builder
# --------------------------------------------------------------------------

class MeshBuilder:
    def __init__(self, name):
        self.name = name
        self.bm = bmesh.new()
        self.mats = []
        self._ids = {}

    # -- internals -------------------------------------------------------
    def _mat_index(self, mat):
        if mat.name not in self._ids:
            self._ids[mat.name] = len(self.mats)
            self.mats.append(mat)
        return self._ids[mat.name]

    def _append(self, src, mat, matrix=None):
        src.verts.ensure_lookup_table()
        src.faces.ensure_lookup_table()
        vmap = {}
        for v in src.verts:
            co = matrix @ v.co if matrix else v.co.copy()
            vmap[v] = self.bm.verts.new(co)
        mi = self._mat_index(mat)
        for f in src.faces:
            try:
                nf = self.bm.faces.new([vmap[v] for v in f.verts])
                nf.material_index = mi
                nf.smooth = False
            except ValueError:
                pass

    # -- primitives ------------------------------------------------------
    def box(self, center, size, mat, rot_y=0.0, rot_x=0.0, bevel=0.0, segments=1):
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co.x *= size[0]
            v.co.y *= size[1]
            v.co.z *= size[2]
        if bevel > 0.0:
            bmesh.ops.bevel(
                bm,
                geom=list(bm.edges),
                offset=bevel,
                offset_type="OFFSET",
                segments=segments,
                profile=0.5,
                affect="EDGES",
                clamp_overlap=True,
            )
        m = (
            Matrix.Translation(Vector(center))
            @ Matrix.Rotation(rot_y, 4, "Y")
            @ Matrix.Rotation(rot_x, 4, "X")
        )
        self._append(bm, mat, m)
        bm.free()

    def tube(self, p0, p1, radius, mat, segments=12):
        p0, p1 = Vector(p0), Vector(p1)
        direction = p1 - p0
        length = direction.length
        if length < 1e-6:
            return
        bm = bmesh.new()
        bmesh.ops.create_cone(
            bm,
            cap_ends=True,
            cap_tris=False,
            segments=segments,
            radius1=radius,
            radius2=radius,
            depth=length,
        )
        quat = Vector((0.0, 0.0, 1.0)).rotation_difference(direction.normalized())
        m = Matrix.Translation((p0 + p1) * 0.5) @ quat.to_matrix().to_4x4()
        self._append(bm, mat, m)
        bm.free()

    def disc(self, center, radius, thickness, axis, mat, segments=24):
        bm = bmesh.new()
        bmesh.ops.create_cone(
            bm,
            cap_ends=True,
            cap_tris=False,
            segments=segments,
            radius1=radius,
            radius2=radius,
            depth=thickness,
        )
        quat = Vector((0.0, 0.0, 1.0)).rotation_difference(Vector(axis).normalized())
        m = Matrix.Translation(Vector(center)) @ quat.to_matrix().to_4x4()
        self._append(bm, mat, m)
        bm.free()

    def beam_xz(self, x0, z0, x1, z1, y_center, y_length, thickness, mat):
        """Solid strip from (x0,z0) to (x1,z1), extruded along Y."""
        p0, p1 = Vector((x0, 0.0, z0)), Vector((x1, 0.0, z1))
        delta = p1 - p0
        length = delta.length
        if length < 1e-6:
            return
        angle = -math.atan2(delta.z, delta.x)
        center = Vector(((x0 + x1) * 0.5, y_center, (z0 + z1) * 0.5))
        self.box(center, (length, y_length, thickness), mat, rot_y=angle)

    # -- output ----------------------------------------------------------
    def finalize(self, collection):
        if not self.bm.faces:
            self.bm.free()
            return None
        bmesh.ops.recalc_face_normals(self.bm, faces=list(self.bm.faces))
        mesh = bpy.data.meshes.new(self.name)
        self.bm.to_mesh(mesh)
        self.bm.free()
        mesh.validate(verbose=False)
        for mat in self.mats:
            mesh.materials.append(mat)
        obj = bpy.data.objects.new(self.name, mesh)
        collection.objects.link(obj)
        add_box_uvs(mesh)
        mesh.update()
        return obj


def add_box_uvs(mesh, scale=0.5):
    if mesh.uv_layers:
        return
    uv_layer = mesh.uv_layers.new(name="UVMap")
    for poly in mesh.polygons:
        n = poly.normal
        axis = max(range(3), key=lambda i: abs(n[i]))
        for loop_index in poly.loop_indices:
            co = mesh.vertices[mesh.loops[loop_index].vertex_index].co
            if axis == 0:
                u, v = co.y, co.z
            elif axis == 1:
                u, v = co.x, co.z
            else:
                u, v = co.x, co.y
            uv_layer.data[loop_index].uv = (u * scale, v * scale)


def tri_count(mesh):
    return sum(len(p.vertices) - 2 for p in mesh.polygons)


# --------------------------------------------------------------------------
# geometry
# --------------------------------------------------------------------------

WINDOWS = []
for _yc in BAY_CENTERS:
    WINDOWS.append((_yc, 1.40))
for _s in (-1, 1):
    WINDOWS.append((_s * 6.15, 0.90))
WINDOWS.sort()

WINDOW_GAPS = []
_edges = sorted([(c - w / 2, c + w / 2) for c, w in WINDOWS])
_cursor = -END_IN
for _a, _b in _edges:
    if _b <= -END_IN + 0.001 or _a >= END_IN - 0.001:
        continue
    _a = max(_a, -END_IN)
    _b = min(_b, END_IN)
    if _a - _cursor > 0.01:
        WINDOW_GAPS.append((_cursor, _a))
    _cursor = _b
if END_IN - _cursor > 0.01:
    WINDOW_GAPS.append((_cursor, END_IN))


def build_shell(b, m):
    # floor slab, aisle runner, runner edge trims
    b.box((0, 0, -0.05), (2.90, 14.0, 0.10), m[FLOOR])
    b.box((0, 0, 0.004), (1.44, 13.2, 0.008), m[RUNNER])
    for s in (-1, 1):
        b.box((s * 0.728, 0, 0.006), (0.016, 13.2, 0.012), m[STEEL])
        # doorway thresholds
        b.box((0, s * 6.93, 0.003), (1.05, 0.14, 0.006), m[STEEL])

    for s in (-1, 1):
        # wall bands
        b.box((s * 1.4225, 0, 0.05), (0.055, 14.0, 0.10), m[STEEL])
        b.box((s * 1.425, 0, 0.50), (0.05, 14.0, 0.80), m[WALL_LOW])
        b.box((s * 1.425, 0, 2.155), (0.05, 14.0, 0.41), m[WALL_UP])
        b.box((s * 1.41, 0, 0.905), (0.02, 14.0, 0.03), m[STEEL])
        b.box((s * 1.41, 0, 2.375), (0.02, 14.0, 0.03), m[STEEL])

        # window-band wall fills
        for y0, y1 in WINDOW_GAPS:
            b.box((s * 1.425, (y0 + y1) * 0.5, 1.425), (0.05, y1 - y0, 1.05), m[WALL_LOW])

        # rhythm pilasters at bay joints
        for y in (-3.6, -1.8, 0.0, 1.8, 3.6):
            b.box((s * 1.405, y, 1.18), (0.09, 0.38, 2.36), m[WALL_UP])
            b.box((s * 1.352, y, 1.18), (0.006, 0.30, 2.24), m[STEEL])

        # vestibule portal pilaster
        b.box((s * 1.25, s * PORTAL_Y, 1.175), (0.40, 0.50, 2.35), m[WALL_UP])
        b.box((s * 1.04, s * PORTAL_Y, 1.175), (0.02, 0.50, 2.35), m[STEEL])

        # ceiling cove
        b.beam_xz(s * WF, 2.36, s * 1.19, 2.55, 0, 14.0, 0.045, m[CEILING])

    # vestibule portal headers (bottom 2.35 m: clear of the camera volume)
    for s in (-1, 1):
        b.box((0, s * PORTAL_Y, 2.45), (2.90, 0.14, 0.20), m[WALL_UP])
        b.box((0, s * PORTAL_Y, 2.355), (2.90, 0.14, 0.025), m[STEEL])

    # ceiling
    b.box((0, 0, 2.585), (2.38, 14.0, 0.07), m[CEILING])
    for s in (-1, 1):
        b.box((s * 1.17, 0, 2.548), (0.03, 14.0, 0.012), m[CEILING])


def build_window_frames(b, m, glass_builder):
    for yc, width in WINDOWS:
        for s in (-1, 1):
            x_frame = s * 1.405
            # sill / head
            b.box((s * 1.40, yc, 0.925), (0.10, width + 0.04, 0.05), m[STEEL])
            b.box((s * 1.41, yc, 1.925), (0.08, width + 0.04, 0.05), m[STEEL])
            # jambs
            for e in (-1, 1):
                b.box(
                    (s * 1.411, yc + e * (width * 0.5 - 0.03), 1.425),
                    (0.07, 0.06, 1.00),
                    m[STEEL],
                )
            # glazing (separate renderer for transparency)
            glass_builder.box(
                (s * 1.444, yc, 1.425),
                (0.006, width - 0.12, 0.93),
                m[GLASS],
            )


def build_seat_bench(b, m, side, yc, with_handle=True):
    """One two-seat bench. side=+1 right wall, -1 left wall."""
    def X(x):
        return side * x

    y_len = 1.60
    # under-seat plinth
    b.box((X(1.11), yc, 0.175), (0.52, y_len - 0.06, 0.35), m[SEAT_SHELL])
    b.box((X(0.855), yc, 0.075), (0.03, y_len - 0.06, 0.15), m[STEEL])
    # cushion
    b.box((X(1.025), yc, 0.415), (0.54, y_len, 0.11), m[CUSHION], bevel=0.02)
    # welt line on the cushion front
    b.box((X(0.763), yc, 0.4475), (0.014, y_len - 0.03, 0.014), m[WELT])
    # backrest shell (leaning back 8 degrees)
    tilt = math.radians(8.0) * side
    b.box((X(1.305), yc, 0.835), (0.13, y_len, 0.86), m[SEAT_SHELL], rot_y=tilt)
    # single continuous backrest pad
    b.box((X(1.205), yc, 0.855), (0.08, y_len - 0.06, 0.72), m[CUSHION], rot_y=tilt, bevel=0.024)
    # armrests at the bench ends, with a low centre divider
    for ay, thickness in ((yc - 0.805, 0.04), (yc + 0.805, 0.04)):
        b.box((X(1.015), ay, 0.5675), (0.47, thickness, 0.195), m[SEAT_SHELL], bevel=0.02)
        b.box((X(1.015), ay, 0.671), (0.45, thickness + 0.008, 0.014), m[STEEL], bevel=0.006)
    b.box((X(1.02), yc, 0.50), (0.48, 0.03, 0.06), m[SEAT_SHELL], bevel=0.008)
    # grab handle on the aisle-facing top of the backrest
    if with_handle:
        bar_z = 1.245
        b.tube((X(1.175), yc - 0.13, bar_z), (X(1.175), yc + 0.13, bar_z), 0.012, m[CHROME], 10)
        for e in (-1, 1):
            b.tube(
                (X(1.175), yc + e * 0.125, bar_z),
                (X(1.30), yc + e * 0.125, bar_z),
                0.009,
                m[CHROME],
                8,
            )


def build_seats(b, m):
    for yc in BAY_CENTERS:
        for s in (-1, 1):
            build_seat_bench(b, m, s, yc)


def build_metal(b, m):
    # overhead handrails + brackets
    for s in (-1, 1):
        b.tube((s * 1.08, -6.6, 2.04), (s * 1.08, 6.6, 2.04), 0.017, m[CHROME], 12)
        for y in (-6.3, -4.5, -2.7, -0.9, 0.9, 2.7, 4.5, 6.3):
            b.box((s * 1.24, y, 2.04), (0.32, 0.035, 0.035), m[STEEL])
    # vestibule grab poles with flanges
    for s in (-1, 1):
        for y in (-6.15, 6.15):
            b.tube((s * 0.88, y, 0.0), (s * 0.88, y, 2.55), 0.025, m[CHROME], 14)
            b.disc((s * 0.88, y, 0.012), 0.06, 0.024, (0, 0, 1), m[STEEL], 16)
            b.disc((s * 0.88, y, 2.538), 0.06, 0.024, (0, 0, 1), m[STEEL], 16)
    # vestibule door grab handles
    for s in (-1, 1):
        y = s * 6.845
        for x in (-0.66, 0.66):
            b.tube((x, y, 0.95), (x, y, 1.35), 0.014, m[CHROME], 10)
            for z in (0.97, 1.33):
                b.tube((x, y, z), (x, s * 6.86, z), 0.010, m[CHROME], 8)


def build_racks(b, m):
    for s in (-1, 1):
        # shelf + lip
        b.box((s * 1.27, 0, 2.215), (0.32, 10.8, 0.035), m[RACK])
        b.box((s * 1.113, 0, 2.24), (0.018, 10.8, 0.08), m[RACK])
        # angled brackets
        for y in (-5.4, -3.6, -1.8, 0.0, 1.8, 3.6, 5.4):
            b.beam_xz(s * 1.42, 2.05, s * 1.11, 2.20, y, 0.035, 0.03, m[STEEL])
        # end caps
        for y in (-5.4, 5.4):
            b.box((s * 1.27, y, 2.225), (0.32, 0.03, 0.05), m[RACK])


def build_lamps(b, m):
    for yc in BAY_CENTERS:
        for s in (-1, 1):
            x = s * 0.44
            for e in (-1, 1):
                b.box((x + e * 0.0725, yc, 2.525), (0.025, 1.30, 0.05), m[LAMP_HOUSING])
                b.box((x, yc + e * 0.6375, 2.525), (0.12, 0.025, 0.05), m[LAMP_HOUSING])
            b.box((x, yc, 2.515), (0.12, 1.25, 0.008), m[DIFFUSER])
    # vestibule downlights
    for y in (-6.1, 6.1):
        b.disc((0, y, 2.542), 0.155, 0.016, (0, 0, 1), m[LAMP_HOUSING], 24)
        b.disc((0, y, 2.531), 0.125, 0.014, (0, 0, 1), m[DIFFUSER], 24)


def build_end_walls(b, m):
    for s in (-1, 1):
        y_center = s * 6.93
        # side panels and header (clear opening 1.05 x 2.05)
        for xs in (-1, 1):
            b.box((xs * 0.9875, y_center, 1.275), (0.925, 0.14, 2.55), m[WALL_LOW])
        b.box((0, y_center, 2.30), (1.05, 0.14, 0.50), m[WALL_LOW])
        # baseboard trim either side of the opening
        for xs in (-1, 1):
            b.box((xs * 1.0, s * 6.845, 0.06), (0.90, 0.03, 0.12), m[STEEL])
        # poster frames
        for xs in (-1, 1):
            b.box((xs * 0.95, s * 6.845, 1.53), (0.36, 0.025, 0.48), m[STEEL])
            b.box((xs * 0.95, s * 6.838, 1.53), (0.31, 0.006, 0.43), m[CEILING])
            b.box((xs * 0.95, s * 6.833, 1.435), (0.31, 0.004, 0.115), m[POSTER_ACCENT])


def build_door_frames(b, m):
    for s in (-1, 1):
        y = s * 6.845
        for xs in (-1, 1):
            b.box((xs * 0.56, y, 1.025), (0.07, 0.03, 2.05), m[DOOR_FRAME])
        b.box((0, y, 2.08), (1.19, 0.03, 0.06), m[DOOR_FRAME])
        # jamb reveal liner inside the wall thickness
        for xs in (-1, 1):
            b.box((xs * 0.545, s * 6.93, 1.025), (0.04, 0.14, 2.05), m[DOOR_FRAME])
        b.box((0, s * 6.93, 2.07), (1.05, 0.14, 0.04), m[DOOR_FRAME])


def build_clock(b, m):
    for s in (-1, 1):
        y = s * 6.83
        b.disc((0, y, 2.27), 0.155, 0.06, (0, 1, 0), m[DOOR_FRAME], 28)
        b.disc((0, y - s * 0.031, 2.27), 0.132, 0.006, (0, 1, 0), m[CLOCK_FACE], 28)
        # 00:00 - hour and minute hands both up, hour nudged 4 degrees for readability
        b.box((0.004, y - s * 0.036, 2.312), (0.012, 0.006, 0.085), m[SEAT_SHELL], rot_y=math.radians(4))
        b.box((-0.001, y - s * 0.038, 2.322), (0.010, 0.006, 0.105), m[WALL_LOW])
        b.disc((0, y - s * 0.039, 2.27), 0.014, 0.006, (0, 1, 0), m[SEAT_SHELL], 12)
        for angle in (0, 90, 180, 270):
            rad = math.radians(angle)
            b.box(
                (math.sin(rad) * 0.108, y - s * 0.036, 2.27 + math.cos(rad) * 0.108),
                (0.012, 0.004, 0.018),
                m[WALL_LOW],
                rot_y=rad,
            )


# --------------------------------------------------------------------------
# scene assembly
# --------------------------------------------------------------------------

def setup_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.unit_settings.system = "METRIC"
    scene.unit_settings.scale_length = 1.0
    scene.render.engine = "CYCLES"
    return scene


def new_collection(name):
    coll = bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(coll)
    return coll


def make_builders(names):
    return {name: MeshBuilder(name) for name in names}


def finalize_builders(builders, collection):
    objects = {}
    for name, builder in builders.items():
        obj = builder.finalize(collection)
        if obj:
            objects[name] = obj
    return objects


def parent_to_root(root, objects):
    for obj in objects.values():
        obj.parent = root
        obj.matrix_parent_inverse = Matrix.Identity(4)


ASSEMBLED_NAMES = [
    "Carriage_Shell",
    "Carriage_WindowFrames",
    "Carriage_Seats",
    "Carriage_Handrails_Poles",
    "Carriage_LuggageRacks",
    "Carriage_CeilingLamps",
    "Carriage_EndWalls",
    "Carriage_DoorFrames",
    "Carriage_Clock",
]
GLASS_NAME = "Carriage_WindowGlass"


def build_assembled(collection, mats):
    builders = make_builders(ASSEMBLED_NAMES + [GLASS_NAME])
    build_shell(builders["Carriage_Shell"], mats)
    build_window_frames(builders["Carriage_WindowFrames"], mats, builders[GLASS_NAME])
    build_seats(builders["Carriage_Seats"], mats)
    build_metal(builders["Carriage_Handrails_Poles"], mats)
    build_racks(builders["Carriage_LuggageRacks"], mats)
    build_lamps(builders["Carriage_CeilingLamps"], mats)
    build_end_walls(builders["Carriage_EndWalls"], mats)
    build_door_frames(builders["Carriage_DoorFrames"], mats)
    build_clock(builders["Carriage_Clock"], mats)

    root = bpy.data.objects.new("Carriage", None)
    root.empty_display_type = "PLAIN_AXES"
    root.empty_display_size = 0.5
    collection.objects.link(root)
    objects = finalize_builders(builders, collection)
    parent_to_root(root, objects)
    return root, objects


# ---- module library ------------------------------------------------------

MODULE_NAMES = [
    "Module_BayShell_1m8",
    "Module_SeatBench_R",
    "Module_SeatBench_L",
    "Module_GrabPole",
    "Module_CeilingLamp",
    "Module_LuggageRack_1m8",
]


def build_modules(collection, mats):
    builders = make_builders(MODULE_NAMES)

    # bay shell: 1.8 m slice, floor/ceiling/walls/window both sides
    b = builders["Module_BayShell_1m8"]
    b.box((0, 0, -0.05), (2.90, 1.8, 0.10), mats[FLOOR])
    b.box((0, 0, 0.004), (1.44, 1.8, 0.008), mats[RUNNER])
    for s in (-1, 1):
        b.box((s * 0.728, 0, 0.006), (0.016, 1.8, 0.012), mats[STEEL])
        b.box((s * 1.4225, 0, 0.05), (0.055, 1.8, 0.10), mats[STEEL])
        b.box((s * 1.425, 0, 0.50), (0.05, 1.8, 0.80), mats[WALL_LOW])
        b.box((s * 1.425, 0, 2.155), (0.05, 1.8, 0.41), mats[WALL_UP])
        b.beam_xz(s * WF, 2.36, s * 1.19, 2.55, 0, 1.8, 0.045, mats[CEILING])
        b.box((s * 1.405, -0.9, 1.18), (0.09, 0.38, 2.36), mats[WALL_UP])
        b.box((s * 1.405, 0.9, 1.18), (0.09, 0.38, 2.36), mats[WALL_UP])
        b.box((s * 1.40, 0, 0.925), (0.10, 1.44, 0.05), mats[STEEL])
        b.box((s * 1.41, 0, 1.925), (0.08, 1.44, 0.05), mats[STEEL])
        for e in (-1, 1):
            b.box((s * 1.405, e * 0.67, 1.425), (0.05, 0.06, 1.00), mats[STEEL])
        b.box((s * 1.444, 0, 1.425), (0.006, 1.28, 0.93), mats[GLASS])
    b.box((0, 0, 2.585), (2.38, 1.8, 0.07), mats[CEILING])

    # seat benches
    build_seat_bench(builders["Module_SeatBench_R"], mats, 1, 0.0)
    build_seat_bench(builders["Module_SeatBench_L"], mats, -1, 0.0)

    # grab pole
    b = builders["Module_GrabPole"]
    b.tube((0, 0, 0), (0, 0, 2.55), 0.025, mats[CHROME], 14)
    b.disc((0, 0, 0.012), 0.06, 0.024, (0, 0, 1), mats[STEEL], 16)
    b.disc((0, 0, 2.538), 0.06, 0.024, (0, 0, 1), mats[STEEL], 16)

    # ceiling lamp
    b = builders["Module_CeilingLamp"]
    for e in (-1, 1):
        b.box((e * 0.0725, 0, 2.525), (0.025, 1.30, 0.05), mats[LAMP_HOUSING])
        b.box((0, e * 0.6375, 2.525), (0.12, 0.025, 0.05), mats[LAMP_HOUSING])
    b.box((0, 0, 2.515), (0.12, 1.25, 0.008), mats[DIFFUSER])

    # luggage rack 1.8 m slice
    b = builders["Module_LuggageRack_1m8"]
    b.box((1.27, 0, 2.215), (0.32, 1.8, 0.035), mats[RACK])
    b.box((1.113, 0, 2.24), (0.018, 1.8, 0.08), mats[RACK])
    b.beam_xz(1.42, 2.05, 1.11, 2.20, -0.9, 0.035, 0.03, mats[STEEL])
    b.beam_xz(1.42, 2.05, 1.11, 2.20, 0.9, 0.035, 0.03, mats[STEEL])

    objects = finalize_builders(builders, collection)
    # lay the modules out in a row well outside the carriage, for inspection/export
    for index, name in enumerate(MODULE_NAMES):
        obj = objects.get(name)
        if not obj:
            continue
        obj.location = (8.0 + index * 3.4, 0.0, 0.0)
    return objects


# --------------------------------------------------------------------------
# export
# --------------------------------------------------------------------------

def export_fbx(collection, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.context.view_layer.update()
    bpy.ops.object.select_all(action="DESELECT")
    export_objects = [obj for obj in collection.all_objects if obj.type in {"EMPTY", "MESH"}]
    for obj in export_objects:
        obj.select_set(True)
    if export_objects:
        bpy.context.view_layer.objects.active = export_objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path,
        check_existing=False,
        use_selection=True,
        use_visible=False,
        use_active_collection=False,
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        use_space_transform=True,
        bake_space_transform=False,
        object_types={"EMPTY", "MESH"},
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        use_triangles=True,
        use_tspace=True,
        use_custom_props=True,
        add_leaf_bones=False,
        bake_anim=False,
        path_mode="AUTO",
        embed_textures=False,
        axis_forward="-Z",
        axis_up="Y",
    )
    bpy.ops.object.select_all(action="DESELECT")
    return path


# --------------------------------------------------------------------------
# QA
# --------------------------------------------------------------------------

def mesh_world_bounds(objects):
    lo = Vector((1e9, 1e9, 1e9))
    hi = Vector((-1e9, -1e9, -1e9))
    for obj in objects:
        if obj.type != "MESH":
            continue
        for v in obj.data.vertices:
            co = obj.matrix_world @ v.co
            lo = Vector((min(lo.x, co.x), min(lo.y, co.y), min(lo.z, co.z)))
            hi = Vector((max(hi.x, co.x), max(hi.y, co.y), max(hi.z, co.z)))
    return lo, hi


def camera_clearance(objects):
    """Return list of (object, overlap_count) where geometry enters the camera box."""
    depsgraph = bpy.context.evaluated_depsgraph_get()
    bm = bmesh.new()
    size = Vector((CAM_BOX[1] - CAM_BOX[0], CAM_BOX[3] - CAM_BOX[2], CAM_BOX[5] - CAM_BOX[4]))
    bmesh.ops.create_cube(bm, size=1.0)
    center = Vector(((CAM_BOX[0] + CAM_BOX[1]) / 2, (CAM_BOX[2] + CAM_BOX[3]) / 2, (CAM_BOX[4] + CAM_BOX[5]) / 2))
    for v in bm.verts:
        v.co = Vector((v.co.x * size.x, v.co.y * size.y, v.co.z * size.z)) + center
    probe_mesh = bpy.data.meshes.new("_qa_camera_box")
    bm.to_mesh(probe_mesh)
    bm.free()
    probe_bvh = BVHTree.FromPolygons([v.co.copy() for v in probe_mesh.vertices], [tuple(p.vertices) for p in probe_mesh.polygons])
    hits = []
    for obj in objects:
        if obj.type != "MESH":
            continue
        bvh = BVHTree.FromObject(obj, depsgraph)
        pairs = bvh.overlap(probe_bvh)
        if pairs:
            hits.append((obj.name, len(pairs)))
    bpy.data.meshes.remove(probe_mesh)
    return hits


def non_manifold_counts(mesh):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    boundary = sum(1 for e in bm.edges if len(e.link_faces) == 1)
    multi = sum(1 for e in bm.edges if len(e.link_faces) > 2)
    degenerate = sum(1 for f in bm.faces if f.calc_area() < 1e-9)
    bm.free()
    return boundary, multi, degenerate


def qa_report(objects, module_objects, mats, started):
    lines = []
    total_tris = 0
    per_object = []
    for name in sorted(objects):
        obj = objects[name]
        tris = tri_count(obj.data)
        total_tris += tris
        boundary, multi, degenerate = non_manifold_counts(obj.data)
        per_object.append((name, tris, len(obj.data.materials), boundary, multi, degenerate))

    lo, hi = mesh_world_bounds(objects.values())
    hits = camera_clearance(list(objects.values()))

    # closest geometry to the carriage centreline at body height
    min_aisle_x = 10.0
    for obj in objects.values():
        if obj.type != "MESH":
            continue
        for v in obj.data.vertices:
            co = obj.matrix_world @ v.co
            if 0.30 < co.z < 2.30 and abs(co.y) < 5.35:
                min_aisle_x = min(min_aisle_x, abs(co.x))

    # door opening clearance
    door_blockers = []
    for obj in objects.values():
        if obj.type != "MESH":
            continue
        for v in obj.data.vertices:
            co = obj.matrix_world @ v.co
            if abs(co.y) > 6.87 and abs(co.x) < 0.52 and 0.02 < co.z < 2.04:
                door_blockers.append((obj.name, tuple(round(c, 3) for c in co)))
                break

    lines.append("# Carriage kit QA")
    lines.append("")
    lines.append(f"Generated {time.strftime('%Y-%m-%d %H:%M:%S')} in {time.time() - started:.1f} s.")
    lines.append("")
    lines.append("## Dimensions")
    lines.append("")
    lines.append(f"- Bounds X: {lo.x:.3f} .. {hi.x:.3f} m (target +/-1.450)")
    lines.append(f"- Bounds Y (longitudinal): {lo.y:.3f} .. {hi.y:.3f} m (target +/-7.000)")
    lines.append(f"- Bounds Z (height): {lo.z:.3f} .. {hi.z:.3f} m (floor surface 0.000, interior ceiling 2.550)")
    lines.append(f"- Interior width at wall face: 2.900 m; aisle between seat fronts: {SEAT_FRONT * 2:.2f} m")
    lines.append(f"- Camera corridor: x {CAM_BOX[0]:.2f}..{CAM_BOX[1]:.2f}, y {CAM_BOX[2]:.1f}..{CAM_BOX[3]:.1f}, z {CAM_BOX[4]:.2f}..{CAM_BOX[5]:.2f}")
    lines.append(f"- Camera-corridor intersections: {'NONE' if not hits else hits}")
    lines.append(f"- Closest aisle geometry above 0.30 m: |x| = {min_aisle_x:.3f} m (must be >= 0.75)")
    lines.append(f"- Door-opening blockers (|y|>6.87, |x|<0.52, 0.02<z<2.04): {'NONE' if not door_blockers else door_blockers}")
    lines.append("")
    lines.append("## Triangles")
    lines.append("")
    lines.append(f"Total across {len(objects)} renderers: **{total_tris}**")
    lines.append("")
    lines.append("| Renderer | Triangles | Material slots | Boundary edges | Non-manifold | Degenerate |")
    lines.append("|---|---|---|---|---|---|")
    for name, tris, slots, boundary, multi, degenerate in per_object:
        lines.append(f"| {name} | {tris} | {slots} | {boundary} | {multi} | {degenerate} |")
    lines.append("")
    lines.append("Boundary edges are expected on the thin window panes and on parts that touch")
    lines.append("the floor/ceiling plane; everything else should be closed.")
    lines.append("")
    lines.append("## Materials and expected sRGB colours")
    lines.append("")
    lines.append("| Material | Expected sRGB | Roughness | Metallic | Notes |")
    lines.append("|---|---|---|---|---|")
    notes = {
        GLASS: "Set URP Lit surface type to Transparent (alpha 0.22) for the exterior backdrop.",
        DIFFUSER: "Warm emissive lamp; enable Emission in URP at strength ~2-4.",
        CHROME: "Shared by poles, handrails and seat grab bars.",
    }
    for spec in MATERIAL_SPECS:
        name, hex_color, rough, metal, emis, strength, alpha = spec
        lines.append(f"| {name} | {hex_color} | {rough:.2f} | {metal:.2f} | {notes.get(name, '')} |")
    lines.append("")
    lines.append("## Module library")
    lines.append("")
    for name in MODULE_NAMES:
        obj = module_objects.get(name)
        if obj:
            lines.append(f"- `{name}` - {tri_count(obj.data)} tris, {len(obj.data.materials)} slots")
    lines.append("")
    lines.append("## Export notes")
    lines.append("")
    lines.append("- `Carriage.fbx`: assembled carriage, 1 unit = 1 m, -Z forward / Y up, triangulated, tangents on.")
    lines.append(f"- `Carriage_Modules.fbx`: repeatable modules, same settings.")
    lines.append("- Unity mapping: Blender X -> Unity X, Blender Y -> Unity -Z, Blender Z -> Unity Y.")
    lines.append("- In Unity the root node arrives with Rotation X = -90; that is Blender's Z-up to Unity Y-up")
    lines.append("  conversion on the root. Keep `bakeAxisConversion: 0`: the saved Unity scene overrides the")
    lines.append("  prefab root to the same -90 degrees. The world footprint is X +/-1.45, Z +/-7, floor Y=0.")
    lines.append("- Collisions, lighting, exterior backdrop, door leaves, camera and scene stay with the parent agent.")
    lines.append("")
    with open(REPORT_OUT, "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines))
    return total_tris, hits


# --------------------------------------------------------------------------
# renders
# --------------------------------------------------------------------------

def setup_render_world():
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 960
    scene.render.resolution_y = 600
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    try:
        scene.view_settings.view_transform = "Khronos PBR Neutral"
    except Exception:
        scene.view_settings.view_transform = "AgX"
    scene.view_settings.look = "None"
    scene.view_settings.exposure = -0.55

    world = bpy.data.worlds.new("QA_World")
    world.use_nodes = True
    bg = world.node_tree.nodes["Background"]
    bg.inputs[0].default_value = (0.02, 0.025, 0.045, 1.0)
    bg.inputs[1].default_value = 1.0
    scene.world = world

    qa = new_collection("QA_LIGHTS")

    def area(name, loc, energy, color, size, size_y=None):
        data = bpy.data.lights.new(name, type="AREA")
        data.energy = energy
        data.color = color
        data.shape = "RECTANGLE"
        data.size = size
        data.size_y = size_y or size
        obj = bpy.data.objects.new(name, data)
        obj.location = loc
        qa.objects.link(obj)
        return obj

    for y in (-4.6, -1.5, 1.5, 4.6):
        light = area(f"QA_Ceiling_{y}", (0, y, 2.47), 38, (1.0, 0.78, 0.55), 1.6, 0.25)
        light.rotation_euler = (0, 0, 0)
    for y in (-5.5, 5.5):
        light = area(f"QA_Cool_{y}", (0.0, y, 1.4), 12, (0.55, 0.68, 1.0), 1.0, 1.0)
        light.rotation_euler = (math.radians(90 if y < 0 else -90), 0, 0)
    for y in (-3.0, 3.0):
        light = area(f"QA_CeilingBounce_{y}", (0.0, y, 2.32), 12, (1.0, 0.86, 0.68), 2.2, 0.4)
        light.rotation_euler = (math.radians(180), 0, 0)
    return qa


def add_camera(location, target, lens=22.0, ortho=None):
    cam_data = bpy.data.cameras.new("QA_Camera")
    cam_data.lens = lens
    if ortho:
        cam_data.type = "ORTHO"
        cam_data.ortho_scale = ortho
    cam = bpy.data.objects.new("QA_Camera", cam_data)
    bpy.context.scene.collection.objects.link(cam)
    cam.location = location
    direction = Vector(target) - Vector(location)
    cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    return cam


def render_views():
    os.makedirs(RENDER_DIR, exist_ok=True)
    scene = bpy.context.scene
    scene.render.filepath = os.path.join(RENDER_DIR, "01_aisle_forward.png")
    add_camera((0.18, -4.9, 1.58), (0.0, 3.0, 1.15), lens=20)
    bpy.ops.render.render(write_still=True)

    scene.render.filepath = os.path.join(RENDER_DIR, "02_aisle_reverse.png")
    add_camera((0.25, 4.9, 1.62), (0.0, -3.0, 1.2), lens=20)
    bpy.ops.render.render(write_still=True)

    scene.render.filepath = os.path.join(RENDER_DIR, "03_door_clock.png")
    add_camera((0.32, 4.25, 1.55), (0.0, 6.9, 1.75), lens=24)
    bpy.ops.render.render(write_still=True)

    # second end: confirms the clock, poster and door frame repeat symmetrically
    scene.render.filepath = os.path.join(RENDER_DIR, "03b_door_clock_reverse.png")
    add_camera((-0.32, -4.25, 1.55), (0.0, -6.9, 1.75), lens=24)
    bpy.ops.render.render(write_still=True)

    scene.render.filepath = os.path.join(RENDER_DIR, "04_seat_detail.png")
    add_camera((0.1, 0.55, 1.35), (1.1, 2.1, 0.65), lens=28)
    bpy.ops.render.render(write_still=True)

    # plan view from just under the ceiling so the floor and layout stay visible
    scene.render.resolution_x = 620
    scene.render.resolution_y = 1000
    scene.render.filepath = os.path.join(RENDER_DIR, "05_plan.png")
    add_camera((0, 0, 2.40), (0, 0, 0), lens=50, ortho=14.9)
    bpy.ops.render.render(write_still=True)
    scene.render.resolution_x = 960
    scene.render.resolution_y = 600


# --------------------------------------------------------------------------
# main
# --------------------------------------------------------------------------

def main():
    started = time.time()
    scene = setup_scene()
    mats = build_materials()

    assembled = new_collection("ASSEMBLED")
    modules = new_collection("MODULES")

    root, objects = build_assembled(assembled, mats)
    module_objects = build_modules(modules, mats)
    module_root = bpy.data.objects.new("ModuleLibrary", None)
    module_root.empty_display_type = "PLAIN_AXES"
    modules.objects.link(module_root)
    parent_to_root(module_root, module_objects)

    # keep both collections visible in the .blend; the FBX export is selection based
    total_tris, hits = qa_report(objects, module_objects, mats, started)

    os.makedirs(UNITY_DIR, exist_ok=True)
    export_fbx(assembled, UNITY_FBX)
    export_fbx(modules, MODULE_FBX)

    bpy.ops.wm.save_as_mainfile(filepath=BLEND_OUT)

    if not SKIP_RENDERS:
        setup_render_world()
        render_views()

    print(f"CARRIAGE_BUILD_OK tris={total_tris} camera_hits={len(hits)} "
          f"fbx={UNITY_FBX} blend={BLEND_OUT}")


if __name__ == "__main__":
    main()
