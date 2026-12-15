"""
Juicy Anime 2K Texture Bake & Clean Blink Fix for Yuna (YunaTail.blend -> YunaTail-Juicy.blend).

v3 — Pixel-exact original-atlas mask gating (ZERO polygon sawtooth at waist/slit/cuffs/eyes!),
smooth crease-free closed eyelid Blink shape key, linear-space juicy anime skin & blush,
Nano Banana anime hair strands (crown + bangs + grafted Tripo ponytail), vertical ribbed-knit
sweater, charcoal-navy satin-twill skirt, sheer thigh-high stockings, and glossy patent boots.
"""
import math
from pathlib import Path

import bpy
import numpy as np
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
HAIR_DIR = ROOT / "ArtSource/YunaHair"
DEST_DIR = ROOT / "Assets/_Game/Art/YunaLow"
REVIEW_DIR = HAIR_DIR / "ReviewJuicy"
REVIEW_DIR.mkdir(parents=True, exist_ok=True)

SRC_BLEND = HAIR_DIR / "YunaTail.blend"
OUT_BLEND = HAIR_DIR / "YunaTail-Juicy.blend"
ORIG_ATLAS = DEST_DIR / "YunaAtlas.png"
BACKUP_ATLAS = HAIR_DIR / "Backup/YunaAtlas-PreJuicy.png"
BACKUP_FBX = HAIR_DIR / "Backup/YunaLow-PreJuicy.fbx"

TEX_HAIR = HAIR_DIR / "T_Yuna_Hair_Strands.png"
TEX_SWEATER = HAIR_DIR / "Textures/T_Yuna_Sweater_Knit.png"
TEX_SKIRT = HAIR_DIR / "Textures/T_Yuna_Skirt_Twill.png"

BAKE_RES = 2048


def srgb(r, g, b, a=1.0):
    def c(v):
        return v / 12.92 if v <= 0.04045 else ((v + 0.055) / 1.055) ** 2.4
    return (c(r), c(g), c(b), a)


def hex_lin(h, a=1.0):
    h = h.lstrip("#")
    return srgb(int(h[0:2], 16) / 255.0, int(h[2:4], 16) / 255.0, int(h[4:6], 16) / 255.0, a)


def smoothstep(edge0, edge1, x):
    if edge1 == edge0:
        return 0.0
    t = max(0.0, min(1.0, (x - edge0) / (edge1 - edge0)))
    return t * t * (3.0 - 2.0 * t)


def ensure_backups():
    BACKUP_ATLAS.parent.mkdir(parents=True, exist_ok=True)
    if ORIG_ATLAS.exists() and not BACKUP_ATLAS.exists():
        BACKUP_ATLAS.write_bytes(ORIG_ATLAS.read_bytes())
    fbx = DEST_DIR / "YunaLow.fbx"
    if fbx.exists() and not BACKUP_FBX.exists():
        BACKUP_FBX.write_bytes(fbx.read_bytes())


def sample_atlas_for_verts(mesh, atlas_path):
    img = bpy.data.images.load(str(atlas_path), check_existing=True)
    w, h = img.size
    arr = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    uv_layer = mesh.uv_layers.active.data
    vert_rgb = {}
    for poly in mesh.polygons:
        for li in poly.loop_indices:
            vi = mesh.loops[li].vertex_index
            if vi not in vert_rgb:
                uv = uv_layer[li].uv
                px = min(w - 1, max(0, int(uv.x * w)))
                py = min(h - 1, max(0, int(uv.y * h)))
                vert_rgb[vi] = arr[py, px, :3]
    return img, vert_rgb


def fix_blink_shape_key(obj, vert_rgb):
    """
    Smooth, natural closed-eyelid Blink shape key (v3):
    - Never touches bangs or nose.
    - Smoothly lowers upper eyelid skin + upper lash line into a gentle graceful closed arc.
    - Gently tucks the iris band behind the closed lid with a smooth inner/outer corner ramp
      (no sharp depth ledge or dark crease triangle at the inner corner).
    """
    mesh = obj.data
    basis = mesh.shape_keys.key_blocks["Basis"]
    blink = mesh.shape_keys.key_blocks["Blink"]

    for i in range(len(mesh.vertices)):
        blink.data[i].co = basis.data[i].co.copy()

    moved = 0
    for i, v in enumerate(mesh.vertices):
        p = basis.data[i].co
        x, y, z = p.x, p.y, p.z
        ax = abs(x)
        if ax < 0.016 or ax > 0.082:
            continue
        if y < -0.1025 or y > -0.060:
            continue
        if z < 1.500 or z > 1.565:
            continue

        # Smooth bell envelope horizontally so inner & outer eye corners transition seamlessly
        hx = smoothstep(0.016, 0.036, ax) * (1.0 - smoothstep(0.064, 0.080, ax))
        if hx <= 0.001:
            continue

        # Graceful gentle arc for closed lash line
        u = (ax - 0.049) / 0.024
        z_closed = 1.515 - 0.0022 * (1.0 - min(1.0, u * u))

        dz = 0.0
        dy = 0.0
        if z >= 1.539:
            top_fade = smoothstep(1.565, 1.546, z)
            target_z = z_closed + 0.0012 + (z - 1.539) * 0.48
            dz = (target_z - z) * hx * top_fade
            dy = -0.0010 * hx * top_fade * smoothstep(1.560, 1.542, z)
        elif z >= 1.531:
            # Upper lash band descends cleanly to z_closed
            target_z = z_closed + (z - 1.531) * 0.14
            dz = (target_z - z) * hx
            dy = -0.0008 * hx
        elif z >= 1.510:
            # Iris band gently tucks inward (+Y) and compresses smoothly toward z_closed
            tuck_w = smoothstep(1.509, 1.518, z)
            dz = (z_closed - z) * 0.58 * hx * tuck_w
            dy = +0.0022 * hx * tuck_w
        else:
            dz = 0.0
            dy = 0.0

        if abs(dz) > 1e-6 or abs(dy) > 1e-6:
            blink.data[i].co = Vector((x, y + dy, z + dz))
            moved += 1

    print(f"Fixed Blink v3 cleanly: {moved} eyelid vertices adjusted smoothly.")


def build_region_hints(obj):
    """
    Broad anatomical region hints per vertex (Tail, HeadHairSafe, LowerBody, BootZone)
    so the Cycles shader can combine them with PER-PIXEL original atlas colors for razor-sharp
    seams at waist, skirt slit, cuffs, stocking band, bangs, and eyes!
    """
    mesh = obj.data

    def vg_weight(vi, group_name):
        g = obj.vertex_groups.get(group_name)
        if not g:
            return 0.0
        for vg in mesh.vertices[vi].groups:
            if vg.group == g.index:
                return vg.weight
        return 0.0

    if "RegionHint" in mesh.color_attributes:
        mesh.color_attributes.remove(mesh.color_attributes["RegionHint"])
    hint = mesh.color_attributes.new(name="RegionHint", type="BYTE_COLOR", domain="POINT")

    for i, v in enumerate(mesh.vertices):
        x, y, z = v.co
        ax = abs(x)
        w_tail = vg_weight(i, "Part · Ponytail")
        w_head = vg_weight(i, "Part · Head")
        w_boot = vg_weight(i, "Part · Boots")

        # R = Guaranteed Hair shell (Ponytail + crown/back hair + front bangs above nose, NEVER face/eyes/nose)
        is_bangs_or_crown = w_head > 0.5 and (
            (z > 1.556)
            or (y > -0.044)
            or (z >= 1.523 and y < -0.1045)
            or (ax > 0.075 and z > 1.38)
        )
        r_hair = 1.0 if (w_tail > 0.45 or is_bangs_or_crown) else 0.0

        # G = Face/Eye protected zone (front face around eyes/brows/lashes)
        g_face = 1.0 if (w_head > 0.5 and not is_bangs_or_crown and y < -0.040 and z > 1.445) else 0.0

        # B = Boot zone (Z < 0.218)
        b_boot = 1.0 if (w_boot > 0.45 or z < 0.215) else 0.0

        # A = Stocking / Leg zone (0.215 <= Z <= 0.785)
        a_leg = 1.0 if (0.215 <= z <= 0.785) else 0.0

        hint.data[i].color = (r_hair, g_face, b_boot, a_leg)


def create_juicy_bake_material(obj, orig_img):
    mat = bpy.data.materials.new("YunaJuicyBake")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    nodes = nt.nodes
    links = nt.links

    def add(ntype, loc=(0, 0)):
        n = nodes.new(ntype)
        n.location = loc
        return n

    def rgb_mix(mode, fac, a, b, loc=(0, 0)):
        m = add("ShaderNodeMix", loc)
        m.data_type = "RGBA"
        m.blend_type = mode
        m.clamp_result = True
        if isinstance(fac, (int, float)):
            m.inputs["Factor"].default_value = float(fac)
        else:
            links.new(fac, m.inputs["Factor"])
        if isinstance(a, tuple):
            m.inputs["A"].default_value = a
        else:
            links.new(a, m.inputs["A"])
        if isinstance(b, tuple):
            m.inputs["B"].default_value = b
        else:
            links.new(b, m.inputs["B"])
        return m.outputs["Result"]

    def math_op(op, a, b=None, clamp=False, loc=(0, 0)):
        n = add("ShaderNodeMath", loc)
        n.operation = op
        n.use_clamp = clamp
        if isinstance(a, (int, float)):
            n.inputs[0].default_value = float(a)
        else:
            links.new(a, n.inputs[0])
        if b is not None:
            if isinstance(b, (int, float)):
                n.inputs[1].default_value = float(b)
            else:
                links.new(b, n.inputs[1])
        return n.outputs["Value"]

    def lin_ramp(val, edge0, edge1):
        return math_op("DIVIDE", math_op("SUBTRACT", val, edge0), edge1 - edge0, clamp=True)

    def radial_blush(pos_xyz, radius_xyz, strength):
        sub = add("ShaderNodeVectorMath")
        sub.operation = "SUBTRACT"
        links.new(geom_pos, sub.inputs[0])
        sub.inputs[1].default_value = pos_xyz

        div = add("ShaderNodeVectorMath")
        div.operation = "DIVIDE"
        links.new(sub.outputs["Vector"], div.inputs[0])
        div.inputs[1].default_value = radius_xyz

        length = add("ShaderNodeVectorMath")
        length.operation = "LENGTH"
        links.new(div.outputs["Vector"], length.inputs[0])

        inv = math_op("SUBTRACT", 1.0, length.outputs["Value"], clamp=True)
        sq = math_op("MULTIPLY", inv, inv, clamp=True)
        return math_op("MULTIPLY", sq, strength, clamp=True)

    # Geometry & original atlas
    tex_coord = add("ShaderNodeTexCoord")
    geom = add("ShaderNodeNewGeometry")
    geom_pos = tex_coord.outputs["Object"]
    sep_xyz = add("ShaderNodeSeparateXYZ")
    links.new(geom_pos, sep_xyz.inputs["Vector"])
    sep_norm = add("ShaderNodeSeparateXYZ")
    links.new(geom.outputs["Normal"], sep_norm.inputs["Vector"])

    orig_tex = add("ShaderNodeTexImage")
    orig_tex.image = orig_img

    # Original atlas RGB (linear in Cycles, so convert rough thresholds in linear space!)
    # Note: in linear space:
    # - Pale ivory skin / white hair: lum > 0.35 (sRGB > 0.63)
    # - Lavender sweater (#7F8AB8): B > R + 0.06, lum in [0.10, 0.45]
    # - Charcoal skirt (#262835) / stockings (#35303A) / boots (#1C1E26): lum < 0.14
    sep_orig = add("ShaderNodeSeparateColor")
    links.new(orig_tex.outputs["Color"], sep_orig.inputs["Color"])
    oR, oG, oB = sep_orig.outputs["Red"], sep_orig.outputs["Green"], sep_orig.outputs["Blue"]
    oLum = math_op("DIVIDE", math_op("ADD", math_op("ADD", oR, oG), oB), 3.0)
    b_minus_r = math_op("SUBTRACT", oB, oR)
    r_minus_b = math_op("SUBTRACT", oR, oB)

    # Region hints
    hint_attr = add("ShaderNodeAttribute")
    hint_attr.attribute_name = "RegionHint"
    sep_hint = add("ShaderNodeSeparateColor")
    links.new(hint_attr.outputs["Color"], sep_hint.inputs["Color"])
    h_hair = sep_hint.outputs["Red"]
    h_face = sep_hint.outputs["Green"]
    h_boot = sep_hint.outputs["Blue"]
    h_leg = hint_attr.outputs["Alpha"]

    # Per-pixel sharp material masks derived from ORIGINAL ATLAS pixels + clean Z bands!
    # 1. Hair mask: hair shell AND bright neutral silver-white (lum > 0.24)
    px_hair = math_op("MULTIPLY", lin_ramp(h_hair, 0.35, 0.65), lin_ramp(oLum, 0.18, 0.28), clamp=True)

    # 2. Sweater mask: NOT hair, Z in [0.85, 1.46], distinctly blue-lavender (B - R > 0.035) and medium brightness
    z_sweater_ok = math_op("MULTIPLY", lin_ramp(sep_xyz.outputs["Z"], 0.85, 0.90), lin_ramp(sep_xyz.outputs["Z"], 1.46, 1.44), clamp=True)
    is_lavender = math_op("MULTIPLY", lin_ramp(b_minus_r, 0.025, 0.055), lin_ramp(oLum, 0.06, 0.12), clamp=True)
    px_sweater = math_op("MULTIPLY", math_op("SUBTRACT", 1.0, px_hair, clamp=True),
                         math_op("MULTIPLY", z_sweater_ok, is_lavender, clamp=True), clamp=True)

    # 3. Skirt mask: NOT hair, NOT sweater, Z in [0.82, 1.15], dark charcoal (lum < 0.16)
    z_skirt_ok = math_op("MULTIPLY", lin_ramp(sep_xyz.outputs["Z"], 0.81, 0.84), lin_ramp(sep_xyz.outputs["Z"], 1.14, 1.10), clamp=True)
    is_dark_cloth = lin_ramp(oLum, 0.20, 0.13)
    px_skirt = math_op("MULTIPLY", math_op("SUBTRACT", 1.0, math_op("ADD", px_hair, px_sweater, clamp=True), clamp=True),
                       math_op("MULTIPLY", z_skirt_ok, is_dark_cloth, clamp=True), clamp=True)

    # 4. Stocking mask: leg region (0.215..0.785) AND dark/mid sheer stocking pixels (lum < 0.22)
    px_stocking = math_op("MULTIPLY", lin_ramp(h_leg, 0.3, 0.7), lin_ramp(oLum, 0.26, 0.16), clamp=True)

    # 5. Boot leather & silver buckle mask: boot region (Z < 0.215)
    boot_zone = lin_ramp(h_boot, 0.3, 0.7)
    px_metal = math_op("MULTIPLY", boot_zone, lin_ramp(oLum, 0.14, 0.24), clamp=True)
    px_boot = math_op("MULTIPLY", boot_zone, math_op("SUBTRACT", 1.0, px_metal, clamp=True), clamp=True)

    # 6. Eye/lash preserve mask: inside face zone AND (dark lash lum < 0.26 OR purple iris B - R > 0.03)
    is_eye_dark = lin_ramp(oLum, 0.30, 0.18)
    is_eye_purple = lin_ramp(b_minus_r, 0.025, 0.065)
    z_eye_band = math_op("MULTIPLY", lin_ramp(sep_xyz.outputs["Z"], 1.500, 1.508), lin_ramp(sep_xyz.outputs["Z"], 1.548, 1.541), clamp=True)
    px_eye = math_op("MULTIPLY", lin_ramp(h_face, 0.3, 0.7),
                     math_op("MULTIPLY", z_eye_band, math_op("MAXIMUM", is_eye_dark, is_eye_purple, clamp=True), clamp=True), clamp=True)

    # 7. Skin mask: bright warm/ivory pixels (lum > 0.26, NOT lavender) that are NOT hair, NOT eye, NOT boot!
    not_lavender = lin_ramp(b_minus_r, 0.045, 0.015)
    is_bright_skin = math_op("MULTIPLY", lin_ramp(oLum, 0.24, 0.34), not_lavender, clamp=True)
    occupied = math_op("ADD", math_op("ADD", px_hair, px_sweater, clamp=True),
                       math_op("ADD", math_op("ADD", px_skirt, px_stocking, clamp=True),
                               math_op("ADD", boot_zone, px_eye, clamp=True), clamp=True), clamp=True)
    px_skin = math_op("MULTIPLY", is_bright_skin, math_op("SUBTRACT", 1.0, occupied, clamp=True), clamp=True)

    # Ambient occlusion
    ao_hair = add("ShaderNodeAmbientOcclusion")
    ao_hair.samples = 16
    ao_hair.inputs["Distance"].default_value = 0.055

    ao_cloth = add("ShaderNodeAmbientOcclusion")
    ao_cloth.samples = 16
    ao_cloth.inputs["Distance"].default_value = 0.09

    # Triplanar X vs Y side blend weight
    abs_nx = math_op("ABSOLUTE", sep_norm.outputs["X"])
    side_blend = lin_ramp(abs_nx, 0.45, 0.70)
    front_face = math_op("MULTIPLY", sep_norm.outputs["Y"], -1.0, clamp=True)

    def sample_vertical(img_data, u_fb, u_lr, v_val):
        vec_fb = add("ShaderNodeCombineXYZ")
        links.new(u_fb, vec_fb.inputs["X"])
        links.new(v_val, vec_fb.inputs["Y"])
        t_fb = add("ShaderNodeTexImage")
        t_fb.image = img_data
        t_fb.extension = "REPEAT"
        links.new(vec_fb.outputs["Vector"], t_fb.inputs["Vector"])

        vec_lr = add("ShaderNodeCombineXYZ")
        links.new(u_lr, vec_lr.inputs["X"])
        links.new(v_val, vec_lr.inputs["Y"])
        t_lr = add("ShaderNodeTexImage")
        t_lr.image = img_data
        t_lr.extension = "REPEAT"
        links.new(vec_lr.outputs["Vector"], t_lr.inputs["Vector"])

        return rgb_mix("MIX", side_blend, t_fb.outputs["Color"], t_lr.outputs["Color"])

    # 1. HAIR
    hair_img = bpy.data.images.load(str(TEX_HAIR), check_existing=True)
    hair_strands = sample_vertical(
        hair_img,
        math_op("MULTIPLY", sep_xyz.outputs["X"], 5.4),
        math_op("MULTIPLY", sep_xyz.outputs["Y"], 5.4),
        math_op("DIVIDE", math_op("SUBTRACT", sep_xyz.outputs["Z"], 0.90), 0.86),
    )
    hair_bc = add("ShaderNodeBrightContrast")
    hair_bc.inputs["Bright"].default_value = -0.02
    hair_bc.inputs["Contrast"].default_value = 0.16
    links.new(hair_strands, hair_bc.inputs["Color"])
    hair_ao = rgb_mix("MIX", ao_hair.outputs["AO"], hex_lin("#8a83a4"), (1.0, 1.0, 1.0, 1.0))
    hair_shaded = rgb_mix("MULTIPLY", 0.82, hair_bc.outputs["Color"], hair_ao)
    c_ring = math_op("SUBTRACT", 1.0, math_op("DIVIDE", math_op("ABSOLUTE", math_op("SUBTRACT", sep_xyz.outputs["Z"], 1.605)), 0.045), clamp=True)
    c_ring = math_op("MULTIPLY", c_ring, c_ring, clamp=True)
    p_ring = math_op("SUBTRACT", 1.0, math_op("DIVIDE", math_op("ABSOLUTE", math_op("SUBTRACT", sep_xyz.outputs["Z"], 1.46)), 0.065), clamp=True)
    p_ring = math_op("MULTIPLY", p_ring, p_ring, clamp=True)
    hair_final = rgb_mix("SCREEN", math_op("ADD", math_op("MULTIPLY", c_ring, 0.22), math_op("MULTIPLY", p_ring, 0.14), clamp=True),
                         hair_shaded, hex_lin("#ffffff"))

    # 2. SWEATER (clean vertical ribbed knit)
    swtr_img = bpy.data.images.load(str(TEX_SWEATER), check_existing=True)
    swtr_raw = sample_vertical(
        swtr_img,
        math_op("MULTIPLY", sep_xyz.outputs["X"], 4.2),
        math_op("MULTIPLY", sep_xyz.outputs["Y"], 4.2),
        math_op("MULTIPLY", sep_xyz.outputs["Z"], 3.4),
    )
    swtr_soft = rgb_mix("MIX", 0.32, swtr_raw, hex_lin("#7d88b6"))
    swtr_ao = rgb_mix("MIX", ao_cloth.outputs["AO"], hex_lin("#545c84"), hex_lin("#ffffff"))
    swtr_shaded = rgb_mix("MULTIPLY", 0.85, swtr_soft, swtr_ao)
    bust_hl = radial_blush((0.0, -0.14, 1.245), (0.14, 0.10, 0.08), 0.18)
    swtr_final = rgb_mix("SCREEN", bust_hl, swtr_shaded, hex_lin("#b4bde0"))

    # 3. SKIRT (obsidian charcoal-navy satin twill)
    skirt_img = bpy.data.images.load(str(TEX_SKIRT), check_existing=True)
    skrt_raw = sample_vertical(
        skirt_img,
        math_op("MULTIPLY", sep_xyz.outputs["X"], 4.4),
        math_op("MULTIPLY", sep_xyz.outputs["Y"], 4.4),
        math_op("MULTIPLY", sep_xyz.outputs["Z"], 4.4),
    )
    skrt_rich = rgb_mix("MULTIPLY", 0.55, skrt_raw, hex_lin("#7c849b"))
    skrt_ao = rgb_mix("MIX", ao_cloth.outputs["AO"], hex_lin("#484d64"), hex_lin("#d0d6e8"))
    skrt_shaded = rgb_mix("MULTIPLY", 0.85, skrt_rich, skrt_ao)
    waist_t = lin_ramp(sep_xyz.outputs["Z"], 1.050, 1.058)
    skrt_wb = rgb_mix("MULTIPLY", math_op("MULTIPLY", waist_t, 0.42), skrt_shaded, hex_lin("#585e74"))
    hip_hl = radial_blush((0.0, -0.11, 0.96), (0.14, 0.12, 0.075), 0.12)
    skrt_final = rgb_mix("SCREEN", hip_hl, skrt_wb, hex_lin("#505770"))

    # 4. JUICY ANIME SKIN (warm ivory-peach + soft rosy cheeks, eyelids, lips, ears, thighs, fingertips)
    warm_skin = hex_lin("#fce0e4")
    skin_base = rgb_mix("MIX", 0.82, orig_tex.outputs["Color"], warm_skin)
    skin_ao = rgb_mix("MIX", ao_cloth.outputs["AO"], hex_lin("#de98a0"), (1.0, 1.0, 1.0, 1.0))
    skin_col = rgb_mix("MULTIPLY", 0.72, skin_base, skin_ao)

    cheek_l = radial_blush((0.036, -0.095, 1.497), (0.028, 0.035, 0.020), 0.56)
    cheek_r = radial_blush((-0.036, -0.095, 1.497), (0.028, 0.035, 0.020), 0.56)
    nose_warm = radial_blush((0.0, -0.105, 1.499), (0.015, 0.022, 0.014), 0.24)
    face_blush = math_op("ADD", math_op("ADD", cheek_l, cheek_r, clamp=True), nose_warm, clamp=True)
    skin_col = rgb_mix("MIX", face_blush, skin_col, hex_lin("#f296a6"))

    # Warm peach-rose upper eyelid tint (clean closed-eye aesthetic!)
    lid_l = radial_blush((0.046, -0.092, 1.546), (0.028, 0.028, 0.016), 0.30)
    lid_r = radial_blush((-0.046, -0.092, 1.546), (0.028, 0.028, 0.016), 0.30)
    skin_col = rgb_mix("MIX", math_op("ADD", lid_l, lid_r, clamp=True), skin_col, hex_lin("#f4aebc"))

    # Rosy anime lip tint
    lip_mask = radial_blush((0.0, -0.096, 1.466), (0.013, 0.022, 0.008), 0.68)
    skin_col = rgb_mix("MIX", lip_mask, skin_col, hex_lin("#e67c90"))

    # Rosy ears
    ear_l = radial_blush((0.088, -0.045, 1.515), (0.025, 0.032, 0.028), 0.40)
    ear_r = radial_blush((-0.088, -0.045, 1.515), (0.025, 0.032, 0.028), 0.40)
    skin_col = rgb_mix("MIX", math_op("ADD", ear_l, ear_r, clamp=True), skin_col, hex_lin("#f096a6"))

    # Juicy upper thighs & skirt-slit blush + glossy highlight
    thigh_l = radial_blush((0.062, -0.045, 0.805), (0.075, 0.095, 0.070), 0.42)
    thigh_r = radial_blush((-0.062, -0.045, 0.805), (0.075, 0.095, 0.070), 0.42)
    thigh_blush = math_op("ADD", thigh_l, thigh_r, clamp=True)
    skin_col = rgb_mix("MIX", thigh_blush, skin_col, hex_lin("#f4a2b2"))
    thigh_gloss = math_op("MULTIPLY", thigh_blush, math_op("POWER", front_face, 3.0, clamp=True), clamp=True)
    skin_col = rgb_mix("SCREEN", math_op("MULTIPLY", thigh_gloss, 0.24), skin_col, hex_lin("#fff4f6"))

    # Fingertip blush
    hand_blush = math_op("MULTIPLY", lin_ramp(sep_xyz.outputs["Z"], 0.925, 0.870), 0.36, clamp=True)
    skin_col = rgb_mix("MIX", hand_blush, skin_col, hex_lin("#f29aa8"))

    # 5. SHEER THIGH-HIGH STOCKINGS
    cuff_t = lin_ramp(sep_xyz.outputs["Z"], 0.720, 0.732)
    abs_ny = math_op("ABSOLUTE", sep_norm.outputs["Y"])
    sheer_curve = math_op("POWER", abs_ny, 1.8, clamp=True)
    knee_band = math_op("SUBTRACT", 1.0, math_op("DIVIDE", math_op("ABSOLUTE", math_op("SUBTRACT", sep_xyz.outputs["Z"], 0.49)), 0.075), clamp=True)
    sheer_val = math_op("ADD", math_op("MULTIPLY", sheer_curve, 0.72), math_op("MULTIPLY", knee_band, 0.14), clamp=True)
    stck_sheer = rgb_mix("MIX", sheer_val, hex_lin("#262330"), hex_lin("#5c505d"))
    stck_ao = rgb_mix("MIX", ao_cloth.outputs["AO"], hex_lin("#6a6478"), hex_lin("#ffffff"))
    stck_sheer = rgb_mix("MULTIPLY", 0.75, stck_sheer, stck_ao)
    stck_final = rgb_mix("MIX", cuff_t, stck_sheer, hex_lin("#191822"))

    # 6. GLOSSY PATENT LEATHER BOOTS + SILVER BUCKLES
    boot_gloss = math_op("POWER", front_face, 4.5, clamp=True)
    boot_base = rgb_mix("MIX", ao_cloth.outputs["AO"], hex_lin("#0e1017"), hex_lin("#1c202c"))
    boot_final = rgb_mix("SCREEN", math_op("MULTIPLY", boot_gloss, 0.34), boot_base, hex_lin("#7d859c"))
    metal_final = rgb_mix("MIX", ao_cloth.outputs["AO"], hex_lin("#6c7282"), hex_lin("#dbe1ee"))

    # 7. VIBRANT LAVENDER EYES
    hsv = add("ShaderNodeHueSaturation")
    hsv.inputs["Saturation"].default_value = 1.28
    hsv.inputs["Value"].default_value = 1.02
    links.new(orig_tex.outputs["Color"], hsv.inputs["Color"])
    eye_final = hsv.outputs["Color"]

    # COMPOSITE (pixel-exact original-atlas seams!)
    col = orig_tex.outputs["Color"]
    col = rgb_mix("MIX", px_hair, col, hair_final)
    col = rgb_mix("MIX", px_sweater, col, swtr_final)
    col = rgb_mix("MIX", px_skirt, col, skrt_final)
    col = rgb_mix("MIX", px_stocking, col, stck_final)
    col = rgb_mix("MIX", px_boot, col, boot_final)
    col = rgb_mix("MIX", px_metal, col, metal_final)
    col = rgb_mix("MIX", px_skin, col, skin_col)
    col = rgb_mix("MIX", px_eye, col, eye_final)

    emit = add("ShaderNodeEmission", (400, 0))
    links.new(col, emit.inputs["Color"])
    out = add("ShaderNodeOutputMaterial", (650, 0))
    links.new(emit.outputs["Emission"], out.inputs["Surface"])

    bake_img = bpy.data.images.new("YunaAtlasJuicy", width=BAKE_RES, height=BAKE_RES, alpha=False)
    bake_img.colorspace_settings.name = "sRGB"
    bake_node = add("ShaderNodeTexImage", (400, -320))
    bake_node.image = bake_img
    for n in nodes:
        n.select = False
    bake_node.select = True
    nodes.active = bake_node

    return mat, bake_img


def render_qa_views(rig, hero):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "CYCLES"
    if scene.render.engine == "CYCLES":
        scene.cycles.device = "CPU"
        scene.cycles.samples = 24

    if rig.animation_data and bpy.data.actions.get("Yuna_Idle"):
        rig.animation_data.action = bpy.data.actions["Yuna_Idle"]
        scene.frame_set(1)

    for o in list(scene.objects):
        if o.type in {"CAMERA", "LIGHT"}:
            bpy.data.objects.remove(o, do_unlink=True)

    world = bpy.data.worlds.new("QAWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    if bg:
        bg.inputs[0].default_value = (0.16, 0.17, 0.21, 1.0)
        bg.inputs[1].default_value = 0.72
    scene.world = world

    def add_light(name, ltype, loc, rot_deg, energy, color=(1, 1, 1), size=1.5):
        ld = bpy.data.lights.new(name, ltype)
        ld.energy = energy
        ld.color = color
        if ltype == "AREA":
            ld.size = size
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        lo.rotation_euler = tuple(math.radians(a) for a in rot_deg)
        scene.collection.objects.link(lo)

    add_light("Key", "AREA", (1.2, -1.8, 2.0), (58, 0, 32), 130, (1.0, 0.97, 0.95), 1.8)
    add_light("Fill", "AREA", (-1.5, -1.3, 1.5), (72, 0, -45), 60, (0.86, 0.90, 1.0), 2.2)
    add_light("Rim", "AREA", (0.2, 1.8, 1.9), (65, 0, 175), 105, (0.90, 0.93, 1.0), 1.5)

    cam_data = bpy.data.cameras.new("QACam")
    cam_data.lens = 68
    cam = bpy.data.objects.new("QACam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    def aim_cam(loc, target, lens=68, res=(720, 960)):
        cam_data.lens = lens
        cam.location = Vector(loc)
        direction = Vector(target) - cam.location
        cam.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        scene.render.resolution_x, scene.render.resolution_y = res
        scene.render.resolution_percentage = 100

    blink_kb = hero.data.shape_keys.key_blocks["Blink"]
    relief_kb = hero.data.shape_keys.key_blocks["Relief"]

    views = [
        ("Juicy-Front.png", (0.0, -2.55, 1.00), (0.0, 0.0, 0.94), 55, (760, 1080), 0.0, 0.0),
        ("Juicy-ThreeQuarter.png", (-1.25, -1.95, 1.25), (0.0, 0.0, 1.18), 62, (760, 960), 0.0, 0.0),
        ("Juicy-Back.png", (0.0, 2.45, 1.05), (0.0, 0.0, 0.98), 55, (760, 1080), 0.0, 0.0),
        ("Juicy-EyesOpen.png", (0.0, -0.78, 1.54), (0.0, -0.04, 1.51), 85, (640, 760), 0.0, 0.0),
        ("Juicy-EyesClosed.png", (0.0, -0.78, 1.54), (0.0, -0.04, 1.51), 85, (640, 760), 1.0, 0.0),
    ]

    for filename, loc, target, lens, res, b_val, r_val in views:
        blink_kb.value = b_val
        relief_kb.value = r_val
        bpy.context.view_layer.update()
        aim_cam(loc, target, lens, res)
        scene.render.filepath = str(REVIEW_DIR / filename)
        bpy.ops.render.render(write_still=True)

    blink_kb.value = 0.0
    relief_kb.value = 0.0


def main():
    ensure_backups()
    bpy.ops.wm.open_mainfile(filepath=str(SRC_BLEND))

    rig = bpy.data.objects["YunaRig"]
    hero = bpy.data.objects["YunaLowMesh"]

    orig_pose_pos = rig.data.pose_position
    rig.data.pose_position = "REST"
    bpy.context.view_layer.update()

    source_atlas = BACKUP_ATLAS if BACKUP_ATLAS.exists() else ORIG_ATLAS
    orig_img, vert_rgb = sample_atlas_for_verts(hero.data, source_atlas)

    fix_blink_shape_key(hero, vert_rgb)
    build_region_hints(hero)

    orig_mat = hero.data.materials[0]
    bake_mat, bake_img = create_juicy_bake_material(hero, orig_img)
    hero.data.materials[0] = bake_mat

    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 16
    scene.render.bake.use_pass_direct = False
    scene.render.bake.use_pass_indirect = False
    scene.render.bake.margin = 16

    bpy.ops.object.select_all(action="DESELECT")
    hero.select_set(True)
    bpy.context.view_layer.objects.active = hero

    print(f"Baking {BAKE_RES}x{BAKE_RES} juicy anime atlas v3...")
    bpy.ops.object.bake(type="EMIT")

    bake_img.filepath_raw = str(ORIG_ATLAS)
    bake_img.file_format = "PNG"
    bake_img.save()
    bake_img.pack()
    print("Saved juicy atlas:", ORIG_ATLAS)

    orig_mat.use_nodes = True
    for node in orig_mat.node_tree.nodes:
        if node.type == "TEX_IMAGE":
            node.image = bake_img
        elif node.type == "BSDF_PRINCIPLED":
            node.inputs["Roughness"].default_value = 0.72
            node.inputs["Metallic"].default_value = 0.0
    hero.data.materials[0] = orig_mat
    bpy.data.materials.remove(bake_mat)

    if "RegionHint" in hero.data.color_attributes:
        hero.data.color_attributes.remove(hero.data.color_attributes["RegionHint"])

    rig.data.pose_position = orig_pose_pos
    bpy.context.view_layer.update()

    bpy.ops.wm.save_as_mainfile(filepath=str(OUT_BLEND), compress=True)

    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    hero.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.export_scene.fbx(
        filepath=str(DEST_DIR / "YunaLow.fbx"),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        bake_anim_use_all_actions=True,
        bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.2,
        mesh_smooth_type="FACE",
        path_mode="STRIP",
    )
    print("Exported Unity FBX:", DEST_DIR / "YunaLow.fbx")

    render_qa_views(rig, hero)
    print("QA renders v3 saved to:", REVIEW_DIR)


if __name__ == "__main__":
    main()
