from pathlib import Path
import math
import wave

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


ROOT = Path(__file__).resolve().parents[2]
AUDIO_DIR = ROOT / "Assets" / "_Game" / "Audio"
PHOTO_DIR = ROOT / "Assets" / "_Game" / "Art" / "Memory"
AUDIO_DIR.mkdir(parents=True, exist_ok=True)
PHOTO_DIR.mkdir(parents=True, exist_ok=True)

SR = 22050


def fade(data, fade_in=0.02, fade_out=0.04):
    n = len(data)
    fi = min(int(SR * fade_in), n)
    fo = min(int(SR * fade_out), n)
    if fi:
        data[:fi] *= np.linspace(0.0, 1.0, fi, endpoint=False)
    if fo:
        data[-fo:] *= np.linspace(1.0, 0.0, fo, endpoint=True)
    return data


def normalize_pcm(data, peak=0.82):
    data = np.asarray(data, dtype=np.float64)
    maximum = np.max(np.abs(data)) if len(data) else 0.0
    if maximum > 0:
        data *= peak / maximum
    return np.clip(data, -1.0, 1.0)


def write_mono(name, data, sr=SR):
    data = normalize_pcm(fade(np.array(data, dtype=np.float64)))
    pcm = (data * 32767).astype("<i2")
    path = AUDIO_DIR / f"{name}.wav"
    with wave.open(str(path), "wb") as wav:
        wav.setnchannels(1)
        wav.setsampwidth(2)
        wav.setframerate(sr)
        wav.writeframes(pcm.tobytes())
    return path


def train_loop():
    duration = 8.0
    t = np.arange(int(SR * duration), dtype=np.float64) / SR
    rng = np.random.default_rng(1204)
    brown = np.zeros_like(t)
    for i in range(1, len(t)):
        brown[i] = 0.993 * brown[i - 1] + 0.007 * rng.normal()
    brown -= np.mean(brown)

    phase = 2 * np.pi * (t * 8.3 + 0.5 * np.sin(2 * np.pi * 0.11 * t))
    rail = 0.12 * np.sin(phase) + 0.06 * np.sin(phase * 2.01)
    rumble = 0.34 * np.sin(2 * np.pi * 31 * t)
    low = 0.14 * np.sin(2 * np.pi * 47 * t + 0.4)
    noise = 0.08 * brown
    seam = np.minimum(1.0, np.abs(np.cos(np.pi * t / duration)) * 8.0)
    data = (rumble + low + rail + noise) * seam
    data += 0.018 * rng.standard_normal(len(t))

    # Cross-fade boundaries explicitly so the loop starts and ends silently.
    fade_len = int(SR * 0.28)
    ramp = np.linspace(0.0, 1.0, fade_len)
    data[:fade_len] *= ramp
    data[-fade_len:] *= ramp[::-1]
    return data


def footstep():
    duration = 0.62
    t = np.arange(int(SR * duration), dtype=np.float64) / SR
    rng = np.random.default_rng(301)
    data = np.zeros_like(t)
    for hit in (0.10, 0.36):
        rel = t - hit
        local = np.maximum(rel, 0)
        thump = np.exp(-local * 34) * np.sin(2 * np.pi * (72 - 18 * local) * local)
        texture = rng.standard_normal(len(t)) * np.exp(-local * 28)
        data += thump * 0.75 + texture * 0.10
    return data


def door():
    duration = 1.28
    t = np.arange(int(SR * duration), dtype=np.float64) / SR
    rng = np.random.default_rng(404)
    data = np.zeros_like(t)

    # Roller/metal scrape, latch click, and a soft close.
    data += 0.10 * rng.standard_normal(len(t)) * np.exp(-((t - 0.46) / 0.38) ** 2)
    data += 0.22 * np.sin(2 * np.pi * 148 * t) * np.exp(-((t - 0.74) / 0.08) ** 2)
    data += 0.38 * np.sin(2 * np.pi * 92 * (t - 0.96)) * np.exp(-((t - 0.96) / 0.10) ** 2)
    data += 0.12 * np.sin(2 * np.pi * 43 * t) * np.exp(-((t - 1.04) / 0.22) ** 2)
    return data


def click():
    duration = 0.20
    t = np.arange(int(SR * duration), dtype=np.float64) / SR
    rng = np.random.default_rng(505)
    envelope = np.exp(-t * 55)
    data = (
        envelope * (
            0.48 * np.sin(2 * np.pi * 980 * t)
            + 0.20 * np.sin(2 * np.pi * 1550 * t)
            + 0.12 * rng.standard_normal(len(t))
        )
    )
    return data


def felt_piano():
    duration = 8.0
    t = np.arange(int(SR * duration), dtype=np.float64) / SR
    rng = np.random.default_rng(606)
    data = np.zeros_like(t)

    notes = [
        (0.15, 261.63, 2.0),
        (1.55, 329.63, 1.8),
        (3.25, 392.00, 2.1),
        (5.15, 329.63, 1.8),
        (6.55, 261.63, 1.45),
    ]
    for start, hz, length in notes:
        rel = t - start
        active = (rel >= 0) & (rel < length)
        rt = rel[active]
        attack = np.minimum(rt / 0.025, 1.0)
        envelope = attack * np.exp(-rt * 1.15)
        tone = (
            np.sin(2 * np.pi * hz * rt)
            + 0.34 * np.sin(2 * np.pi * 2 * hz * rt + 0.15)
            + 0.10 * np.sin(2 * np.pi * 3 * hz * rt)
        )
        felt = tone * envelope * 0.23
        felt += rng.standard_normal(len(rt)) * envelope * 0.004
        data[active] += felt

    # Slow warm chord bed, kept far below the motif.
    bed = (
        np.sin(2 * np.pi * 130.81 * t)
        + 0.55 * np.sin(2 * np.pi * 196.00 * t)
        + 0.35 * np.sin(2 * np.pi * 261.63 * t)
    ) * (0.018 * (0.65 + 0.35 * np.sin(np.pi * t / duration) ** 2))
    data += bed
    return data


def make_photo():
    size = 512
    image = Image.new("RGB", (size, size), "#EAC49B")
    draw = ImageDraw.Draw(image)

    # Late-afternoon gradient sky and distant platform.
    for y in range(size):
        p = y / (size - 1)
        if p < 0.70:
            c = (
                int(246 * (1 - p) + 228 * p),
                int(197 * (1 - p) + 171 * p),
                int(166 * (1 - p) + 141 * p),
            )
        else:
            c = (91 - int(28 * (p - 0.70) / 0.30),
                 98 - int(16 * (p - 0.70) / 0.30),
                 126 - int(8 * (p - 0.70) / 0.30))
        draw.line((0, y, size, y), fill=c)

    # Horizon, canopy, platform, and tracks.
    draw.polygon([(0, 300), (512, 278), (512, 386), (0, 412)], fill="#343C55")
    draw.polygon([(0, 390), (512, 364), (512, 512), (0, 512)], fill="#262D43")
    draw.line((0, 404, 512, 378), fill="#C4BEB2", width=8)
    draw.line((0, 466, 512, 438), fill="#171B29", width=8)
    draw.polygon([(0, 306), (512, 284), (512, 300), (0, 326)], fill="#171B29")
    draw.rectangle((20, 114, 42, 326), fill="#2A3048")
    draw.polygon([(0, 112), (512, 82), (512, 105), (0, 138)], fill="#343C55")
    draw.rectangle((76, 128, 94, 310), fill="#343C55")
    draw.ellipse((314, 126, 352, 164), fill="#F1C991")
    draw.ellipse((324, 136, 342, 154), fill="#FFF1C5")

    # Soft window reflections and distant lamps.
    for x in (128, 228, 398):
        draw.ellipse((x - 4, 288, x + 4, 296), fill="#EAC49B")
        draw.line((x, 296, x, 390), fill="#565F78", width=3)
    draw.rectangle((0, 0, 512, 512), outline="#F4ECE2", width=18)

    # Mother and daughter: two adult figures with clear age/height cues.
    # Mother at left, daughter Yuna-inspired at right.
    # Mother coat and face.
    draw.ellipse((206, 212, 266, 272), fill="#F0CBB5")
    draw.polygon([(198, 236), (266, 238), (298, 383), (171, 383)], fill="#747D9F")
    draw.polygon([(214, 220), (258, 218), (270, 255), (204, 256)], fill="#B9B0A7")
    draw.ellipse((196, 198, 268, 260), fill="#5A5570")
    draw.ellipse((210, 214, 262, 268), fill="#F0CBB5")
    draw.arc((218, 232, 252, 254), 20, 160, fill="#A16F78", width=2)
    draw.polygon([(220, 236), (236, 246), (252, 236), (240, 254)], fill="#F0CBB5")
    draw.ellipse((224, 226, 229, 231), fill="#343C55")
    draw.ellipse((244, 226, 249, 231), fill="#343C55")
    draw.line((230, 264, 242, 264), fill="#A16F78", width=2)

    # Daughter, recognizable platinum ponytail and lavender clothing.
    draw.ellipse((302, 240, 362, 300), fill="#F0CBB5")
    draw.polygon([(294, 286), (368, 286), (390, 423), (276, 423)], fill="#8A84B4")
    draw.polygon([(306, 292), (354, 292), (344, 392), (318, 392)], fill="#A7A2CA")
    draw.polygon([(332, 278), (380, 334), (386, 368), (361, 368), (338, 316)], fill="#B8B3CB")
    draw.ellipse((296, 226, 368, 302), fill="#E2E2E8")
    draw.ellipse((308, 242, 356, 296), fill="#F0CBB5")
    draw.polygon([(302, 232), (332, 214), (366, 248), (354, 300), (342, 264), (318, 264)], fill="#E2E2E8")
    draw.ellipse((362, 246, 418, 316), fill="#D9DAE4")
    draw.polygon([(350, 264), (414, 292), (386, 318), (344, 302)], fill="#D9DAE4")
    draw.ellipse((320, 258, 324, 263), fill="#6F719C")
    draw.ellipse((342, 258, 346, 263), fill="#6F719C")
    draw.arc((326, 268, 342, 282), 20, 150, fill="#A16F78", width=2)

    # Hands meeting in a gentle hug.
    draw.ellipse((268, 302, 286, 320), fill="#F0CBB5")
    draw.ellipse((294, 308, 312, 326), fill="#F0CBB5")
    draw.line((280, 310, 300, 316), fill="#F0CBB5", width=12)

    # Skirt/stockings and boots for daughter as a small silhouette cue.
    draw.polygon([(300, 380), (374, 380), (364, 438), (310, 438)], fill="#343C55")
    draw.rectangle((314, 435, 342, 462), fill="#171B29")
    draw.rectangle((350, 435, 378, 462), fill="#171B29")
    draw.ellipse((306, 454, 344, 470), fill="#171B29")
    draw.ellipse((342, 454, 382, 470), fill="#171B29")

    # Warm paper grain and vignette; preserve clean 512 px output.
    image = image.filter(ImageFilter.GaussianBlur(0.25))
    vignette = Image.new("L", (size, size), 0)
    vd = ImageDraw.Draw(vignette)
    vd.ellipse((-90, -90, 602, 602), fill=172)
    vignette = vignette.filter(ImageFilter.GaussianBlur(96))
    black = Image.new("RGB", (size, size), "#171B29")
    image = Image.blend(image, black, 0.12)

    grain = np.random.default_rng(707).normal(0, 2.2, (size, size, 1))
    arr = np.asarray(image, dtype=np.int16)
    arr = np.clip(arr + grain, 0, 255).astype(np.uint8)
    image = Image.fromarray(arr, "RGB")
    image.save(PHOTO_DIR / "Photo.png", optimize=True)


if __name__ == "__main__":
    write_mono("Train", train_loop())
    write_mono("Footstep", footstep())
    write_mono("Door", door())
    write_mono("Click", click())
    write_mono("Sunrise", felt_piano())
    make_photo()
