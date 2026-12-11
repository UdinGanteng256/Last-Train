"""Generate stylized anime textures for Yuna (MC_Character_Sheet.png identity).

Run inside Blender Python (uses numpy) or standalone Python with numpy + zlib/struct PNG writer.
Outputs 2K/1K PNGs into ArtSource/Hero/textures/.
"""
import os
import struct
import zlib
import numpy as np


def write_png_rgba(path, img_rgba_u8):
    """Write an (H, W, 4) uint8 array to PNG (top-to-bottom row order) without PIL."""
    h, w, c = img_rgba_u8.shape
    assert c == 4
    raw_rows = b"".join(b"\x00" + img_rgba_u8[y].tobytes() for y in range(h))
    compressed = zlib.compress(raw_rows, level=6)

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", compressed) + chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)


def write_png_rgb(path, img_rgb_u8):
    """Write an (H, W, 3) uint8 array to RGB PNG."""
    h, w, c = img_rgb_u8.shape
    assert c == 3
    raw_rows = b"".join(b"\x00" + img_rgb_u8[y].tobytes() for y in range(h))
    compressed = zlib.compress(raw_rows, level=6)

    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", compressed) + chunk(b"IEND", b"")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(png)


def _hex(h):
    h = h.lstrip("#")
    return np.array([int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)], dtype=np.float32) / 255.0


def _smoothstep(edge0, edge1, x):
    t = np.clip((x - edge0) / (edge1 - edge0 + 1e-8), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def _blend(dst, color, alpha):
    a = np.clip(alpha, 0.0, 1.0)[..., None]
    return dst * (1.0 - a) + color[None, None, :] * a


def generate_body_texture(out_path, size=2048):
    """Generate T_Yuna_Body_BaseColor.png (2048x2048).

    UV layout (u in [0,1] left->right, v in [0,1] bottom->top):
      - Face/Head: u in [0.02, 0.48], v in [0.02, 0.98]
          u=0.25 is dead-center front (-Y)
          v=0.15 chin, v=0.28 mouth, v=0.39 nose, v=0.49..0.58 eyes, v=0.63 brows, v=0.72..0.95 forehead/scalp
      - Legs/Stockings: u in [0.52, 0.80], v in [0.02, 0.98]
          v=0.05 ankle, v=0.67..0.72 stocking top cuff, v=0.73..0.95 bare upper thigh
      - Neck/Hands/Extra skin: u in [0.82, 0.98], v in [0.02, 0.98]
    """
    H = W = size
    # Note: image row 0 is top (v=1.0), row H-1 is bottom (v=0.0)
    u = np.linspace(0.0, 1.0, W, dtype=np.float32)[None, :]
    v = np.linspace(1.0, 0.0, H, dtype=np.float32)[:, None]

    skin_base = _hex("#EEDAD7")
    skin_shadow = _hex("#D2B1B2")
    skin_blush = _hex("#E6A9B2")
    lip_col = _hex("#BC7D86")
    lash_col = _hex("#201F30")
    brow_col = _hex("#8C899A")
    iris_dark = _hex("#3E3D76")
    iris_mid = _hex("#7F8AB8")
    iris_light = _hex("#C6CDF6")
    pupil_col = _hex("#1B1A33")
    sclera_col = _hex("#FAF9FC")
    sclera_shadow = _hex("#C8C9E0")

    img = np.ones((H, W, 3), dtype=np.float32) * skin_base[None, None, :]

    # --- 1. FACE / HEAD REGION (u in [0.0, 0.50]) ---
    face_mask = (u <= 0.50).astype(np.float32)
    # Subtle jaw/neck/under-chin shading
    chin_shade = (1.0 - _smoothstep(0.08, 0.22, v)) * face_mask
    img = _blend(img, skin_shadow, chin_shade * 0.35)

    # Subtle scalp shadow near crown so hair roots blend softly
    scalp_shade = _smoothstep(0.76, 0.94, v) * face_mask
    img = _blend(img, _hex("#DFDDE6"), scalp_shade * 0.55)

    # Soft cheek blush under eyes
    for side in (-1.0, 1.0):
        cx = 0.25 + side * 0.056
        cy = 0.435
        d_blush = np.sqrt(((u - cx) / 0.036) ** 2 + ((v - cy) / 0.020) ** 2)
        blush_a = (1.0 - _smoothstep(0.0, 1.0, d_blush)) * 0.28 * face_mask
        img = _blend(img, skin_blush, blush_a)

    # Delicate anime nose tip shadow (u=0.25, v=0.39)
    d_nose = np.sqrt(((u - 0.252) / 0.006) ** 2 + ((v - 0.392) / 0.013) ** 2)
    nose_a = (1.0 - _smoothstep(0.2, 1.0, d_nose)) * 0.62 * face_mask
    img = _blend(img, skin_shadow, nose_a)

    # Restrained neutral mouth (u=0.25, v=0.295)
    mouth_u = (u - 0.25) / 0.022
    mouth_curve = 0.295 + 0.002 * (mouth_u ** 2)
    d_mouth = np.abs(v - mouth_curve) / 0.0032
    mouth_x = np.abs(mouth_u)
    mouth_a = (1.0 - _smoothstep(0.4, 1.0, d_mouth)) * (1.0 - _smoothstep(0.75, 1.05, mouth_x)) * 0.88 * face_mask
    img = _blend(img, lip_col, mouth_a)
    # Subtle lower lip shadow
    d_llip = np.sqrt(((u - 0.25) / 0.014) ** 2 + ((v - 0.281) / 0.0045) ** 2)
    img = _blend(img, skin_shadow, (1.0 - _smoothstep(0.2, 1.0, d_llip)) * 0.38 * face_mask)

    # Eyes (Left eye at u > 0.25 -> u=0.298, Right eye at u < 0.25 -> u=0.202)
    # Cool calm half-lidded mature anime look matching MC_Character_Sheet.png!
    for side in (-1.0, 1.0):
        ex = 0.25 + side * 0.048
        ey = 0.506
        ew = 0.033
        eh = 0.029

        # Local coords normalized to eye box
        lx = (u - ex) / ew  # -1..1 (mirror slightly if side<0)
        sx = lx * side      # +1 outer corner, -1 inner corner
        ly = (v - ey) / eh

        # Almond-shaped anime sclera aperture (slightly flat/cool upper lid)
        upper_lid = 0.72 - 0.28 * (sx ** 2) + 0.10 * sx
        lower_lid = -0.68 + 0.34 * (sx ** 2) - 0.05 * sx
        in_eye = (ly < upper_lid) & (ly > lower_lid) & (np.abs(sx) < 1.02)

        # Sclera base + top lid shadow
        sclera_a = in_eye.astype(np.float32) * face_mask
        img = _blend(img, sclera_col, sclera_a)
        top_shade = _smoothstep(0.22, 0.72, ly) * sclera_a
        img = _blend(img, sclera_shadow, top_shade * 0.65)

        # Iris (centered slightly inward and tall oval)
        ix = (u - (ex - side * 0.0015)) / (ew * 0.52)
        iy = (v - (ey - 0.001)) / (eh * 0.85)
        ir_r = np.sqrt(ix ** 2 + iy ** 2)
        in_iris = (ir_r < 1.0) & in_eye

        # Iris vertical gradient: dark top, lavender mid, bright lower-crescent
        iris_v = np.clip((iy + 1.0) * 0.5, 0.0, 1.0)  # 0 bottom, 1 top
        iris_rgb = (
            iris_light * (1.0 - _smoothstep(0.15, 0.55, iris_v))[..., None]
            + iris_mid * (_smoothstep(0.15, 0.55, iris_v) * (1.0 - _smoothstep(0.55, 0.88, iris_v)))[..., None]
            + iris_dark * _smoothstep(0.55, 0.88, iris_v)[..., None]
        )
        # Fallback smooth blend
        t_low = 1.0 - _smoothstep(0.12, 0.52, iris_v)
        t_high = _smoothstep(0.52, 0.85, iris_v)
        iris_col_grid = iris_mid[None, None, :] * (1.0 - t_low[..., None] - t_high[..., None])
        iris_col_grid = iris_mid[None, None, :]
        iris_col_grid = iris_col_grid * (1.0 - t_low[..., None]) + iris_light[None, None, :] * t_low[..., None]
        iris_col_grid = iris_col_grid * (1.0 - t_high[..., None]) + iris_dark[None, None, :] * t_high[..., None]

        # Dark iris outer rim
        rim = _smoothstep(0.78, 0.98, ir_r)
        iris_col_grid = iris_col_grid * (1.0 - rim[..., None] * 0.65) + iris_dark[None, None, :] * (rim[..., None] * 0.65)

        iris_a = (1.0 - _smoothstep(0.92, 1.0, ir_r)) * sclera_a
        img = img * (1.0 - iris_a[..., None]) + iris_col_grid * iris_a[..., None]

        # Pupil
        pupil_a = (1.0 - _smoothstep(0.30, 0.38, ir_r)) * sclera_a
        img = _blend(img, pupil_col, pupil_a)

        # Specular highlights (one crisp top-left highlight dot + tiny lower glint)
        d_hl1 = np.sqrt(((u - (ex - 0.0045)) / 0.0038) ** 2 + ((v - (ey + 0.0055)) / 0.0042) ** 2)
        hl1_a = (1.0 - _smoothstep(0.55, 1.0, d_hl1)) * sclera_a
        img = _blend(img, np.array([1.0, 1.0, 1.0], dtype=np.float32), hl1_a)

        d_hl2 = np.sqrt(((u - (ex + 0.0035)) / 0.0022) ** 2 + ((v - (ey - 0.006)) / 0.0022) ** 2)
        hl2_a = (1.0 - _smoothstep(0.45, 1.0, d_hl2)) * sclera_a * 0.85
        img = _blend(img, np.array([1.0, 1.0, 1.0], dtype=np.float32), hl2_a)

        # Upper eyelash line (crisp dark stroke + subtle outer wing)
        lash_dist = np.abs(ly - upper_lid)
        lash_thick = 0.24 - 0.07 * (sx ** 2) + 0.06 * np.clip(sx, 0.0, 1.0)
        lash_a = (1.0 - _smoothstep(lash_thick * 0.65, lash_thick * 1.25, lash_dist)) * (1.0 - _smoothstep(0.92, 1.15, np.abs(sx))) * face_mask
        img = _blend(img, lash_col, lash_a)

        # Lower subtle lash rim
        llash_dist = np.abs(ly - lower_lid)
        llash_a = (1.0 - _smoothstep(0.05, 0.13, llash_dist)) * (1.0 - _smoothstep(0.65, 0.95, np.abs(sx))) * 0.55 * face_mask
        img = _blend(img, lash_col, llash_a)

        # Subtle eyelid crease above upper lash
        crease_dist = np.abs(ly - (upper_lid + 0.34))
        crease_a = (1.0 - _smoothstep(0.04, 0.11, crease_dist)) * (1.0 - _smoothstep(0.55, 0.85, np.abs(sx))) * 0.35 * face_mask
        img = _blend(img, skin_shadow, crease_a)

        # Eyebrow (thin platinum-grey brow at v ~ 0.585)
        by = 0.580 + 0.006 * (1.0 - sx ** 2) - 0.004 * sx
        brow_dist = np.abs(v - by) / 0.0032
        brow_a = (1.0 - _smoothstep(0.4, 1.0, brow_dist)) * (1.0 - _smoothstep(0.70, 1.02, np.abs(sx))) * 0.85 * face_mask
        img = _blend(img, brow_col, brow_a)

    # --- 2. LEGS / THIGH-HIGH STOCKINGS REGION (u in [0.51, 0.81]) ---
    leg_mask = ((u >= 0.50) & (u <= 0.81)).astype(np.float32)
    # u_leg centered around 0.66 (front of leg = 0.66)
    leg_center_dist = np.abs((u - 0.66) / 0.14)
    sheer_highlight = (1.0 - _smoothstep(0.0, 0.85, leg_center_dist))
    stocking_dark = _hex("#20222E")
    stocking_sheer = _hex("#494A5B")
    stocking_band = _hex("#161822")

    stocking_col = stocking_dark[None, None, :] * (1.0 - sheer_highlight[..., None] * 0.72) + stocking_sheer[None, None, :] * (sheer_highlight[..., None] * 0.72)

    # Stocking covers v < 0.72; cuff band is v in [0.665, 0.72]; above 0.72 is bare thigh skin
    in_stocking = (1.0 - _smoothstep(0.716, 0.722, v)) * leg_mask
    img = img * (1.0 - in_stocking[..., None]) + stocking_col * in_stocking[..., None]

    in_band = (_smoothstep(0.662, 0.668, v) * (1.0 - _smoothstep(0.716, 0.722, v))) * leg_mask
    img = _blend(img, stocking_band, in_band * 0.92)

    # Subtle skin shadow just above stocking band
    band_shadow = (_smoothstep(0.720, 0.723, v) * (1.0 - _smoothstep(0.723, 0.738, v))) * leg_mask
    img = _blend(img, skin_shadow, band_shadow * 0.45)

    # --- 3. NECK / HANDS REGION (u in [0.81, 1.0]) ---
    hand_mask = (u > 0.81).astype(np.float32)
    fingertip_blush = (1.0 - _smoothstep(0.05, 0.25, v)) * hand_mask
    img = _blend(img, skin_blush, fingertip_blush * 0.25)

    rgb_u8 = np.clip(img * 255.0 + 0.5, 0, 255).astype(np.uint8)
    write_png_rgb(out_path, rgb_u8)


def generate_outfit_textures(base_path, rough_path, metal_path, size=2048):
    """Generate T_Yuna_Outfit_BaseColor, Roughness, and Metallic maps.

    UV layout:
      - Turtleneck Top & Sleeves: u in [0.02, 0.48], v in [0.02, 0.58]
      - High-Waist Slit Skirt:    u in [0.52, 0.98], v in [0.02, 0.58]
      - Glossy Ankle Boots:       u in [0.02, 0.48], v in [0.62, 0.98]
      - Silver Metal Hardware:    u in [0.52, 0.74], v in [0.62, 0.98]
      - Purple Earring Gems:      u in [0.76, 0.98], v in [0.62, 0.98]
    """
    H = W = size
    u = np.linspace(0.0, 1.0, W, dtype=np.float32)[None, :]
    v = np.linspace(1.0, 0.0, H, dtype=np.float32)[:, None]

    img = np.zeros((H, W, 3), dtype=np.float32)
    rough = np.ones((H, W), dtype=np.float32) * 0.80
    metal = np.zeros((H, W), dtype=np.float32)

    # 1. Turtleneck Top (u <= 0.50, v <= 0.60) - ribbed muted lavender #7F8AB8
    m_top = (u <= 0.50) & (v <= 0.60)
    top_base = _hex("#7F8AB8")
    top_dark = _hex("#5B6591")
    top_light = _hex("#98A2CD")
    # Vertical knit ribs along u
    rib = 0.5 + 0.5 * np.sin(u * 2.0 * np.pi * 96.0)
    rib_col = top_dark[None, None, :] * (1.0 - rib[..., None]) + top_light[None, None, :] * rib[..., None]
    top_col = top_base[None, None, :] * 0.58 + rib_col * 0.42
    # Subtle fold shading at collar & waist
    waist_shade = (1.0 - _smoothstep(0.02, 0.14, v)) * 0.18
    top_col = top_col * (1.0 - waist_shade[..., None])
    img = np.where(m_top[..., None], top_col, img)
    rough = np.where(m_top, 0.86 - 0.06 * rib, rough)

    # 2. High-Waist Skirt (u > 0.50, v <= 0.60) - dark charcoal navy #1F222D
    m_skirt = (u > 0.50) & (v <= 0.60)
    skirt_base = _hex("#202330")
    skirt_stitch = _hex("#2E3346")
    # Subtle fabric weave + waistband seam near v=0.52
    weave = 0.5 + 0.5 * np.sin(u * 2.0 * np.pi * 120.0) * np.sin(v * 2.0 * np.pi * 120.0)
    skirt_col = skirt_base[None, None, :] * 0.90 + skirt_stitch[None, None, :] * (0.10 * weave[..., None])
    waistband = _smoothstep(0.49, 0.51, v)
    skirt_col = skirt_col * (1.0 - 0.12 * waistband[..., None])
    img = np.where(m_skirt[..., None], skirt_col, img)
    rough = np.where(m_skirt, 0.76, rough)

    # 3. Glossy Black Ankle Boots (u <= 0.50, v > 0.60) - #13151D
    m_boots = (u <= 0.50) & (v > 0.60)
    boot_base = _hex("#14161F")
    boot_shine = _hex("#2A2E3F")
    # Subtle leather seam / crease highlight
    seam = np.exp(-((v - 0.78) / 0.008) ** 2) * 0.35 + np.exp(-((v - 0.92) / 0.008) ** 2) * 0.25
    boot_col = boot_base[None, None, :] + (boot_shine - boot_base)[None, None, :] * seam[..., None]
    img = np.where(m_boots[..., None], boot_col, img)
    rough = np.where(m_boots, 0.20, rough)

    # 4. Silver Metal Hardware (0.50 < u <= 0.75, v > 0.60)
    m_silver = (u > 0.50) & (u <= 0.75) & (v > 0.60)
    img = np.where(m_silver[..., None], _hex("#D8DCE6")[None, None, :], img)
    rough = np.where(m_silver, 0.22, rough)
    metal = np.where(m_silver, 0.92, metal)

    # 5. Purple Earring Gems (u > 0.75, v > 0.60)
    m_gem = (u > 0.75) & (v > 0.60)
    gem_dark = _hex("#5B4FC2")
    gem_bright = _hex("#B7AEF8")
    grad = _smoothstep(0.65, 0.92, v)
    gem_col = gem_dark[None, None, :] * (1.0 - grad[..., None]) + gem_bright[None, None, :] * grad[..., None]
    img = np.where(m_gem[..., None], gem_col, img)
    rough = np.where(m_gem, 0.14, rough)
    metal = np.where(m_gem, 0.15, metal)

    write_png_rgb(base_path, np.clip(img * 255.0 + 0.5, 0, 255).astype(np.uint8))

    # Roughness & Metallic at 1024x1024 (grayscale RGB)
    r_half = rough[::2, ::2]
    m_half = metal[::2, ::2]
    r_rgb = np.repeat(np.clip(r_half * 255.0 + 0.5, 0, 255).astype(np.uint8)[..., None], 3, axis=2)
    m_rgb = np.repeat(np.clip(m_half * 255.0 + 0.5, 0, 255).astype(np.uint8)[..., None], 3, axis=2)
    write_png_rgb(rough_path, r_rgb)
    write_png_rgb(metal_path, m_rgb)


def generate_hair_texture(out_path, size=1024):
    """Generate T_Yuna_Hair_BaseColor.png (1024x1024) platinum silver-white hair with soft strand streaks."""
    H = W = size
    u = np.linspace(0.0, 1.0, W, dtype=np.float32)[None, :]
    v = np.linspace(1.0, 0.0, H, dtype=np.float32)[:, None]

    hair_main = _hex("#E6E6EE")
    hair_mid = _hex("#CBCBD9")
    hair_root = _hex("#A6A7BD")

    # Fine vertical hair strands along u
    s1 = 0.5 + 0.5 * np.sin(u * 2.0 * np.pi * 36.0 + 0.3 * np.sin(v * 6.0))
    s2 = 0.5 + 0.5 * np.sin(u * 2.0 * np.pi * 96.0)
    strand = 0.65 * s1 + 0.35 * s2

    col = hair_mid[None, None, :] * (1.0 - strand[..., None]) + hair_main[None, None, :] * strand[..., None]
    # Subtle darker shadow at roots (v near 1.0) and tips, plus soft halo sheen around v=0.68
    root_shade = _smoothstep(0.80, 1.0, v) * 0.52
    tip_shade = (1.0 - _smoothstep(0.0, 0.16, v)) * 0.32
    halo = np.exp(-((v - 0.68) / 0.07) ** 2) * 0.10
    col = col * (1.0 - root_shade[..., None] - tip_shade[..., None]) + hair_root[None, None, :] * (root_shade[..., None] + tip_shade[..., None])
    col = np.clip(col + halo[..., None], 0.0, 1.0)

    write_png_rgb(out_path, np.clip(col * 255.0 + 0.5, 0, 255).astype(np.uint8))


def main(out_dir=None):
    if out_dir is None:
        out_dir = os.path.join(os.path.dirname(os.path.abspath(__file__)), "textures")
    os.makedirs(out_dir, exist_ok=True)
    generate_body_texture(os.path.join(out_dir, "T_Yuna_Body_BaseColor.png"), size=2048)
    generate_outfit_textures(
        os.path.join(out_dir, "T_Yuna_Outfit_BaseColor.png"),
        os.path.join(out_dir, "T_Yuna_Outfit_Roughness.png"),
        os.path.join(out_dir, "T_Yuna_Outfit_Metallic.png"),
        size=2048,
    )
    generate_hair_texture(os.path.join(out_dir, "T_Yuna_Hair_BaseColor.png"), size=1024)
    print("Generated textures in:", out_dir)


if __name__ == "__main__":
    main()
