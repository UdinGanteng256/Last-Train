"""Build stylized 1.68 m adult Yuna character, rig, animations, .blend, and Unity FBX.

Run headless:
  /Applications/Blender.app/Contents/MacOS/Blender --background --factory-startup \
      --python-exit-code 1 -P "ArtSource/Hero/build_yuna.py"
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.abspath(os.path.join(SCRIPT_DIR, "..", ".."))
TEX_DIR = os.path.join(SCRIPT_DIR, "textures")
BLEND_PATH = os.path.join(SCRIPT_DIR, "Yuna.blend")
FBX_PATH = os.path.join(PROJECT_ROOT, "Assets", "_Game", "Art", "Hero", "Yuna.fbx")

sys.path.insert(0, SCRIPT_DIR)
import generate_yuna_textures  # noqa: E402


# ---------------------------------------------------------------------------
# BMesh parametric helpers
# ---------------------------------------------------------------------------

def _ensure_uv(bm):
    uv = bm.loops.layers.uv.get("UVMap")
    if uv is None:
        uv = bm.loops.layers.uv.new("UVMap")
    return uv


def _assign_face_mat_and_uv(face, mat_idx, uv_layer, uvs):
    face.material_index = mat_idx
    face.smooth = True
    for loop, uv_co in zip(face.loops, uvs):
        loop[uv_layer].uv = uv_co


def _add_loft(bm, uv_layer, rings, ring_uvs, mat_idx, cap_start=False, cap_end=False, closed_u=True):
    """Loft a sequence of rings of equal length N into quads, assigning exact UVs.

    rings: list of list[Vector] (length R, each N)
    ring_uvs: list of list[(u, v)] (length R, each N+1 if closed_u else N)
    """
    n = len(rings[0])
    v_rings = [[bm.verts.new(p) for p in ring] for ring in rings]

    for r in range(len(v_rings) - 1):
        a = v_rings[r]
        b = v_rings[r + 1]
        ua = ring_uvs[r]
        ub = ring_uvs[r + 1]
        seg_count = n if closed_u else (n - 1)
        for i in range(seg_count):
            j = (i + 1) % n
            va0, va1 = a[i], a[j]
            vb1, vb0 = b[j], b[i]
            # Avoid degenerate zero-area faces if tip verts overlap
            verts = [va0, va1, vb1, vb0]
            if len({v for v in verts}) < 3:
                continue
            try:
                f = bm.faces.new(verts)
            except ValueError:
                continue
            _assign_face_mat_and_uv(f, mat_idx, uv_layer, [ua[i], ua[i + 1], ub[i + 1], ub[i]])

    def _cap(ring_v, ring_u, flip=False):
        center_co = sum((v.co for v in ring_v), Vector()) / len(ring_v)
        vc = bm.verts.new(center_co)
        u_avg = sum(uv[0] for uv in ring_u[:n]) / n
        v_avg = sum(uv[1] for uv in ring_u[:n]) / n
        # Offset cap center slightly in V so UV triangles have non-zero area
        uc = (u_avg, min(0.999, max(0.001, v_avg + (-0.002 if flip else 0.002))))
        for i in range(n):
            j = (i + 1) % n
            verts = [ring_v[j], ring_v[i], vc] if flip else [ring_v[i], ring_v[j], vc]
            uvs = [ring_u[i + 1], ring_u[i], uc] if flip else [ring_u[i], ring_u[i + 1], uc]
            try:
                f = bm.faces.new(verts)
                _assign_face_mat_and_uv(f, mat_idx, uv_layer, uvs)
            except ValueError:
                pass

    if cap_start:
        _cap(v_rings[0], ring_uvs[0], flip=True)
    if cap_end:
        _cap(v_rings[-1], ring_uvs[-1], flip=False)
    return v_rings


def _ellipse_ring(cx, cy, z, rx, ry_f, ry_b, n=24, pinch_y=0.0):
    """Build an anatomical cross-section ring (CCW seen from +Z). Front is -Y."""
    pts = []
    for i in range(n):
        ang = (2.0 * math.pi * i) / n
        # ang=0 -> +X, ang=pi/2 -> +Y (back), ang=pi -> -X, ang=3pi/2 -> -Y (front)
        ca = math.cos(ang)
        sa = math.sin(ang)
        x = cx + rx * ca
        ry = ry_b if sa >= 0.0 else ry_f
        y = cy + ry * sa
        if pinch_y != 0.0 and sa < 0.0:
            # Subtle sternum/cleavage or chin shaping along center front
            y += pinch_y * (abs(sa) ** 3)
        pts.append(Vector((x, y, z)))
    return pts


def _tube_along_path(bm, uv_layer, path_pts, radii, mat_idx, n=10, u_box=(0.1, 0.9, 0.1, 0.9),
                     cap_start=True, cap_end=True, flatten_y=1.0):
    """Sweep a smooth tube along 3D path_pts with given (rx, ry) or scalar radii."""
    rings = []
    ring_uvs = []
    u0, u1, v0, v1 = u_box
    m = len(path_pts)
    for k, p in enumerate(path_pts):
        if k == 0:
            tangent = (path_pts[1] - path_pts[0]).normalized()
        elif k == m - 1:
            tangent = (path_pts[-1] - path_pts[-2]).normalized()
        else:
            tangent = (path_pts[k + 1] - path_pts[k - 1]).normalized()

        # Pick reference axis least aligned with tangent so cross product never collapses
        ax = min((abs(tangent.x), Vector((1, 0, 0))),
                 (abs(tangent.y), Vector((0, 1, 0))),
                 (abs(tangent.z), Vector((0, 0, 1))), key=lambda item: item[0])[1]
        side = tangent.cross(ax).normalized()
        up = side.cross(tangent).normalized()

        r = radii[k]
        rx, ry = (r, r * flatten_y) if isinstance(r, (int, float)) else r
        ring = []
        uvs = []
        v_coord = v1 - (v1 - v0) * (k / max(1, m - 1))
        for i in range(n):
            ang = (2.0 * math.pi * i) / n
            pt = p + side * (rx * math.cos(ang)) + up * (ry * math.sin(ang))
            ring.append(pt)
            uvs.append((u0 + (u1 - u0) * (i / n), v_coord))
        uvs.append((u1, v_coord))
        rings.append(ring)
        ring_uvs.append(uvs)

    return _add_loft(bm, uv_layer, rings, ring_uvs, mat_idx, cap_start=cap_start, cap_end=cap_end, closed_u=True)


def _add_hair_strand(bm, uv_layer, spine_pts, widths, thicknesses, mat_idx, u_box=(0.05, 0.95, 0.05, 0.95)):
    """Create a sculpted anime hair lock (diamond/hex cross-section) tapering cleanly to tip."""
    n = 6
    rings = []
    ring_uvs = []
    u0, u1, v0, v1 = u_box
    m = len(spine_pts)

    for k, p in enumerate(spine_pts):
        if k == 0:
            t = (spine_pts[1] - spine_pts[0]).normalized()
        elif k == m - 1:
            t = (spine_pts[-1] - spine_pts[-2]).normalized()
        else:
            t = (spine_pts[k + 1] - spine_pts[k - 1]).normalized()

        # Align width perpendicular to radial/outward direction from head center
        outward = Vector((p.x, p.y, 0.0))
        if outward.length < 1e-4:
            outward = Vector((0.0, 1.0, 0.0))
        outward.normalize()
        side = outward.cross(t)
        if side.length < 1e-4:
            side = Vector((1.0, 0.0, 0.0))
        side.normalize()
        normal = t.cross(side).normalized()

        w = widths[k]
        th = thicknesses[k]
        # Hexagonal anime hair lock profile (sharp outer ridge, fuller back)
        profile = [
            (w, 0.0),
            (0.45 * w, th),
            (-0.45 * w, th),
            (-w, 0.0),
            (-0.45 * w, -0.65 * th),
            (0.45 * w, -0.65 * th),
        ]
        ring = [p + side * px + normal * py for px, py in profile]
        v_coord = v1 - (v1 - v0) * (k / max(1, m - 1))
        uvs = [(u0 + (u1 - u0) * (i / n), v_coord) for i in range(n + 1)]
        rings.append(ring)
        ring_uvs.append(uvs)

    _add_loft(bm, uv_layer, rings, ring_uvs, mat_idx, cap_start=True, cap_end=True, closed_u=True)


def _add_uv_sphere(bm, uv_layer, center, radius_xyz, mat_idx, u_box, segs=12, rings_n=8):
    cx, cy, cz = center
    rx, ry, rz = radius_xyz
    u0, u1, v0, v1 = u_box
    rings = []
    ring_uvs = []
    for r in range(1, rings_n):
        phi = math.pi * (r / rings_n)  # 0 (top) to pi (bottom)
        z = cz + rz * math.cos(phi)
        rad = math.sin(phi)
        v_coord = v1 - (v1 - v0) * (r / rings_n)
        ring = []
        uvs = []
        for s in range(segs):
            th = 2.0 * math.pi * (s / segs)
            ring.append(Vector((cx + rx * rad * math.cos(th), cy + ry * rad * math.sin(th), z)))
            uvs.append((u0 + (u1 - u0) * (s / segs), v_coord))
        uvs.append((u1, v_coord))
        rings.append(ring)
        ring_uvs.append(uvs)
    # Reverse order so top-to-bottom normals face outward
    rings.reverse()
    ring_uvs.reverse()
    _add_loft(bm, uv_layer, rings, ring_uvs, mat_idx, cap_start=True, cap_end=True, closed_u=True)


# ---------------------------------------------------------------------------
# Character Part Builders (1.68 m adult female, facing -Y, ground Z=0)
# ---------------------------------------------------------------------------

def build_head_and_neck(bm, uv_layer, mat_body=0):
    """Build refined anime adult female head, neck, and ears."""
    # Neck: Z = 1.385 (inside turtleneck collar) to 1.460 (into jaw/skull base)
    neck_specs = [
        (1.385, 0.0, 0.008, 0.044, 0.043, 0.043),
        (1.415, 0.0, 0.006, 0.041, 0.040, 0.040),
        (1.445, 0.0, 0.004, 0.040, 0.040, 0.041),
        (1.465, 0.0, 0.000, 0.043, 0.043, 0.045),
    ]
    n_neck = 20
    neck_rings, neck_uvs = [], []
    for idx, (z, cx, cy, rx, ry_f, ry_b) in enumerate(neck_specs):
        neck_rings.append(_ellipse_ring(cx, cy, z, rx, ry_f, ry_b, n=n_neck))
        v = 0.85 - 0.15 * (idx / (len(neck_specs) - 1))
        neck_uvs.append([(0.84 + 0.12 * (i / n_neck), v) for i in range(n_neck + 1)])
    _add_loft(bm, uv_layer, neck_rings, neck_uvs, mat_body, cap_start=True, cap_end=True)

    # Head: Z = 1.438 (petite chin) to 1.648 (crown)
    # Use 36 segments around so front face has dense smooth curvature & clean UV mapping
    n_head = 36
    # (z, cy, rx, ry_f, ry_b, front_jaw_sharpness, nose_bump, lip_bump)
    head_slices = [
        (1.438, -0.015, 0.014, 0.048, 0.020, 0.005, 0.000, 0.000),  # chin tip
        (1.448, -0.010, 0.036, 0.062, 0.036, 0.004, 0.000, 0.000),  # lower jaw
        (1.466, -0.005, 0.053, 0.070, 0.052, 0.002, 0.000, 0.002),  # mouth/jaw
        (1.484, -0.002, 0.064, 0.074, 0.066, 0.000, 0.003, 0.003),  # upper lip / cheek
        (1.504,  0.000, 0.069, 0.077, 0.074, 0.000, 0.011, 0.000),  # anime nose tip
        (1.522,  0.000, 0.071, 0.076, 0.079, 0.000, 0.004, 0.000),  # lower eye socket
        (1.540,  0.000, 0.072, 0.076, 0.082, 0.000, 0.002, 0.000),  # eye line
        (1.560,  0.002, 0.073, 0.077, 0.084, 0.000, 0.000, 0.000),  # brow ridge
        (1.586,  0.004, 0.072, 0.076, 0.084, 0.000, 0.000, 0.000),  # forehead
        (1.615,  0.006, 0.064, 0.068, 0.076, 0.000, 0.000, 0.000),  # upper cranium
        (1.638,  0.008, 0.044, 0.048, 0.056, 0.000, 0.000, 0.000),  # near crown
        (1.648,  0.008, 0.016, 0.018, 0.022, 0.000, 0.000, 0.000),  # crown cap
    ]

    # Build rings with UV seam at exact back (+Y, ang = pi/2)
    # Let's start i=0 at ang = pi/2 (+Y, back) going CCW so seam is at back of head!
    head_rings = []
    head_uvs = []
    for z, cy, rx, ry_f, ry_b, jaw_s, nose_b, lip_b in head_slices:
        ring = []
        uvs = []
        v_uv = 0.14 + ((z - 1.438) / (1.648 - 1.438)) * 0.78
        for i in range(n_head):
            # frac in [0, 1): 0 is back (+Y), 0.5 is front (-Y)
            frac = i / n_head
            ang = 0.5 * math.pi + 2.0 * math.pi * frac
            ca = math.cos(ang)
            sa = math.sin(ang)
            x = rx * ca
            ry = ry_b if sa >= 0.0 else ry_f
            y = cy + ry * sa

            # Front (-Y) facial sculpting
            if sa < 0.0:
                front_w = max(0.0, -sa)
                # Subtle V-chin forward taper
                y -= jaw_s * (front_w ** 2)
                # Delicate anime nose ridge (narrow in X)
                if nose_b > 0.0:
                    y -= nose_b * math.exp(-((x / 0.012) ** 2)) * (front_w ** 4)
                # Subtle lip fullness
                if lip_b > 0.0:
                    y -= lip_b * math.exp(-((x / 0.018) ** 2)) * (front_w ** 4)

            ring.append(Vector((x, y, z)))

            # Map theta = atan2(x, -y) in [-pi, pi] to u in [0.03, 0.47]
            # Wait: at seam i=0 (theta = +pi or -pi), use i/n_head to keep seam clean!
            theta = math.atan2(x, -cy - (y - cy))
            # Use exact signed angle from front (-Y):
            # frac=0 -> -pi (right-back), frac=0.25 -> -pi/2 (right), frac=0.5 -> 0 (front), frac=0.75 -> +pi/2 (left), frac=1 -> +pi (left-back)
            signed_ang = (frac - 0.5) * 2.0 * math.pi
            # Wait: let's check sign of x at frac=0.75 (ang = 0.5pi + 1.5pi = 2pi -> ca=+1 -> +X = LEFT!)
            # So frac=0.75 has x > 0 (character's left) and signed_ang > 0 -> u > 0.25!
            # And frac=0.25 has x < 0 (character's right) and signed_ang < 0 -> u < 0.25!
            if abs(signed_ang) <= 1.35:
                u_uv = 0.25 + (signed_ang / 1.35) * 0.155
            elif signed_ang > 1.35:
                u_uv = 0.405 + ((signed_ang - 1.35) / (math.pi - 1.35)) * 0.065
            else:
                u_uv = 0.095 - ((-1.35 - signed_ang) / (math.pi - 1.35)) * 0.065
            uvs.append((u_uv, v_uv))

        # Closing seam UV (frac = 1.0 -> signed_ang = +pi -> u = 0.47)
        uvs.append((0.47, v_uv))
        head_rings.append(ring)
        head_uvs.append(uvs)

    _add_loft(bm, uv_layer, head_rings, head_uvs, mat_body, cap_start=True, cap_end=True, closed_u=True)

    # Stylized ears at (±0.072, 0.005, 1.515)
    for side in (-1.0, 1.0):
        _add_uv_sphere(
            bm, uv_layer,
            center=(side * 0.072, 0.005, 1.518),
            radius_xyz=(0.011, 0.015, 0.025),
            mat_idx=mat_body,
            u_box=(0.84, 0.96, 0.40, 0.70),
            segs=10, rings_n=6,
        )


def build_legs_and_pelvis(bm, uv_layer, mat_body=0):
    """Build under-skirt pelvis, bare upper thighs, and dark thigh-high stockings down into boots."""
    # Pelvis block hidden comfortably inside high-waist skirt (Z=0.815..0.935)
    n_pelvis = 20
    pelvis_slices = [
        (0.815, 0.0, 0.005, 0.125, 0.075, 0.095),
        (0.855, 0.0, 0.005, 0.132, 0.080, 0.102),
        (0.900, 0.0, 0.004, 0.118, 0.074, 0.088),
        (0.935, 0.0, 0.003, 0.095, 0.065, 0.072),
    ]
    p_rings, p_uvs = [], []
    for idx, (z, cx, cy, rx, ry_f, ry_b) in enumerate(pelvis_slices):
        p_rings.append(_ellipse_ring(cx, cy, z, rx, ry_f, ry_b, n=n_pelvis))
        v = 0.85 + 0.10 * (idx / (len(pelvis_slices) - 1))
        p_uvs.append([(0.54 + 0.24 * (i / n_pelvis), v) for i in range(n_pelvis + 1)])
    _add_loft(bm, uv_layer, p_rings, p_uvs, mat_body, cap_start=True, cap_end=True)

    # Legs (Left +X and Right -X): from Z=0.145 (inside boot shaft) up to Z=0.840 (into pelvis)
    # UV v maps Z=0.145 -> 0.05, Z=0.715 (stocking cuff) -> 0.720, Z=0.840 -> 0.90!
    n_leg = 20
    # (z, cx_abs, cy, rx, ry_f, ry_b)
    leg_slices = [
        (0.145, 0.080,  0.008, 0.032, 0.035, 0.035),  # tucked inside boot shaft
        (0.200, 0.080,  0.006, 0.034, 0.036, 0.038),  # ankle/boot top
        (0.275, 0.080,  0.006, 0.041, 0.040, 0.044),  # lower calf
        (0.355, 0.080,  0.008, 0.049, 0.045, 0.053),  # calf peak
        (0.425, 0.080,  0.002, 0.046, 0.045, 0.047),  # below knee
        (0.480, 0.080, -0.004, 0.047, 0.048, 0.047),  # knee
        (0.560, 0.080, -0.004, 0.056, 0.056, 0.058),  # lower thigh
        (0.640, 0.080, -0.002, 0.065, 0.064, 0.068),  # mid thigh
        (0.680, 0.080,  0.000, 0.069, 0.067, 0.072),  # stocking cuff bottom
        (0.715, 0.080,  0.000, 0.072, 0.070, 0.075),  # stocking cuff top
        (0.765, 0.080,  0.002, 0.075, 0.072, 0.078),  # bare upper thigh
        (0.840, 0.074,  0.004, 0.074, 0.073, 0.080),  # hip join inside pelvis
    ]

    for side in (-1.0, 1.0):
        l_rings, l_uvs = [], []
        for z, cx_abs, cy, rx, ry_f, ry_b in leg_slices:
            l_rings.append(_ellipse_ring(side * cx_abs, cy, z, rx, ry_f, ry_b, n=n_leg))
            # v = 0.05 at z=0.145, 0.72 at z=0.715, 0.90 at z=0.840
            if z <= 0.715:
                v = 0.05 + ((z - 0.145) / (0.715 - 0.145)) * 0.67
            else:
                v = 0.72 + ((z - 0.715) / (0.840 - 0.715)) * 0.18
            uvs = []
            for i in range(n_leg):
                # Map front (-Y, ang=3pi/2 -> i/n = 0.75) to u=0.66 (sheer highlight center)
                ang = (2.0 * math.pi * i) / n_leg
                # frontness = -sin(ang) in [-1, 1]; map around 0.66
                # Use smooth periodic mapping peaking at front (-Y)
                front_dist = abs(math.atan2(math.cos(ang), -math.sin(ang))) / math.pi  # 0 at front, 1 at back
                u = 0.66 - 0.13 * front_dist if math.cos(ang) < 0 else 0.66 + 0.13 * front_dist
                uvs.append((u, v))
            # Seam at i=0 (ang=0 -> +X)
            uvs.append((0.66 + 0.13 * 0.5, v))
            l_uvs.append(uvs)
        _add_loft(bm, uv_layer, l_rings, l_uvs, mat_body, cap_start=True, cap_end=True)


def build_turtleneck_and_arms(bm, uv_layer, mat_outfit=1, mat_body=0):
    """Build lavender ribbed turtleneck top (with folded collar), A-pose sleeves, and anime hands."""
    # Torso turtleneck: Z = 0.955 (tucked inside skirt) up to 1.442 (high collar), folded rim inside
    n_torso = 28
    # (z, cy, rx, ry_f, ry_b, pinch_y)
    torso_slices = [
        (0.955,  0.002, 0.098, 0.068, 0.070, 0.000),  # tucked into skirt
        (1.005,  0.002, 0.096, 0.068, 0.068, 0.000),  # slim waist
        (1.070,  0.000, 0.106, 0.074, 0.070, 0.000),  # ribcage
        (1.135, -0.004, 0.118, 0.088, 0.074, 0.004),  # underbust
        (1.195, -0.012, 0.136, 0.115, 0.078, 0.010),  # bust peak (fitted anime sweater)
        (1.255, -0.008, 0.138, 0.102, 0.078, 0.006),  # upper bust
        (1.315,  0.002, 0.146, 0.082, 0.076, 0.000),  # chest / shoulder base
        (1.365,  0.006, 0.132, 0.066, 0.068, 0.000),  # upper chest / trap slope
        (1.390,  0.008, 0.056, 0.052, 0.052, 0.000),  # collar base
        (1.425,  0.006, 0.050, 0.049, 0.049, 0.000),  # collar mid
        (1.445,  0.005, 0.049, 0.048, 0.048, 0.000),  # collar top lip
        (1.430,  0.005, 0.044, 0.044, 0.044, 0.000),  # inner folded turtleneck lip
    ]
    t_rings, t_uvs = [], []
    for idx, (z, cy, rx, ry_f, ry_b, pinch) in enumerate(torso_slices):
        t_rings.append(_ellipse_ring(0.0, cy, z, rx, ry_f, ry_b, n=n_torso, pinch_y=pinch))
        v = 0.04 + 0.52 * (idx / (len(torso_slices) - 1))
        t_uvs.append([(0.04 + 0.42 * (i / n_torso), v) for i in range(n_torso + 1)])
    _add_loft(bm, uv_layer, t_rings, t_uvs, mat_outfit, cap_start=True, cap_end=True)

    # Sleeves & Hands in clean 30-deg A-pose
    # Shoulder joint at (±0.142, 0.010, 1.340) -> Elbow (±0.365, 0.019, 1.218) -> Wrist (±0.558, -0.005, 1.103)
    for side in (-1.0, 1.0):
        p_sh = Vector((side * 0.112, 0.008, 1.326))
        p_del = Vector((side * 0.168, 0.011, 1.318))
        p_ua = Vector((side * 0.268, 0.016, 1.268))
        p_el = Vector((side * 0.365, 0.019, 1.218))
        p_fa = Vector((side * 0.465, 0.008, 1.158))
        p_wr = Vector((side * 0.558, -0.005, 1.103))
        p_cuff_lip = Vector((side * 0.562, -0.006, 1.101))
        p_cuff_in = Vector((side * 0.548, -0.004, 1.109))

        sleeve_pts = [p_sh, p_del, p_ua, p_el, p_fa, p_wr, p_cuff_lip, p_cuff_in]
        sleeve_r = [0.044, 0.045, 0.039, 0.035, 0.033, 0.030, 0.032, 0.023]
        _tube_along_path(
            bm, uv_layer, sleeve_pts, sleeve_r, mat_outfit, n=16,
            u_box=(0.04, 0.44, 0.04, 0.54), cap_start=True, cap_end=True, flatten_y=0.92
        )

        # Bare wrist + stylized anime palm + relaxed fingers
        arm_dir = (p_wr - p_el).normalized()
        # Slight relaxed downward droop for hand
        hand_dir = (arm_dir + Vector((0.0, -0.10, -0.14))).normalized()
        up_vec = Vector((0.0, 0.0, 1.0))
        palm_front = hand_dir.cross(up_vec).normalized()  # perpendicular across palm width
        if side < 0:
            palm_front = -palm_front
        palm_thick = palm_front.cross(hand_dir).normalized()  # dorsal/palmar normal

        w_in = p_wr - arm_dir * 0.015
        w_out = p_wr + hand_dir * 0.012
        palm_mid = p_wr + hand_dir * 0.042
        knuckles = p_wr + hand_dir * 0.072

        # Palm loft
        palm_pts = [w_in, w_out, palm_mid, knuckles]
        palm_radii = [(0.021, 0.017), (0.022, 0.015), (0.028, 0.013), (0.028, 0.011)]
        _tube_along_path(
            bm, uv_layer, palm_pts, palm_radii, mat_body, n=12,
            u_box=(0.83, 0.96, 0.04, 0.35), cap_start=True, cap_end=True
        )

        # 4 slim relaxed fingers (index, middle, ring, pinky) + thumb
        # Note: thumb points slightly forward (-Y) and inward
        f_specs = [
            # (offset_across_palm, length, r_base)
            (-0.018, 0.064, 0.0062),  # index (front -Y side)
            (-0.006, 0.070, 0.0064),  # middle
            ( 0.007, 0.065, 0.0060),  # ring
            ( 0.019, 0.052, 0.0052),  # pinky
        ]
        # Make sure thumb & index are on the -Y (anterior/front) side of the palm!
        # Let's determine exact anterior vector (-Y-ish):
        ant = Vector((0.0, -1.0, 0.0))
        ant = (ant - hand_dir * ant.dot(hand_dir)).normalized()
        dors = hand_dir.cross(ant * side).normalized()

        for f_idx, (off, flen, fr) in enumerate(f_specs):
            # -off*ant puts index at front (-Y) and pinky at back (+Y)
            base = knuckles - ant * off - dors * 0.002
            p1 = base + hand_dir * (flen * 0.45) - dors * 0.005
            p2 = base + hand_dir * (flen * 0.85) - dors * 0.015
            tip = base + hand_dir * flen - dors * 0.024
            _tube_along_path(
                bm, uv_layer, [base - hand_dir * 0.005, p1, p2, tip],
                [fr, fr * 0.85, fr * 0.72, fr * 0.48], mat_body, n=8,
                u_box=(0.84, 0.95, 0.04, 0.25), cap_start=True, cap_end=True
            )

        # Thumb on anterior (-Y) edge
        t_base = w_out + ant * 0.020 - dors * 0.006
        t_mid = t_base + hand_dir * 0.028 + ant * 0.014 - dors * 0.006
        t_tip = t_mid + hand_dir * 0.024 + ant * 0.006 - dors * 0.008
        _tube_along_path(
            bm, uv_layer, [t_base - hand_dir * 0.008, t_base, t_mid, t_tip],
            [0.0078, 0.0075, 0.0065, 0.0046], mat_body, n=8,
            u_box=(0.84, 0.95, 0.04, 0.25), cap_start=True, cap_end=True
        )


def build_slit_skirt(bm, uv_layer, mat_outfit=1):
    """Build dark high-waist mini skirt (Z=0.675..0.995) with right-side (-X) high slit.

    Constructed as a watertight 3.5 mm thick garment shell so it has zero open boundary edges
    and renders cleanly from all angles (no single-sided backface culling in Unity).
    """
    # Slice definitions: (z, cy, rx, ry_f, ry_b)
    slices = [
        (0.675, 0.005, 0.172, 0.118, 0.126),  # bottom hem (+8 mm front thigh clearance)
        (0.735, 0.005, 0.167, 0.114, 0.124),
        (0.800, 0.005, 0.160, 0.108, 0.120),
        (0.855, 0.005, 0.151, 0.101, 0.115),  # slit apex height
        (0.910, 0.004, 0.137, 0.090, 0.101),  # upper hip
        (0.955, 0.003, 0.119, 0.079, 0.085),  # waistband bottom
        (0.995, 0.002, 0.112, 0.076, 0.080),  # high waist top
    ]
    thickness = 0.0035
    n_u = 36
    # Start u sweep at right-side (-X, ang = pi) so the slit opening sits cleanly at the u-boundaries!
    # Wait: if i=0..n_u sweeps around from right side (-X, ang=pi) -> front (-Y) -> left (+X) -> back (+Y) -> back to -X:
    # For z < 0.855, we open an inverted-V gap around ang=pi (i=0 and i=n_u)!
    # At z >= 0.855, the ring is closed! To make topology super clean without T-junctions:
    # Keep n_u points on EVERY ring, and for z >= 0.855 the gap angle is 0 (first & last point coincide -> merge or bridge)!
    # Even simpler: keep gap_angle = 0.02 rad at z=0.855..0.995? No, merging/stitching or keeping a tiny 0.004 rad overlap?
    # Better: stitch the slit cleanly by having two separate sub-lofts or merging seam verts above z=0.855!
    # Actually, let's build an open C-arc from i=0..n_u for ALL z, where at z=0.675..0.855 the gap narrows to 0 at z=0.855,
    # and for z >= 0.855 i=0 and i=n_u share the exact same vertex on -X!
    outer_verts = []
    inner_verts = []

    for s_idx, (z, cy, rx, ry_f, ry_b) in enumerate(slices):
        # Slit half-angle on -X (ang = pi): 0.28 rad (~16 deg each side = 32 deg slit) at z=0.675 -> 0.0 at z>=0.855
        if z < 0.855:
            t_slit = (0.855 - z) / (0.855 - 0.675)  # 1 at hem, 0 at apex
            half_gap = 0.26 * (t_slit ** 0.85)
        else:
            half_gap = 0.0

        row_out = []
        row_in = []
        for i in range(n_u + 1):
            if half_gap == 0.0 and i == n_u:
                # Reuse i=0 vertex so ring is seamlessly welded above slit apex!
                row_out.append(row_out[0])
                row_in.append(row_in[0])
                continue
            frac = i / n_u
            # Sweep from ang = pi + half_gap (front side of -X slit) -> 3pi/2 (-Y front) -> 2pi (+X) -> 5pi/2 (+Y back) -> 3pi - half_gap (back side of -X slit)
            ang = (math.pi + half_gap) + frac * (2.0 * math.pi - 2.0 * half_gap)
            ca = math.cos(ang)
            sa = math.sin(ang)
            ry = ry_b if sa >= 0.0 else ry_f
            # Subtle slit edge curl/overlap lip on the front flap for character-sheet fidelity
            lip_out = 0.0
            if z < 0.855 and frac < 0.08:
                lip_out = 0.005 * (1.0 - frac / 0.08) * ((0.855 - z) / 0.18)
            po = Vector(((rx + lip_out) * ca, cy + (ry + lip_out) * sa, z))
            pi_ = Vector(((rx - thickness) * ca, cy + (ry - thickness) * sa, z))
            row_out.append(bm.verts.new(po))
            row_in.append(bm.verts.new(pi_))
        outer_verts.append(row_out)
        inner_verts.append(row_in)

    def _uv_skirt(i, s_idx):
        u = 0.54 + 0.42 * (i / n_u)
        v = 0.04 + 0.52 * (s_idx / (len(slices) - 1))
        return (u, v)

    # Outer wall & Inner wall
    for s_idx in range(len(slices) - 1):
        for i in range(n_u):
            # Outer face (CCW outward)
            vo = [outer_verts[s_idx][i], outer_verts[s_idx][i + 1], outer_verts[s_idx + 1][i + 1], outer_verts[s_idx + 1][i]]
            fo = bm.faces.new(vo)
            _assign_face_mat_and_uv(fo, mat_outfit, uv_layer, [
                _uv_skirt(i, s_idx), _uv_skirt(i + 1, s_idx), _uv_skirt(i + 1, s_idx + 1), _uv_skirt(i, s_idx + 1)
            ])
            # Inner face (reversed winding -> inward)
            vi = [inner_verts[s_idx][i + 1], inner_verts[s_idx][i], inner_verts[s_idx + 1][i], inner_verts[s_idx + 1][i + 1]]
            fi = bm.faces.new(vi)
            _assign_face_mat_and_uv(fi, mat_outfit, uv_layer, [
                _uv_skirt(i + 1, s_idx), _uv_skirt(i, s_idx), _uv_skirt(i, s_idx + 1), _uv_skirt(i + 1, s_idx + 1)
            ])

    # Cap bottom hem (s_idx=0) & top waistband rim (s_idx=-1) with non-zero UV area
    for i in range(n_u):
        u0, v0 = _uv_skirt(i, 0)
        u1, _ = _uv_skirt(i + 1, 0)
        fb = bm.faces.new([inner_verts[0][i], inner_verts[0][i + 1], outer_verts[0][i + 1], outer_verts[0][i]])
        _assign_face_mat_and_uv(fb, mat_outfit, uv_layer, [(u0, v0), (u1, v0), (u1, v0 + 0.004), (u0, v0 + 0.004)])

        ut0, vt0 = _uv_skirt(i, len(slices) - 1)
        ut1, _ = _uv_skirt(i + 1, len(slices) - 1)
        ft = bm.faces.new([outer_verts[-1][i], outer_verts[-1][i + 1], inner_verts[-1][i + 1], inner_verts[-1][i]])
        _assign_face_mat_and_uv(ft, mat_outfit, uv_layer, [(ut0, vt0), (ut1, vt0), (ut1, vt0 - 0.004), (ut0, vt0 - 0.004)])

    # Cap the two diagonal slit edges (i=0 and i=n_u for s_idx=0..3 where z <= 0.855)
    for s_idx in range(3):  # intervals 0->1, 1->2, 2->3 (apex at s_idx=3 has merged verts)
        ua0, va0 = _uv_skirt(0, s_idx)
        ua1, va1 = _uv_skirt(0, s_idx + 1)
        ub0, vb0 = _uv_skirt(n_u, s_idx)
        ub1, vb1 = _uv_skirt(n_u, s_idx + 1)
        if s_idx < 2:
            f_front = bm.faces.new([outer_verts[s_idx][0], outer_verts[s_idx + 1][0], inner_verts[s_idx + 1][0], inner_verts[s_idx][0]])
            _assign_face_mat_and_uv(f_front, mat_outfit, uv_layer, [(ua0, va0), (ua1, va1), (ua1 + 0.004, va1), (ua0 + 0.004, va0)])
            f_back = bm.faces.new([inner_verts[s_idx][n_u], inner_verts[s_idx + 1][n_u], outer_verts[s_idx + 1][n_u], outer_verts[s_idx][n_u]])
            _assign_face_mat_and_uv(f_back, mat_outfit, uv_layer, [(ub0 - 0.004, vb0), (ub1 - 0.004, vb1), (ub1, vb1), (ub0, vb0)])
        else:
            f_front = bm.faces.new([outer_verts[2][0], outer_verts[3][0], inner_verts[2][0]])
            _assign_face_mat_and_uv(f_front, mat_outfit, uv_layer, [(ua0, va0), (ua1, va1), (ua0 + 0.004, va0)])
            f_front2 = bm.faces.new([inner_verts[2][0], outer_verts[3][0], inner_verts[3][0]])
            _assign_face_mat_and_uv(f_front2, mat_outfit, uv_layer, [(ua0 + 0.004, va0), (ua1, va1), (ua1 + 0.004, va1)])

            f_back = bm.faces.new([inner_verts[2][n_u], outer_verts[3][n_u], outer_verts[2][n_u]])
            _assign_face_mat_and_uv(f_back, mat_outfit, uv_layer, [(ub0 - 0.004, vb0), (ub1, vb1), (ub0, vb0)])
            f_back2 = bm.faces.new([inner_verts[2][n_u], inner_verts[3][n_u], outer_verts[3][n_u]])
            _assign_face_mat_and_uv(f_back2, mat_outfit, uv_layer, [(ub0 - 0.004, vb0), (ub1 - 0.004, vb1), (ub1, vb1)])


def build_boots_and_buckles(bm, uv_layer, mat_outfit=1):
    """Build glossy black heeled ankle boots (soles at Z=0.000) with outer ankle straps & silver buckles."""
    u_boot = (0.04, 0.46, 0.64, 0.96)
    u_silver = (0.54, 0.72, 0.64, 0.96)

    for side in (-1.0, 1.0):
        cx = side * 0.080
        # 1. Boot upper shaft & foot body (lofted from pointed toe Y=-0.185 up over instep to shaft Z=0.215)
        # Let's build the foot/instep + shaft cleanly as two connected/overlapping watertight pieces:
        # Piece A: Foot shell (sole sits at Z=0.000 at ball, rises under arch to heel cup at Z=0.085)
        n_foot = 16
        # (y, z_center, rx, rz_bot, rz_top)
        foot_slices = [
            (-0.185, 0.016, 0.014, 0.012, 0.010),  # almond toe tip
            (-0.160, 0.019, 0.029, 0.019, 0.016),  # toe box
            (-0.125, 0.022, 0.036, 0.022, 0.022),  # ball of foot (touches Z=0.000)
            (-0.085, 0.036, 0.035, 0.018, 0.026),  # arch / vamp
            (-0.045, 0.062, 0.036, 0.016, 0.030),  # instep
            ( 0.005, 0.095, 0.036, 0.022, 0.030),  # ankle base
            ( 0.034, 0.102, 0.030, 0.020, 0.024),  # heel counter back (nested cleanly in shaft)
        ]
        f_rings, f_uvs = [], []
        for idx, (y, zc, rx, rzb, rzt) in enumerate(foot_slices):
            ring = []
            uvs = []
            v_uv = u_boot[2] + (u_boot[3] - u_boot[2]) * (idx / (len(foot_slices) - 1))
            for i in range(n_foot):
                ang = (2.0 * math.pi * i) / n_foot  # 0=+X, pi/2=+Z, pi=-X, 3pi/2=-Z
                ca = math.cos(ang)
                sa = math.sin(ang)
                rz = rzt if sa >= 0.0 else rzb
                z = max(0.0, zc + rz * sa)
                # Flatten sole contact on ground
                if idx in (1, 2) and sa < -0.35:
                    z = 0.0
                ring.append(Vector((cx + rx * ca, y, z)))
                uvs.append((u_boot[0] + (u_boot[1] - u_boot[0]) * (i / n_foot), v_uv))
            uvs.append((u_boot[1], v_uv))
            f_rings.append(ring)
            f_uvs.append(uvs)
        _add_loft(bm, uv_layer, f_rings, f_uvs, mat_outfit, cap_start=True, cap_end=True)

        # Piece B: Boot ankle shaft (Z=0.085..0.215, wrapping smoothly around ankle/leg)
        shaft_slices = [
            (0.085, 0.006, 0.037, 0.044, 0.040),
            (0.130, 0.006, 0.038, 0.043, 0.040),
            (0.175, 0.006, 0.039, 0.042, 0.041),
            (0.215, 0.006, 0.040, 0.043, 0.042),
            (0.205, 0.006, 0.034, 0.037, 0.036),  # inner collar cuff
        ]
        s_rings, s_uvs = [], []
        for idx, (z, cy, rx, ry_f, ry_b) in enumerate(shaft_slices):
            s_rings.append(_ellipse_ring(cx, cy, z, rx, ry_f, ry_b, n=18))
            v_uv = u_boot[2] + (u_boot[3] - u_boot[2]) * (idx / (len(shaft_slices) - 1))
            s_uvs.append([(u_boot[0] + (u_boot[1] - u_boot[0]) * (i / 18), v_uv) for i in range(19)])
        _add_loft(bm, uv_layer, s_rings, s_uvs, mat_outfit, cap_start=True, cap_end=True)

        # Piece C: Stiletto / Slim Block Heel (Z=0.000 at Y=0.025 up to Z=0.095 under heel cup)
        heel_slices = [
            (0.000, 0.030, 0.011, 0.013, 0.013),
            (0.035, 0.028, 0.013, 0.015, 0.015),
            (0.075, 0.025, 0.018, 0.020, 0.020),
            (0.098, 0.022, 0.024, 0.026, 0.025),
        ]
        h_rings, h_uvs = [], []
        for idx, (z, cy, rx, ry_f, ry_b) in enumerate(heel_slices):
            h_rings.append(_ellipse_ring(cx, cy, z, rx, ry_f, ry_b, n=12))
            v_uv = u_boot[2] + (u_boot[3] - u_boot[2]) * (idx / (len(heel_slices) - 1))
            h_uvs.append([(u_boot[0] + (u_boot[1] - u_boot[0]) * (i / 12), v_uv) for i in range(13)])
        _add_loft(bm, uv_layer, h_rings, h_uvs, mat_outfit, cap_start=True, cap_end=True)

        # Piece D: Ankle Strap around boot shaft (Z=0.178..0.198)
        strap_slices = [
            (0.178, 0.006, 0.042, 0.045, 0.044),
            (0.198, 0.006, 0.042, 0.045, 0.044),
        ]
        st_rings, st_uvs = [], []
        for idx, (z, cy, rx, ry_f, ry_b) in enumerate(strap_slices):
            st_rings.append(_ellipse_ring(cx, cy, z, rx, ry_f, ry_b, n=18))
            st_uvs.append([(u_boot[0] + (u_boot[1] - u_boot[0]) * (i / 18), u_boot[2] + 0.1 * idx) for i in range(19)])
        _add_loft(bm, uv_layer, st_rings, st_uvs, mat_outfit, cap_start=True, cap_end=True)

        # Piece E: Silver Metallic Buckle on outer ankle (side * (0.080 + 0.043), Y=0.006, Z=0.188)
        bx_pos = cx + side * 0.042
        by_pos = 0.006
        bz_pos = 0.188
        # Build rectangular buckle frame out of 4 small bars
        bar_specs = [
            ((bx_pos, by_pos - 0.011, bz_pos), (0.003, 0.003, 0.013)),  # front bar
            ((bx_pos, by_pos + 0.011, bz_pos), (0.003, 0.003, 0.013)),  # back bar
            ((bx_pos, by_pos, bz_pos + 0.011), (0.003, 0.013, 0.003)),  # top bar
            ((bx_pos, by_pos, bz_pos - 0.011), (0.003, 0.013, 0.003)),  # bottom bar
        ]
        for b_cen, b_rad in bar_specs:
            _add_uv_sphere(bm, uv_layer, b_cen, b_rad, mat_outfit, u_silver, segs=8, rings_n=4)


def build_earrings_and_hairtie(bm, uv_layer, mat_outfit=1):
    """Build left-ear (+X) cuff, studs, teardrop dangle, and ponytail tie ring."""
    u_silver = (0.54, 0.72, 0.64, 0.96)
    u_gem = (0.78, 0.96, 0.64, 0.96)

    # Left ear (+X) center is around (0.072, 0.005, 1.518)
    # 1. Upper Ear Cuff (C-ring around upper helix)
    cuff_pts = []
    for k in range(7):
        ang = -0.7 * math.pi + (1.4 * math.pi) * (k / 6.0)
        cuff_pts.append(Vector((0.079 + 0.006 * math.cos(ang), 0.008 + 0.008 * math.sin(ang), 1.531)))
    _tube_along_path(bm, uv_layer, cuff_pts, [0.0018] * len(cuff_pts), mat_outfit, n=6, u_box=u_silver)

    # 2. Upper Silver Stud
    _add_uv_sphere(bm, uv_layer, (0.082, 0.004, 1.522), (0.0024, 0.0024, 0.0024), mat_outfit, u_silver, segs=8, rings_n=4)

    # 3. Middle Purple Stud
    _add_uv_sphere(bm, uv_layer, (0.082, 0.002, 1.512), (0.0025, 0.0025, 0.0025), mat_outfit, u_gem, segs=8, rings_n=4)

    # 4. Lower Silver Ring + Purple Teardrop Dangle (connected to ear lobe at x=0.075)
    _add_uv_sphere(bm, uv_layer, (0.077, 0.004, 1.498), (0.0042, 0.0042, 0.0048), mat_outfit, u_silver, segs=8, rings_n=4)
    _add_uv_sphere(bm, uv_layer, (0.078, 0.004, 1.488), (0.0034, 0.0034, 0.0072), mat_outfit, u_gem, segs=10, rings_n=6)

    # Ponytail silver/dark ring at (0.0, 0.078, 1.622) as closed torus-like ring (no duplicate start/end vert)
    n_tie = 12
    tie_rings, tie_uvs = [], []
    for k in range(n_tie):
        ang = 2.0 * math.pi * (k / n_tie)
        center_pt = Vector((0.0, 0.078, 1.622)) + Vector((0.025 * math.cos(ang), 0.015 * math.sin(ang), 0.020 * math.sin(ang)))
        rad_dir = Vector((math.cos(ang), 0.6 * math.sin(ang), 0.8 * math.sin(ang))).normalized()
        tan_dir = Vector((-math.sin(ang), 0.6 * math.cos(ang), 0.8 * math.cos(ang))).normalized()
        up_dir = rad_dir.cross(tan_dir).normalized()
        r_tube = 0.006
        ring = [center_pt + rad_dir * (r_tube * math.cos(2 * math.pi * i / 8)) + up_dir * (r_tube * math.sin(2 * math.pi * i / 8)) for i in range(8)]
        uvs = [(u_silver[0] + (u_silver[1] - u_silver[0]) * (i / 8), u_silver[2] + (u_silver[3] - u_silver[2]) * (k / n_tie)) for i in range(9)]
        tie_rings.append(ring)
        tie_uvs.append(uvs)
    # Connect ring k -> k+1 mod n_tie
    v_rings = [[bm.verts.new(p) for p in ring] for ring in tie_rings]
    for k in range(n_tie):
        kn = (k + 1) % n_tie
        a, b = v_rings[k], v_rings[kn]
        ua, ub = tie_uvs[k], tie_uvs[kn]
        for i in range(8):
            j = (i + 1) % 8
            f = bm.faces.new([a[i], a[j], b[j], b[i]])
            _assign_face_mat_and_uv(f, mat_outfit, uv_layer, [ua[i], ua[i + 1], ub[i + 1], ub[i]])


def build_hair(bm, uv_layer, mat_hair=2):
    """Build platinum-white hair cap, straight bangs, face-framing strands, and long high ponytail."""
    u_hair = (0.04, 0.96, 0.04, 0.96)

    # 1. Hair Scalp Cap (covers upper/back skull Z=1.500..1.656, leaving forehead/face clear in front)
    n_cap = 28
    # Wrap cleanly around cranium; slightly thicker at back/crown, open softly above forehead
    cap_slices = [
        (1.510,  0.028, 0.074, 0.036, 0.064),  # nape / back of head
        (1.545,  0.016, 0.077, 0.048, 0.076),
        (1.582,  0.008, 0.078, 0.068, 0.084),  # hairline forehead height
        (1.615,  0.008, 0.072, 0.074, 0.082),
        (1.640,  0.008, 0.052, 0.054, 0.064),
        (1.656,  0.010, 0.018, 0.020, 0.026),  # top crown
    ]
    c_rings, c_uvs = [], []
    for idx, (z, cy, rx, ry_f, ry_b) in enumerate(cap_slices):
        ring = []
        uvs = []
        v_uv = 0.25 + 0.70 * (idx / (len(cap_slices) - 1))
        for i in range(n_cap):
            ang = (2.0 * math.pi * i) / n_cap
            ca = math.cos(ang)
            sa = math.sin(ang)
            ry = ry_b if sa >= 0.0 else ry_f
            y = cy + ry * sa
            # Pull front edge of lower cap back behind temples/ears so face stays clean
            if z < 1.575 and sa < 0.0:
                y = max(y, -0.020)
            ring.append(Vector((rx * ca, y, z)))
            uvs.append((0.05 + 0.90 * (i / n_cap), v_uv))
        uvs.append((0.95, v_uv))
        c_rings.append(ring)
        c_uvs.append(uvs)
    _add_loft(bm, uv_layer, c_rings, c_uvs, mat_hair, cap_start=True, cap_end=True)

    # 2. Straight Anime Bangs across forehead (skimming cleanly above/at brows so lavender eyes are clear)
    bang_specs = [
        # (x_top, x_bot, y_mid, z_bot, width)
        (-0.056, -0.062, -0.068, 1.532, 0.015),
        (-0.038, -0.042, -0.080, 1.542, 0.015),
        (-0.019, -0.021, -0.085, 1.540, 0.015),
        ( 0.000,  0.000, -0.087, 1.544, 0.014),
        ( 0.019,  0.021, -0.085, 1.540, 0.015),
        ( 0.038,  0.042, -0.080, 1.542, 0.015),
        ( 0.056,  0.062, -0.068, 1.532, 0.015),
    ]
    for xt, xb, ym, zb, w in bang_specs:
        pts = [
            Vector((xt * 0.6, -0.038, 1.635)),
            Vector((xt * 0.85, ym * 0.90, 1.612)),
            Vector((xb, ym, 1.576)),
            Vector((xb, ym + 0.002, zb)),
        ]
        _add_hair_strand(bm, uv_layer, pts, [w * 0.65, w, w * 0.82, w * 0.16], [0.006, 0.009, 0.006, 0.002], mat_hair, u_hair)

    # 3. Two Long Loose Face-Framing Side Strands (tucked seamlessly into hair cap at temples)
    for side in (-1.0, 1.0):
        pts = [
            Vector((side * 0.054, -0.022, 1.618)),
            Vector((side * 0.072, -0.044, 1.565)),
            Vector((side * 0.076, -0.050, 1.495)),
            Vector((side * 0.077, -0.052, 1.425)),
            Vector((side * 0.078, -0.062, 1.360)),
            Vector((side * 0.076, -0.068, 1.298)),
        ]
        widths = [0.006, 0.013, 0.013, 0.011, 0.009, 0.0025]
        thicks = [0.005, 0.008, 0.007, 0.006, 0.005, 0.002]
        _add_hair_strand(bm, uv_layer, pts, widths, thicks, mat_hair, u_hair)

    # 4. High Ponytail Base Puff + Smooth Arched Main Cascade + Layered Wispy Locks (Z=1.686 down to Z=0.750)
    main_pts = [
        Vector((0.0, 0.070, 1.622)),
        Vector((0.0, 0.088, 1.662)),
        Vector((0.0, 0.112, 1.682)),
        Vector((0.0, 0.140, 1.674)),
        Vector((0.0, 0.162, 1.640)),
        Vector((0.0, 0.176, 1.575)),
        Vector((0.0, 0.184, 1.480)),
        Vector((0.0, 0.190, 1.360)),
        Vector((0.0, 0.194, 1.220)),
        Vector((0.0, 0.196, 1.080)),
        Vector((0.0, 0.200, 0.940)),
        Vector((0.0, 0.206, 0.820)),
        Vector((0.0, 0.212, 0.745)),
    ]
    main_w = [0.022, 0.036, 0.048, 0.054, 0.056, 0.055, 0.052, 0.048, 0.042, 0.036, 0.028, 0.018, 0.004]
    main_t = [0.020, 0.028, 0.034, 0.036, 0.036, 0.033, 0.029, 0.025, 0.021, 0.017, 0.013, 0.009, 0.003]
    _add_hair_strand(bm, uv_layer, main_pts, main_w, main_t, mat_hair, u_hair)

    # Secondary left & right flowing ponytail ribbon locks (graceful S-curve matching character sheet)
    for side in (-1.0, 1.0):
        pts_a = [
            Vector((side * 0.010, 0.076, 1.624)),
            Vector((side * 0.020, 0.098, 1.662)),
            Vector((side * 0.034, 0.130, 1.664)),
            Vector((side * 0.052, 0.160, 1.615)),
            Vector((side * 0.066, 0.180, 1.510)),
            Vector((side * 0.074, 0.192, 1.360)),
            Vector((side * 0.068, 0.198, 1.180)),
            Vector((side * 0.056, 0.204, 1.020)),
            Vector((side * 0.042, 0.210, 0.890)),
        ]
        _add_hair_strand(
            bm, uv_layer, pts_a,
            [0.014, 0.022, 0.027, 0.028, 0.026, 0.024, 0.019, 0.013, 0.003],
            [0.012, 0.015, 0.016, 0.016, 0.014, 0.012, 0.009, 0.007, 0.002],
            mat_hair, u_hair
        )

        # Airy outer wispy strand (curved S-wave like 3/4 Back & Back panels)
        pts_b = [
            Vector((side * 0.012, 0.078, 1.622)),
            Vector((side * 0.026, 0.104, 1.656)),
            Vector((side * 0.046, 0.140, 1.640)),
            Vector((side * 0.072, 0.170, 1.550)),
            Vector((side * 0.096, 0.186, 1.410)),
            Vector((side * 0.106, 0.192, 1.250)),
            Vector((side * 0.090, 0.198, 1.100)),
        ]
        _add_hair_strand(
            bm, uv_layer, pts_b,
            [0.010, 0.015, 0.018, 0.018, 0.016, 0.011, 0.0025],
            [0.008, 0.010, 0.011, 0.010, 0.008, 0.005, 0.002],
            mat_hair, u_hair
        )


# ---------------------------------------------------------------------------
# Materials (3 clean named materials with packed textures)
# ---------------------------------------------------------------------------

def _load_image_packed(path, colorspace="sRGB"):
    img = bpy.data.images.load(path, check_existing=True)
    img.colorspace_settings.name = colorspace
    img.pack()
    return img


def create_materials():
    """Create M_Yuna_Body, M_Yuna_Outfit, M_Yuna_Hair with Principled BSDF + packed textures."""
    mats = []

    # 1. M_Yuna_Body
    m_body = bpy.data.materials.new("M_Yuna_Body")
    nt = m_body.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = 0.62
    tex_body = nt.nodes.new("ShaderNodeTexImage")
    tex_body.image = _load_image_packed(os.path.join(TEX_DIR, "T_Yuna_Body_BaseColor.png"), "sRGB")
    nt.links.new(tex_body.outputs["Color"], bsdf.inputs["Base Color"])
    mats.append(m_body)

    # 2. M_Yuna_Outfit
    m_outfit = bpy.data.materials.new("M_Yuna_Outfit")
    nt = m_outfit.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tex_out_c = nt.nodes.new("ShaderNodeTexImage")
    tex_out_c.image = _load_image_packed(os.path.join(TEX_DIR, "T_Yuna_Outfit_BaseColor.png"), "sRGB")
    nt.links.new(tex_out_c.outputs["Color"], bsdf.inputs["Base Color"])

    tex_out_r = nt.nodes.new("ShaderNodeTexImage")
    tex_out_r.image = _load_image_packed(os.path.join(TEX_DIR, "T_Yuna_Outfit_Roughness.png"), "Non-Color")
    nt.links.new(tex_out_r.outputs["Color"], bsdf.inputs["Roughness"])

    tex_out_m = nt.nodes.new("ShaderNodeTexImage")
    tex_out_m.image = _load_image_packed(os.path.join(TEX_DIR, "T_Yuna_Outfit_Metallic.png"), "Non-Color")
    nt.links.new(tex_out_m.outputs["Color"], bsdf.inputs["Metallic"])
    mats.append(m_outfit)

    # 3. M_Yuna_Hair
    m_hair = bpy.data.materials.new("M_Yuna_Hair")
    nt = m_hair.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    bsdf.inputs["Roughness"].default_value = 0.45
    tex_hair = nt.nodes.new("ShaderNodeTexImage")
    tex_hair.image = _load_image_packed(os.path.join(TEX_DIR, "T_Yuna_Hair_BaseColor.png"), "sRGB")
    nt.links.new(tex_hair.outputs["Color"], bsdf.inputs["Base Color"])
    mats.append(m_hair)

    return mats


# ---------------------------------------------------------------------------
# Armature & Clean Analytical Skinning (Unity Humanoid + Ponytail)
# ---------------------------------------------------------------------------

def build_armature():
    """Create Yuna_Rig armature matching Unity Humanoid hierarchy + Ponytail bones."""
    arm_data = bpy.data.armatures.new("Yuna_Rig")
    arm_obj = bpy.data.objects.new("Yuna_Rig", arm_data)
    bpy.context.scene.collection.objects.link(arm_obj)
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="EDIT")

    eb = arm_data.edit_bones

    def add_bone(name, head, tail, parent=None, connected=False, deform=True):
        b = eb.new(name)
        b.head = Vector(head)
        b.tail = Vector(tail)
        b.use_deform = deform
        if parent is not None:
            b.parent = parent
            b.use_connect = connected
        return b

    # Root at world origin (0,0,0), deform=True (0 weights) so FBX deform-only keeps Root!
    root = add_bone("Root", (0.0, 0.0, 0.0), (0.0, -0.15, 0.0), parent=None, deform=True)
    hips = add_bone("Hips", (0.0, 0.005, 0.875), (0.0, 0.004, 0.975), parent=root)
    spine = add_bone("Spine", (0.0, 0.004, 0.975), (0.0, 0.000, 1.125), parent=hips, connected=True)
    chest = add_bone("Chest", (0.0, 0.000, 1.125), (0.0, 0.006, 1.365), parent=spine, connected=True)
    neck = add_bone("Neck", (0.0, 0.006, 1.365), (0.0, 0.004, 1.445), parent=chest, connected=True)
    head = add_bone("Head", (0.0, 0.004, 1.445), (0.0, 0.004, 1.645), parent=neck, connected=True)

    # Ponytail chain
    pt1 = add_bone("Ponytail_01", (0.0, 0.078, 1.622), (0.0, 0.165, 1.560), parent=head)
    pt2 = add_bone("Ponytail_02", (0.0, 0.165, 1.560), (0.0, 0.194, 1.240), parent=pt1, connected=True)
    add_bone("Ponytail_03", (0.0, 0.194, 1.240), (0.0, 0.210, 0.780), parent=pt2, connected=True)

    # Arms & Legs (.L = +X, .R = -X)
    for suf, s in ((".L", 1.0), (".R", -1.0)):
        sh = add_bone(f"Shoulder{suf}", (s * 0.035, 0.006, 1.340), (s * 0.145, 0.010, 1.342), parent=chest)
        ua = add_bone(f"UpperArm{suf}", (s * 0.145, 0.010, 1.342), (s * 0.365, 0.019, 1.218), parent=sh, connected=True)
        la = add_bone(f"LowerArm{suf}", (s * 0.365, 0.019, 1.218), (s * 0.558, -0.005, 1.103), parent=ua, connected=True)
        add_bone(f"Hand{suf}", (s * 0.558, -0.005, 1.103), (s * 0.665, -0.020, 1.040), parent=la, connected=True)

        ul = add_bone(f"UpperLeg{suf}", (s * 0.080, 0.000, 0.855), (s * 0.080, -0.004, 0.478), parent=hips)
        ll = add_bone(f"LowerLeg{suf}", (s * 0.080, -0.004, 0.478), (s * 0.080, 0.008, 0.125), parent=ul, connected=True)
        ft = add_bone(f"Foot{suf}", (s * 0.080, 0.008, 0.125), (s * 0.080, -0.105, 0.018), parent=ll, connected=True)
        add_bone(f"Toe{suf}", (s * 0.080, -0.105, 0.018), (s * 0.080, -0.180, 0.014), parent=ft, connected=True)

    # Set clean symmetrical rolls via GLOBAL_POS_Z (and Y for vertical bones)
    for b in eb:
        if b.name.startswith(("UpperArm", "LowerArm", "Hand", "Shoulder")):
            b.roll = 0.0
        elif b.name.startswith(("UpperLeg", "LowerLeg", "Foot", "Toe")):
            b.roll = 0.0
        else:
            b.roll = 0.0
    bpy.ops.armature.select_all(action="SELECT")
    bpy.ops.armature.calculate_roll(type="GLOBAL_POS_Y")

    bpy.ops.object.mode_set(mode="OBJECT")
    return arm_obj


def assign_clean_weights(mesh_obj, arm_obj):
    """Assign smooth, normalized, <=4-influence anatomical skin weights directly to vertex groups."""
    for bone in arm_obj.data.bones:
        mesh_obj.vertex_groups.new(name=bone.name)
    vgroups = {vg.name: vg for vg in mesh_obj.vertex_groups}

    def _smooth_band(val, a, b):
        if b <= a:
            return 1.0 if val >= a else 0.0
        t = max(0.0, min(1.0, (val - a) / (b - a)))
        return t * t * (3.0 - 2.0 * t)

    for v in mesh_obj.data.vertices:
        co = v.co
        x, y, z = co.x, co.y, co.z
        w = {}

        # 1. Ponytail (behind head/back: y > 0.072 and hair-like z, or specifically ponytail region)
        # Note: back of skull hair cap is y <= 0.095, z in 1.51..1.66; ponytail sticks out behind y > 0.088 or extends down z < 1.50 & y > 0.135
        is_ponytail = (y > 0.088 and z > 1.505) or (y > 0.135 and z <= 1.505)
        if is_ponytail:
            # Blend Head -> Ponytail_01 -> Ponytail_02 -> Ponytail_03
            if z > 1.600:
                t = _smooth_band(1.66 - z, 0.0, 0.08)
                w["Head"] = 1.0 - t
                w["Ponytail_01"] = t
            elif z > 1.480:
                t = _smooth_band(1.60 - z, 0.0, 0.12)
                w["Ponytail_01"] = 1.0 - t
                w["Ponytail_02"] = t
            elif z > 1.150:
                t = _smooth_band(1.48 - z, 0.0, 0.30)
                w["Ponytail_02"] = 1.0 - t
                w["Ponytail_03"] = t
            else:
                w["Ponytail_03"] = 1.0

        # 2. Head & Neck (above Z=1.385, close to center |x| < 0.105, and not ponytail)
        elif z >= 1.385 and abs(x) < 0.115:
            # Note: face-framing strands drop down to z=1.295 at x=±0.095, y < -0.045!
            t = _smooth_band(z, 1.380, 1.455)
            if z > 1.450:
                w["Head"] = 1.0
            else:
                w["Chest"] = (1.0 - t) * 0.35
                w["Neck"] = (1.0 - t) * 0.65 + t * 0.30
                w["Head"] = t * 0.70

        # Face-framing loose strands hanging in front of collarbone/chest (1.28 <= z < 1.385, y < -0.055, 0.07 < |x| < 0.11)
        elif 1.285 <= z < 1.385 and y < -0.055 and 0.065 < abs(x) < 0.115:
            t = _smooth_band(z, 1.285, 1.385)
            w["Head"] = 0.35 + 0.55 * t
            w["Chest"] = 1.0 - w["Head"]

        # 3. Arms (outside shoulder pivot |x| >= 0.138 and z >= 0.98)
        elif abs(x) >= 0.136 and z >= 0.96:
            suf = ".L" if x > 0 else ".R"
            ax = abs(x)
            if ax < 0.175:
                t = _smooth_band(ax, 0.136, 0.175)
                w["Chest"] = 0.25 * (1.0 - t)
                w[f"Shoulder{suf}"] = 0.75 * (1.0 - t) + 0.35 * t
                w[f"UpperArm{suf}"] = 0.65 * t
            elif ax < 0.340:
                t = _smooth_band(ax, 0.175, 0.220)
                w[f"Shoulder{suf}"] = 0.35 * (1.0 - t)
                w[f"UpperArm{suf}"] = 0.65 * (1.0 - t) + 1.0 * t
            elif ax < 0.390:
                t = _smooth_band(ax, 0.340, 0.390)
                w[f"UpperArm{suf}"] = 1.0 - t
                w[f"LowerArm{suf}"] = t
            elif ax < 0.535:
                w[f"LowerArm{suf}"] = 1.0
            elif ax < 0.575:
                t = _smooth_band(ax, 0.535, 0.575)
                w[f"LowerArm{suf}"] = 1.0 - t
                w[f"Hand{suf}"] = t
            else:
                w[f"Hand{suf}"] = 1.0

        # 4. Torso (Z >= 0.955, |x| < 0.15)
        elif z >= 0.955:
            if z < 1.015:
                t = _smooth_band(z, 0.955, 1.015)
                w["Hips"] = 1.0 - t
                w["Spine"] = t
            elif z < 1.150:
                t = _smooth_band(z, 1.095, 1.150)
                w["Spine"] = 1.0 - t
                w["Chest"] = t
            elif z < 1.365:
                w["Chest"] = 1.0
            else:
                t = _smooth_band(z, 1.365, 1.385)
                w["Chest"] = 1.0 - t * 0.4
                w["Neck"] = t * 0.4

        # 5. Skirt & Pelvis / Hips / Legs (Z < 0.955)
        else:
            # Determine if vertex belongs to skirt (radial distance from center >= 0.085 at z>=0.675, or above crotch z>=0.84)
            # Better: legs have |x| centered around 0.080, while skirt wraps wide around pelvis/thighs!
            # Wait: at z in [0.675, 0.955], skirt sits OUTSIDE legs:
            # Check distance from leg axes (x=±0.080, y=0) vs skirt radius!
            # Actually, skirt & hips share smooth Left/Right thigh blend near hem (z < 0.85) so slit & skirt move naturally when walking!
            suf = ".L" if x >= 0.0 else ".R"
            if z >= 0.855:
                # Pelvis & upper skirt waistband -> mostly Hips, subtle UpperLeg blend on lower front/sides
                t_hip = _smooth_band(z, 0.855, 0.935)
                w["Hips"] = 0.55 + 0.45 * t_hip
                w[f"UpperLeg{suf}"] = 1.0 - w["Hips"]
            elif z >= 0.670:
                # Skirt (0.675..0.855) & Upper Thighs (0.670..0.855)
                # Blend across center X=0 so center of skirt doesn't tear awkwardly!
                side_blend = _smooth_band(abs(x), 0.0, 0.045)
                t_up = _smooth_band(z, 0.770, 0.865)
                # Center vertices share Hips + L/R legs smoothly
                leg_w = (1.0 - t_up) * 0.82 + 0.18
                w["Hips"] = 1.0 - leg_w
                if abs(x) < 0.045:
                    w[f"UpperLeg{suf}"] = leg_w * (0.5 + 0.5 * side_blend)
                    other = ".R" if suf == ".L" else ".L"
                    w[f"UpperLeg{other}"] = leg_w * (0.5 - 0.5 * side_blend)
                else:
                    w[f"UpperLeg{suf}"] = leg_w
            elif z >= 0.450:
                t = _smooth_band(z, 0.450, 0.505)
                w[f"LowerLeg{suf}"] = 1.0 - t
                w[f"UpperLeg{suf}"] = t
            elif z >= 0.105:
                t = _smooth_band(z, 0.105, 0.155)
                w[f"Foot{suf}"] = 1.0 - t
                w[f"LowerLeg{suf}"] = t
            else:
                # Boots & Toe (Z < 0.105)
                if y < -0.095:
                    t = _smooth_band(-y, 0.095, 0.130)
                    w[f"Foot{suf}"] = 1.0 - t
                    w[f"Toe{suf}"] = t
                else:
                    w[f"Foot{suf}"] = 1.0

        # Normalize & keep top 4 influences > 0.001
        filtered = sorted([(k, val) for k, val in w.items() if val > 0.001], key=lambda kv: -kv[1])[:4]
        tot = sum(val for _, val in filtered) or 1.0
        for name, val in filtered:
            vgroups[name].add([v.index], val / tot, "REPLACE")


# ---------------------------------------------------------------------------
# Simple In-Place Animation Clips (Idle, Walk, Inspect)
# ---------------------------------------------------------------------------

def _pose_bone_rot(arm_obj, name, deg_xyz, frame):
    pb = arm_obj.pose.bones[name]
    pb.rotation_mode = "XYZ"
    pb.rotation_euler = Euler(tuple(math.radians(a) for a in deg_xyz), "XYZ")
    pb.keyframe_insert("rotation_euler", frame=frame)


def _pose_bone_loc(arm_obj, name, loc_xyz, frame):
    pb = arm_obj.pose.bones[name]
    pb.location = Vector(loc_xyz)
    pb.keyframe_insert("location", frame=frame)


def _reset_pose(arm_obj):
    for pb in arm_obj.pose.bones:
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)


def build_animations(arm_obj):
    """Create Yuna_Idle (60f), Yuna_Walk (32f), and Yuna_Inspect (48f) actions.

    Verified local bone axes (matrix_local):
      - Chest/Head/Spine: -X = pitch forward/nod down, +Y = twist left, +Z = tilt left
      - UpperArm.L: +Z = lower arm down, -X = swing forward (-Y)
      - UpperArm.R: -Z = lower arm down, +X = swing forward (-Y)
      - LowerArm.L/.R: +Z / -Z = bend elbow forward/inward
      - UpperLeg.L/.R: -X = swing leg forward (-Y), +X = swing leg back (+Y)
      - LowerLeg.L/.R: +X = bend knee backward
      - Foot.L/.R: +X = point toe down, -X = lift toe up
    """
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")
    arm_obj.animation_data_create()

    # 1. Yuna_Idle (frames 1..61 seamless 2s loop @ 30fps, feet planted at Z=0.000)
    act_idle = bpy.data.actions.new("Yuna_Idle")
    act_idle.use_fake_user = True
    arm_obj.animation_data.action = act_idle
    _reset_pose(arm_obj)

    for f in (1, 31, 61):
        phase = 0.0 if f in (1, 61) else 1.0
        breath = 1.4 * phase
        sway = 1.0 * phase
        _pose_bone_loc(arm_obj, "Hips", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Hips", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Spine", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "UpperLeg.L", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "LowerLeg.L", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Foot.L", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "UpperLeg.R", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "LowerLeg.R", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Foot.R", (0.0, 0.0, 0.0), f)
        # Relaxed arms lowered cleanly to ~14 deg from sides (matching MC_Character_Sheet.png)
        _pose_bone_rot(arm_obj, "Shoulder.L", (0.0, 0.0, 4.0), f)
        _pose_bone_rot(arm_obj, "Shoulder.R", (0.0, 0.0, -4.0), f)
        _pose_bone_rot(arm_obj, "UpperArm.L", (-3.0, 0.0, 42.0 - 0.8 * phase), f)
        _pose_bone_rot(arm_obj, "UpperArm.R", (-3.0, 0.0, -42.0 + 0.8 * phase), f)
        _pose_bone_rot(arm_obj, "LowerArm.L", (-6.0, 0.0, -6.0), f)
        _pose_bone_rot(arm_obj, "LowerArm.R", (-6.0, 0.0, 6.0), f)
        _pose_bone_rot(arm_obj, "Hand.L", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Hand.R", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Chest", (breath, 0.0, sway * 0.4), f)
        _pose_bone_rot(arm_obj, "Neck", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Head", (-1.5 * phase, 0.0, -sway * 0.3), f)
        _pose_bone_rot(arm_obj, "Ponytail_01", (2.0 * phase, sway, 0.0), f)
        _pose_bone_rot(arm_obj, "Ponytail_02", (2.5 * phase, -sway * 1.2, 0.0), f)
        _pose_bone_rot(arm_obj, "Ponytail_03", (1.8 * phase, sway * 1.4, 0.0), f)

    # 2. Yuna_Walk (frames 1..33 seamless 1.07s in-place cycle @ 30fps)
    act_walk = bpy.data.actions.new("Yuna_Walk")
    act_walk.use_fake_user = True
    arm_obj.animation_data.action = act_walk
    _reset_pose(arm_obj)

    walk_keys = [
        # frame, stride_L, knee_L, foot_L, stride_R, knee_R, foot_R, hip_z, chest_yaw, pt_pitch
        (1,   14.0,   6.0,  -8.0, -12.0, 14.0,  10.0, -0.008,  4.0,  2.0),
        (9,    2.0,   8.0,  -2.0,  -4.0, 34.0,   6.0,  0.004,  0.0,  5.0),
        (17, -12.0,  14.0,  10.0,  14.0,  6.0,  -8.0, -0.008, -4.0,  2.0),
        (25,  -4.0,  34.0,   6.0,   2.0,  8.0,  -2.0,  0.004,  0.0,  5.0),
        (33,  14.0,   6.0,  -8.0, -12.0, 14.0,  10.0, -0.008,  4.0,  2.0),
    ]
    for f, sL, kL, fL, sR, kR, fR, hz, yaw, ptp in walk_keys:
        _pose_bone_loc(arm_obj, "Hips", (0.0, 0.0, hz), f)
        _pose_bone_rot(arm_obj, "Hips", (-2.0, -yaw * 0.6, 0.0), f)
        _pose_bone_rot(arm_obj, "Chest", (-3.0, yaw, 0.0), f)
        _pose_bone_rot(arm_obj, "Head", (2.0, -yaw * 0.4, 0.0), f)

        _pose_bone_rot(arm_obj, "UpperLeg.L", (-sL, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "LowerLeg.L", (kL, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Foot.L", (fL, 0.0, 0.0), f)

        _pose_bone_rot(arm_obj, "UpperLeg.R", (-sR, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "LowerLeg.R", (kR, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Foot.R", (fR, 0.0, 0.0), f)

        # Counter-swinging lowered arms
        _pose_bone_rot(arm_obj, "Shoulder.L", (0.0, 0.0, 4.0), f)
        _pose_bone_rot(arm_obj, "Shoulder.R", (0.0, 0.0, -4.0), f)
        _pose_bone_rot(arm_obj, "UpperArm.L", (sL * 0.65, 0.0, 44.0), f)
        _pose_bone_rot(arm_obj, "UpperArm.R", (-sR * 0.65, 0.0, -44.0), f)
        _pose_bone_rot(arm_obj, "LowerArm.L", (-12.0, 0.0, 8.0), f)
        _pose_bone_rot(arm_obj, "LowerArm.R", (12.0, 0.0, -8.0), f)

        _pose_bone_rot(arm_obj, "Ponytail_01", (ptp, yaw * 0.7, 0.0), f)
        _pose_bone_rot(arm_obj, "Ponytail_02", (ptp * 1.2, -yaw * 0.5, 0.0), f)

    # 3. Yuna_Inspect (frames 1..49 gentle forward lean & right hand raised to examine object)
    act_inspect = bpy.data.actions.new("Yuna_Inspect")
    act_inspect.use_fake_user = True
    arm_obj.animation_data.action = act_inspect
    _reset_pose(arm_obj)

    for f, t in ((1, 0.0), (20, 1.0), (32, 1.0), (49, 0.0)):
        _pose_bone_loc(arm_obj, "Hips", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Hips", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "UpperLeg.L", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "LowerLeg.L", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Foot.L", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "UpperLeg.R", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "LowerLeg.R", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Foot.R", (0.0, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Spine", (-5.0 * t, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Chest", (-6.0 * t, 4.0 * t, 0.0), f)
        _pose_bone_rot(arm_obj, "Neck", (-4.0 * t, 0.0, 0.0), f)
        _pose_bone_rot(arm_obj, "Head", (-10.0 * t, -4.0 * t, 4.0 * t), f)
        _pose_bone_rot(arm_obj, "Shoulder.L", (0.0, 0.0, 4.0), f)
        _pose_bone_rot(arm_obj, "Shoulder.R", (0.0, 0.0, -4.0), f)
        _pose_bone_rot(arm_obj, "UpperArm.L", (-4.0, 0.0, 43.0), f)
        _pose_bone_rot(arm_obj, "LowerArm.L", (-8.0, 0.0, -6.0), f)
        # Right arm swings forward (-X on UpperArm.R) & bends elbow upward (-X on LowerArm.R) to inspect object
        _pose_bone_rot(arm_obj, "UpperArm.R", (-42.0 * t, 0.0, -34.0 + 10.0 * t), f)
        _pose_bone_rot(arm_obj, "LowerArm.R", (-52.0 * t, 0.0, 12.0 + 18.0 * t), f)
        _pose_bone_rot(arm_obj, "Hand.R", (0.0, -14.0 * t, 0.0), f)
        _pose_bone_rot(arm_obj, "Ponytail_01", (4.0 * t, 0.0, 0.0), f)

    # Do NOT push unmuted NLA strips (prevents actions from bleeding into each other!)
    arm_obj.animation_data.action = act_idle
    bpy.context.scene.frame_start = 1
    bpy.context.scene.frame_end = 61
    bpy.context.scene.frame_set(1)
    bpy.ops.object.mode_set(mode="OBJECT")


# ---------------------------------------------------------------------------
# Main Build & Export
# ---------------------------------------------------------------------------

def clean_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def build_all():
    os.makedirs(TEX_DIR, exist_ok=True)
    generate_yuna_textures.main(TEX_DIR)

    clean_scene()
    mats = create_materials()

    bm = bmesh.new()
    uv_layer = _ensure_uv(bm)

    # Material indices: 0=M_Yuna_Body, 1=M_Yuna_Outfit, 2=M_Yuna_Hair
    build_head_and_neck(bm, uv_layer, mat_body=0)
    build_legs_and_pelvis(bm, uv_layer, mat_body=0)
    build_turtleneck_and_arms(bm, uv_layer, mat_outfit=1, mat_body=0)
    build_slit_skirt(bm, uv_layer, mat_outfit=1)
    build_boots_and_buckles(bm, uv_layer, mat_outfit=1)
    build_earrings_and_hairtie(bm, uv_layer, mat_outfit=1)
    build_hair(bm, uv_layer, mat_hair=2)

    bmesh.ops.dissolve_degenerate(bm, dist=1e-4, edges=bm.edges)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    mesh_data = bpy.data.meshes.new("Yuna_Mesh")
    bm.to_mesh(mesh_data)
    bm.free()

    for m in mats:
        mesh_data.materials.append(m)

    mesh_obj = bpy.data.objects.new("Yuna_Mesh", mesh_data)
    bpy.context.scene.collection.objects.link(mesh_obj)

    # Build Armature & assign skin weights
    arm_obj = build_armature()
    assign_clean_weights(mesh_obj, arm_obj)

    mesh_obj.parent = arm_obj
    mod = mesh_obj.modifiers.new("Armature", "ARMATURE")
    mod.object = arm_obj

    # Build animations
    build_animations(arm_obj)

    # Save editable .blend
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)
    print(f"Saved editable blend: {BLEND_PATH}")

    # Export Unity-ready FBX (rest pose + all 3 animation actions + embedded textures)
    # Temporarily mute active action? No: with bake_anim_use_all_actions=True, FBX exports every action!
    # Wait: ensure bind/rest pose is exported cleanly by temporarily clearing active action and setting pose to rest, OR test!
    arm_obj.animation_data.action = None
    bpy.context.view_layer.objects.active = arm_obj
    bpy.ops.object.mode_set(mode="POSE")
    _reset_pose(arm_obj)
    bpy.ops.object.mode_set(mode="OBJECT")

    bpy.ops.object.select_all(action="DESELECT")
    arm_obj.select_set(True)
    mesh_obj.select_set(True)
    bpy.context.view_layer.objects.active = arm_obj

    os.makedirs(os.path.dirname(FBX_PATH), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=FBX_PATH,
        use_selection=True,
        object_types={"MESH", "ARMATURE"},
        apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False,
        axis_forward="-Z",
        axis_up="Y",
        use_mesh_modifiers=True,
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
        use_armature_deform_only=True,
        armature_nodetype="NULL",
        use_triangles=True,
        use_tspace=True,
        bake_anim=True,
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True,
        bake_anim_simplify_factor=0.0,
        path_mode="COPY",
        embed_textures=True,
    )
    print(f"Exported Unity FBX: {FBX_PATH}")

    # Restore Idle action in .blend for convenient viewport preview & re-save
    arm_obj.animation_data.action = bpy.data.actions["Yuna_Idle"]
    bpy.context.scene.frame_set(1)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND_PATH)


if __name__ == "__main__":
    build_all()
