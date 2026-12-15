#!/usr/bin/env python3
"""
Generate high-DPI studio UI sprites for The Last Train matching the
atmospheric weathered vertical-strip Main Menu and minimalist dark Settings UI.
Outputs PNGs directly into Assets/_Game/Art/RailUI/.
"""
import math
import os
import random
from PIL import Image, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "Assets", "_Game", "Art", "RailUI")
os.makedirs(OUT_DIR, exist_ok=True)


def load_font(candidates, size):
    for path in candidates:
        if os.path.exists(path):
            try:
                return ImageFont.truetype(path, size)
            except OSError:
                continue
    return ImageFont.load_default()


def value_noise_2d(w, h, scale, seed):
    rng = random.Random(seed)
    gw = max(2, int(w / scale) + 2)
    gh = max(2, int(h / scale) + 2)
    grid = [[rng.random() for _ in range(gw)] for _ in range(gh)]
    img = Image.new("L", (gw, gh))
    px = img.load()
    for y in range(gh):
        for x in range(gw):
            px[x, y] = int(grid[y][x] * 255)
    return img.resize((w, h), Image.Resampling.BICUBIC)


def make_menu_banner_strip():
    """Full-height architectural dark vertical weathered banner strip (560x1080)."""
    w, h = 560, 1080
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    # Subtle straight architectural border with fine concrete/ink edge weathering (±2.5px)
    rng = random.Random(42)
    left_edge = []
    right_edge = []
    l_pts = [rng.uniform(-2.2, 2.2) for _ in range(120)]
    r_pts = [rng.uniform(-2.2, 2.2) for _ in range(120)]

    def sample_curve(pts, t):
        pos = t * (len(pts) - 1)
        i0 = int(pos)
        i1 = min(len(pts) - 1, i0 + 1)
        f = pos - i0
        f = f * f * (3 - 2 * f)
        return pts[i0] * (1 - f) + pts[i1] * f

    for y in range(h):
        t = y / (h - 1)
        jitter_l = sample_curve(l_pts, t) + rng.uniform(-0.8, 0.8)
        jitter_r = sample_curve(r_pts, t) + rng.uniform(-0.8, 0.8)
        # Subtle localized weathered notches like the HEAT GUARDIAN pillar
        if 0.36 < t < 0.385:
            jitter_l += 4.5 * math.sin((t - 0.36) / 0.025 * math.pi)
        if 0.61 < t < 0.635:
            jitter_r -= 4.0 * math.sin((t - 0.61) / 0.025 * math.pi)
        left_edge.append(22.0 + jitter_l)
        right_edge.append(w - 22.0 + jitter_r)

    mask = Image.new("L", (w, h), 0)
    mpx = mask.load()
    n_fine = value_noise_2d(w, h, 4, 101).load()
    n_coarse = value_noise_2d(w, h, 42, 202).load()

    for y in range(h):
        lx = left_edge[y]
        rx = right_edge[y]
        for x in range(w):
            dist = min(x - lx, rx - x)
            if dist < -2.0:
                continue
            if dist < 5.0:
                edge_fade = max(0.0, min(1.0, (dist + 1.5) / 5.5))
                grit = (n_fine[x, y] / 255.0) * 0.55 + (n_coarse[x, y] / 255.0) * 0.45
                a = edge_fade * (0.78 + 0.22 * grit)
            else:
                a = 0.91 + 0.04 * (n_coarse[x, y] / 255.0)
            mpx[x, y] = int(max(0, min(255, a * 242)))

    n_mist = value_noise_2d(w, h, 110, 303).load()
    px = img.load()
    for y in range(h):
        ty = y / (h - 1)
        for x in range(w):
            a = mpx[x, y]
            if a == 0:
                continue
            mist = n_mist[x, y] / 255.0
            grain = (n_fine[x, y] - 128) * 0.025
            # Deep soot obsidian charcoal with subtle moody slate texture
            r = int(max(7, min(30, 10 + mist * 7 + grain + (1 - ty) * 2)))
            g = int(max(9, min(33, 12 + mist * 8 + grain + (1 - ty) * 3)))
            b = int(max(12, min(38, 16 + mist * 10 + grain + (1 - ty) * 4)))
            px[x, y] = (r, g, b, a)

    out = os.path.join(OUT_DIR, "menu-banner-strip.png")
    img.save(out)
    return out


def draw_tracked_text(draw, text, center_x, y, font, fill, tracking):
    widths = [draw.textbbox((0, 0), ch, font=font)[2] - draw.textbbox((0, 0), ch, font=font)[0] for ch in text]
    total_w = sum(widths) + tracking * max(0, len(text) - 1)
    cursor_x = center_x - total_w / 2.0
    for ch, cw in zip(text, widths):
        bbox = draw.textbbox((0, 0), ch, font=font)
        draw.text((cursor_x - bbox[0], y), ch, font=font, fill=fill)
        cursor_x += cw + tracking


def make_title_logo():
    """Distressed bold stacked title 'THE / LAST / TRAIN' matching HEAT GUARDIAN silhouette."""
    w, h = 1080, 360
    heavy_candidates = [
        "/System/Library/Fonts/Supplemental/Arial Black.ttf",
        "/System/Library/Fonts/Supplemental/Impact.ttf",
        "/System/Library/Fonts/Supplemental/DIN Condensed Bold.ttf",
        "/System/Library/Fonts/HelveticaNeue.ttc",
    ]
    clean_candidates = [
        "/System/Library/Fonts/Supplemental/DIN Alternate Bold.ttf",
        "/System/Library/Fonts/Supplemental/Futura.ttc",
        "/System/Library/Fonts/Avenir Next.ttc",
        "/System/Library/Fonts/HelveticaNeue.ttc",
    ]

    font_the = load_font(clean_candidates, 28)
    font_last = load_font(heavy_candidates, 192)
    font_train = load_font(heavy_candidates, 112)

    text_layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    tdraw = ImageDraw.Draw(text_layer)

    # Subtle tracked eyebrow "THE"
    draw_tracked_text(tdraw, "THE", w // 2, 6, font_the, (226, 230, 238, 245), tracking=28)

    # Massive tight-tracked "LAST"
    draw_tracked_text(tdraw, "LAST", w // 2, 16, font_last, (252, 253, 255, 255), tracking=6)

    # Wide bold "TRAIN" locked tightly directly underneath LAST (like HEAT / GUARDIAN)
    draw_tracked_text(tdraw, "TRAIN", w // 2, 206, font_train, (246, 248, 252, 255), tracking=22)

    # High-contrast subtle frost/concrete distress (bright white core with gritty grey patches)
    n_big = value_noise_2d(w, h, 40, 701).load()
    n_med = value_noise_2d(w, h, 9, 702).load()
    n_fine = value_noise_2d(w, h, 3, 703).load()

    tpx = text_layer.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = tpx[x, y]
            if a == 0 or y < 38:
                continue
            b_val = n_big[x, y] / 255.0
            m_val = n_med[x, y] / 255.0
            f_val = n_fine[x, y] / 255.0
            combined = b_val * 0.48 + m_val * 0.34 + f_val * 0.18

            # Keep mostly crisp bright white, drop into cool slate weathering only on lower bands
            if combined < 0.42:
                shade = 0.72 + (combined / 0.42) * 0.24
            else:
                shade = 0.96 + ((combined - 0.42) / 0.58) * 0.04
            nr = int(r * shade)
            ng = int(g * shade)
            nb = int(min(255, b * (shade * 1.015)))

            if combined < 0.21:
                na = int(a * max(0.32, combined / 0.21))
            else:
                na = a
            tpx[x, y] = (nr, ng, nb, na)

    shadow = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    alpha_ch = text_layer.split()[3]
    shadow.paste((4, 6, 10, 210), (0, 6), alpha_ch)
    shadow = shadow.filter(ImageFilter.GaussianBlur(radius=5))

    final = Image.alpha_composite(shadow, text_layer)
    out = os.path.join(OUT_DIR, "title-logo.png")
    final.save(out)
    return out


def make_pointer_triangle(filename, direction="right"):
    """Crisp supersampled white triangle indicator."""
    s = 4
    w, h = 64 * s, 64 * s
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    if direction == "right":
        # Sleek sharp dart triangle matching HEAT GUARDIAN pointer
        pts = [(16 * s, 14 * s), (54 * s, 32 * s), (16 * s, 50 * s), (22 * s, 32 * s)]
    elif direction == "left_nav":
        pts = [(46 * s, 12 * s), (16 * s, 32 * s), (46 * s, 52 * s)]
    else:  # right_nav
        pts = [(18 * s, 12 * s), (48 * s, 32 * s), (18 * s, 52 * s)]
    draw.polygon(pts, fill=(255, 255, 255, 255))
    img = img.resize((64, 64), Image.Resampling.LANCZOS)
    out = os.path.join(OUT_DIR, filename)
    img.save(out)
    return out


def make_slider_knob():
    """Hollow white circular knob with dark charcoal core matching Reference 1."""
    s = 4
    size = 64 * s
    img = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    pad = 6 * s
    # Outer white circle
    draw.ellipse((pad, pad, size - pad, size - pad), fill=(255, 255, 255, 255))
    # Inner dark warm-charcoal circle
    inner = 13 * s
    draw.ellipse((inner, inner, size - inner, size - inner), fill=(30, 27, 24, 255))
    img = img.resize((64, 64), Image.Resampling.LANCZOS)
    out = os.path.join(OUT_DIR, "slider-knob.png")
    img.save(out)
    return out


def make_slider_track():
    """Clean horizontal bar sprite (white so Image.color tints it)."""
    s = 4
    w, h = 64 * s, 16 * s
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle((0, 2 * s, w - 1, h - 2 * s - 1), radius=6 * s, fill=(255, 255, 255, 255))
    img = img.resize((64, 16), Image.Resampling.LANCZOS)
    out = os.path.join(OUT_DIR, "slider-track.png")
    img.save(out)
    return out


def make_row_highlight():
    """Clean 9-sliceable rounded pill highlight for active Settings rows."""
    s = 2
    w, h = 256 * s, 64 * s
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle((2, 2, w - 3, h - 3), radius=16 * s, fill=(255, 255, 255, 255))
    img = img.resize((256, 64), Image.Resampling.LANCZOS)
    out = os.path.join(OUT_DIR, "row-highlight.png")
    img.save(out)
    return out


def make_dark_panel():
    """Minimalist obsidian panel with subtle warm 1px hairline border (9-sliceable)."""
    w, h = 256, 256
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    draw.rounded_rectangle((1, 1, w - 2, h - 2), radius=10, fill=(22, 20, 19, 242), outline=(66, 60, 54, 165), width=2)
    out = os.path.join(OUT_DIR, "dark-panel.png")
    img.save(out)
    return out


def main():
    files = [
        make_menu_banner_strip(),
        make_title_logo(),
        make_pointer_triangle("menu-pointer.png", "right"),
        make_pointer_triangle("arrow-left.png", "left_nav"),
        make_pointer_triangle("arrow-right.png", "right_nav"),
        make_slider_knob(),
        make_slider_track(),
        make_row_highlight(),
        make_dark_panel(),
    ]
    for f in files:
        print("Generated:", os.path.relpath(f, ROOT))


if __name__ == "__main__":
    main()
