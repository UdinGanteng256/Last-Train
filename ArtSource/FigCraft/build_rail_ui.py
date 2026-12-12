"""Author The Last Train Japanese night-train RailUI assets with FigCraft CLI.

Generates:
  - ArtSource/FigCraft/RailUI.figcraft (editable multi-page FigCraft document)
  - ArtSource/FigCraft/rail_ui_commands.json (reproducible command log)
  - ArtSource/FigCraft/svg/*.svg (clean vector source exports)
  - ArtSource/FigCraft/previews/*.png (composited Unity screen & state previews)
  - Assets/_Game/Art/RailUI/*.png (alpha @2x PNG sprites for Unity uGUI)
"""

from __future__ import annotations

import json
import subprocess
from pathlib import Path

FOLDER = Path(__file__).resolve().parent
ROOT = FOLDER.parent.parent
UNITY_RAIL_UI = ROOT / "Assets" / "_Game" / "Art" / "RailUI"
SVG_DIR = FOLDER / "svg"
PREVIEW_DIR = FOLDER / "previews"
DOC = FOLDER / "RailUI.figcraft"
CLI = "/Users/pathihlegender/.local/bin/figcraft-cli"

# Midnight Ivory Lavender palette (aligned with TrainUI.cs & DEVELOPMENT_BRIEF.md)
NIGHT_TOP = "#121728F2"
NIGHT_BOT = "#1B2239ED"
NIGHT_HUD_TOP = "#121728E6"
NIGHT_HUD_BOT = "#1B2239DF"
INK = "#EEF0FA"
IVORY = "#F0E8DD"
IVORY_DIM = "#F0E8DD1F"
IVORY_SOFT = "#F0E8DD38"
IVORY_MUTED = "#B8BED5"
LILAC = "#D0BEE8"
LILAC_BORDER = "#D0BEE88C"
LILAC_RULE = "#D0BEE859"
LILAC_PERF = "#D0BEE833"
STEEL_LAVENDER = "#7F8AB8"
SUNRISE = "#EAC49B"
SUNRISE_SOFT = "#EAC49B80"
SHADOW_CARD = "#03050C99"
SHADOW_HUD = "#03050C80"

# Button state palette
BTN_PRI_TOP = "#D8C8EE"
BTN_PRI_BOT = "#C4B0DF"
BTN_PRI_SEL_TOP = "#F6ECD3"
BTN_PRI_SEL_BOT = "#EAD8B0"
BTN_SEC_TOP = "#2A314A"
BTN_SEC_BOT = "#343B57"
BTN_SEC_SEL_TOP = "#444E72"
BTN_SEC_SEL_BOT = "#525D86"
NIGHT_INK = "#151A2B"


def chamfer_path(w: float, h: float, c: float) -> str:
    """Return an octagonal chamfered rectangle SVG path."""
    return (
        f"M {c} 0 L {w - c} 0 L {w} {c} L {w} {h - c} "
        f"L {w - c} {h} L {c} {h} L 0 {h - c} L 0 {c} Z"
    )


def chapter_path(w: float, h: float, c_left: float, c_right: float) -> str:
    """Return a directional Japanese destination-plate SVG path."""
    return (
        f"M {c_left} 0 L {w - c_right} 0 L {w} {c_right} L {w} {h - c_right} "
        f"L {w - c_right} {h} L {c_left} {h} L 0 {h - c_left} L 0 {c_left} Z"
    )


class FigCraftBuilder:
    def __init__(self) -> None:
        self.commands: list[dict] = []
        self.next_id = 2  # Page 1 is id=1 when created from scratch

    def add(self, op: str, **params) -> dict:
        self.commands.append({"command": op, "params": params})
        return {"command": op, "params": params}

    def run_batch(self, cmds: list[dict], infile: Path | None = None, outfile: Path = DOC) -> list[int]:
        script_path = FOLDER / "_batch_tmp.json"
        script_path.write_text(json.dumps(cmds, ensure_ascii=False, indent=2) + "\n")
        args = [CLI, "run", str(script_path)]
        if infile is not None:
            args += ["--in", str(infile)]
        args += ["--out", str(outfile)]
        proc = subprocess.run(args, capture_output=True, text=True, check=True)
        ids = []
        for line in proc.stdout.splitlines():
            if line.startswith("{"):
                data = json.loads(line)
                if not data.get("ok", True):
                    raise RuntimeError(f"FigCraft step failed: {data}")
                res = data.get("result") or {}
                if "id" in res:
                    ids.append(res["id"])
        script_path.unlink(missing_ok=True)
        return ids


def make_prompt_plate(parent: int, w: float = 600, h: float = 64) -> tuple[list[dict], list[dict]]:
    """Build prompt-plate (9-sliceable horizontally & vertically; corner-shoulder punches)."""
    pad = 6
    bw, bh = w - pad * 2, h - pad * 2  # 588 x 52
    cmds = [
        {
            "command": "vector.create",
            "params": {
                "path": chamfer_path(bw, bh, 6),
                "x": pad,
                "y": pad,
                "parent": parent,
                "props": {
                    "name": "prompt_body",
                    "fills": [{"type": "linearGradient", "stops": [NIGHT_HUD_TOP, NIGHT_HUD_BOT], "from": [0.5, 0], "to": [0.5, 1]}],
                    "stroke": LILAC_BORDER,
                    "strokeWeight": 1.1,
                    "strokeAlign": "inside",
                },
            },
        },
        # Corner-zone top/bottom rail punches (within 40px of edges so 9-slice horizontal/vertical never distorts them)
        {"command": "node.create", "params": {"type": "ellipse", "name": "punch_tl", "parent": parent, "x": pad + 26 - 4.5, "y": pad - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "punch_bl", "parent": parent, "x": pad + 26 - 4.5, "y": pad + bh - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "punch_tr", "parent": parent, "x": pad + bw - 26 - 4.5, "y": pad - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "punch_br", "parent": parent, "x": pad + bw - 26 - 4.5, "y": pad + bh - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
    ]
    post = [
        # Inner hairline frame
        {
            "command": "vector.create",
            "params": {
                "path": chamfer_path(bw - 10, bh - 8, 4),
                "x": pad + 5,
                "y": pad + 4,
                "parent": parent,
                "props": {
                    "name": "inner_frame",
                    "fills": [],
                    "stroke": IVORY_DIM,
                    "strokeWeight": 1,
                    "strokeAlign": "inside",
                },
            },
        },
    ]
    # Left & right vertical perforation ticks (vector path avoids rotation anchor offset)
    perf_h = bh - 18
    post.extend([
        {"command": "vector.create", "params": {"path": f"M 0 0 L 0 {perf_h}", "x": pad + 26, "y": pad + 9, "parent": parent, "props": {"name": "perf_l", "fills": [], "stroke": "#D0BEE852", "strokeWeight": 1, "dashes": [2, 3]}}},
        {"command": "vector.create", "params": {"path": f"M 0 0 L 0 {perf_h}", "x": pad + bw - 26, "y": pad + 9, "parent": parent, "props": {"name": "perf_r", "fills": [], "stroke": "#D0BEE852", "strokeWeight": 1, "dashes": [2, 3]}}},
        # Left & right subtle timetable accent bars (inside 54px endcaps)
        {"command": "node.create", "params": {"type": "rectangle", "name": "accent_l", "parent": parent, "x": pad + 13, "y": pad + 14, "width": 2, "height": bh - 28, "props": {"fill": SUNRISE, "opacity": 0.78, "cornerRadius": 1}}},
        {"command": "node.create", "params": {"type": "rectangle", "name": "accent_r", "parent": parent, "x": pad + bw - 15, "y": pad + 14, "width": 2, "height": bh - 28, "props": {"fill": LILAC, "opacity": 0.68, "cornerRadius": 1}}},
    ])
    # Timetable micro-ticks in left/right corner zones (clear of x=26 perforation)
    for dx in (34, 40, 46):
        post.append({"command": "node.create", "params": {"type": "rectangle", "name": f"tick_tl_{dx}", "parent": parent, "x": pad + dx, "y": pad + 4, "width": 1, "height": 4, "props": {"fill": IVORY_SOFT}}})
        post.append({"command": "node.create", "params": {"type": "rectangle", "name": f"tick_tr_{dx}", "parent": parent, "x": pad + bw - dx - 1, "y": pad + 4, "width": 1, "height": 4, "props": {"fill": IVORY_SOFT}}})
    return cmds, post


def make_memory_plate(parent: int, w: float = 590, h: float = 479) -> tuple[list[dict], list[dict]]:
    """Build memory-plate matching exact 574x463 card inside 8px shadow pad."""
    pad = 8
    bw, bh = w - pad * 2, h - pad * 2  # 574 x 463
    stub_y = pad + 92  # y=100: sits cleanly between memoryLabel (ends y=91) and memoryText (starts y=109)
    cmds = [
        {
            "command": "vector.create",
            "params": {
                "path": chamfer_path(bw, bh, 12),
                "x": pad,
                "y": pad,
                "parent": parent,
                "props": {
                    "name": "memory_body",
                    "fills": [{"type": "linearGradient", "stops": ["#13182AF2", "#181E34EE"], "from": [0.5, 0], "to": [0.5, 1]}],
                    "stroke": LILAC_BORDER,
                    "strokeWeight": 1.25,
                    "strokeAlign": "inside",
                },
            },
        },
        # Side scissor notches aligned with header/body ticket separation (y=100)
        {"command": "node.create", "params": {"type": "ellipse", "name": "notch_l", "parent": parent, "x": pad - 7.5, "y": stub_y - 7.5, "width": 15, "height": 15, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "notch_r", "parent": parent, "x": pad + bw - 7.5, "y": stub_y - 7.5, "width": 15, "height": 15, "props": {"fill": "#FF0000"}}},
        # Bottom edge timetable alignment notches
        {"command": "node.create", "params": {"type": "ellipse", "name": "notch_bl", "parent": parent, "x": pad + 37 - 4.5, "y": pad + bh - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "notch_br", "parent": parent, "x": pad + bw - 37 - 4.5, "y": pad + bh - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
    ]
    post = [
        # Inner quiet ivory border
        {
            "command": "vector.create",
            "params": {
                "path": chamfer_path(bw - 12, bh - 12, 8),
                "x": pad + 6,
                "y": pad + 6,
                "parent": parent,
                "props": {
                    "name": "inner_ivory_frame",
                    "fills": [],
                    "stroke": IVORY_DIM,
                    "strokeWeight": 1,
                    "strokeAlign": "inside",
                },
            },
        },
        # Header stub horizontal tear perforation (cleanly in the y=100 gap)
        {"command": "vector.create", "params": {"path": f"M 0 0 L {bw - 40} 0", "x": pad + 20, "y": stub_y, "parent": parent, "props": {"name": "stub_perforation", "fills": [], "stroke": "#D0BEE833", "strokeWeight": 1, "dashes": [3, 5]}}},
        # Right stub vertical tear perforation (x=564 is 16px outside photo & continue button)
        {"command": "vector.create", "params": {"path": f"M 0 0 L 0 {bh - 134}", "x": pad + bw - 18, "y": stub_y + 18, "parent": parent, "props": {"name": "right_stub_perf", "fills": [], "stroke": "#F0E8DD28", "strokeWeight": 1, "dashes": [2, 5]}}},
        # Subtle corner registration dot near top-right header
        {"command": "node.create", "params": {"type": "ellipse", "name": "reg_dot_tr", "parent": parent, "x": pad + bw - 32, "y": pad + 35, "width": 5, "height": 5, "props": {"fill": SUNRISE, "opacity": 0.68}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "reg_ring_tr", "parent": parent, "x": pad + bw - 35, "y": pad + 32, "width": 11, "height": 11, "props": {"fills": [], "stroke": "#D0BEE859", "strokeWeight": 1}}},
    ]
    # Top & bottom timetable ruler micro-ticks
    for i, dx in enumerate(range(52, 160, 14)):
        is_major = (i % 3 == 0)
        tick_h = 6 if is_major else 4
        tick_col = SUNRISE_SOFT if is_major else "#D0BEE844"
        post.append({"command": "node.create", "params": {"type": "rectangle", "name": f"top_tick_l_{i}", "parent": parent, "x": pad + dx, "y": pad + 6, "width": 1, "height": tick_h, "props": {"fill": tick_col}}})
        post.append({"command": "node.create", "params": {"type": "rectangle", "name": f"top_tick_r_{i}", "parent": parent, "x": pad + bw - dx - 1, "y": pad + 6, "width": 1, "height": tick_h, "props": {"fill": tick_col}}})
        post.append({"command": "node.create", "params": {"type": "rectangle", "name": f"bot_tick_l_{i}", "parent": parent, "x": pad + dx, "y": pad + bh - 6 - tick_h, "width": 1, "height": tick_h, "props": {"fill": tick_col}}})
        post.append({"command": "node.create", "params": {"type": "rectangle", "name": f"bot_tick_r_{i}", "parent": parent, "x": pad + bw - dx - 1, "y": pad + bh - 6 - tick_h, "width": 1, "height": tick_h, "props": {"fill": tick_col}}})
    return cmds, post


def make_chapter_plate(parent: int, w: float = 268, h: float = 52) -> tuple[list[dict], list[dict]]:
    """Build chapter-plate (Japanese rail car destination / timetable strip)."""
    pad = 6
    bw, bh = w - pad * 2, h - pad * 2  # 256 x 40
    cmds = [
        {
            "command": "vector.create",
            "params": {
                "path": chapter_path(bw, bh, 3, 10),
                "x": pad,
                "y": pad,
                "parent": parent,
                "props": {
                    "name": "chapter_body",
                    "fills": [{"type": "linearGradient", "stops": [NIGHT_HUD_TOP, NIGHT_HUD_BOT], "from": [0, 0.5], "to": [1, 0.5]}],
                    "stroke": "#D0BEE880",
                    "strokeWeight": 1,
                    "strokeAlign": "inside",
                },
            },
        },
        # Punched rail ticket hole near chamfered right tail
        {"command": "node.create", "params": {"type": "ellipse", "name": "tail_hole", "parent": parent, "x": pad + bw - 21, "y": pad + bh / 2 - 3.5, "width": 7, "height": 7, "props": {"fill": "#FF0000"}}},
        # Bottom edge timetable notch
        {"command": "node.create", "params": {"type": "ellipse", "name": "bot_notch", "parent": parent, "x": pad + bw - 38 - 3.5, "y": pad + bh - 3.5, "width": 7, "height": 7, "props": {"fill": "#FF0000"}}},
    ]
    post = [
        # Left vertical carriage-signal bar
        {"command": "node.create", "params": {"type": "rectangle", "name": "signal_bar", "parent": parent, "x": pad + 6, "y": pad + 8, "width": 2.5, "height": bh - 16, "props": {"fills": [{"type": "linearGradient", "stops": [SUNRISE, LILAC], "from": [0.5, 0], "to": [0.5, 1]}], "cornerRadius": 1}}},
        # Bottom lavender timetable hairline
        {"command": "node.create", "params": {"type": "rectangle", "name": "timetable_rule", "parent": parent, "x": pad + 14, "y": pad + bh - 5, "width": bw - 62, "height": 1, "props": {"fills": [{"type": "linearGradient", "stops": ["#D0BEE880", "#D0BEE814"], "from": [0, 0.5], "to": [1, 0.5]}]}}},
        # Perforation dash before right punched stub
        {"command": "vector.create", "params": {"path": f"M 0 0 L 0 {bh - 14}", "x": pad + bw - 38, "y": pad + 7, "parent": parent, "props": {"name": "tail_perf", "fills": [], "stroke": "#D0BEE852", "strokeWeight": 1, "dashes": [2, 3]}}},
    ]
    for i, dx in enumerate((182, 189, 196, 203)):
        post.append({"command": "node.create", "params": {"type": "rectangle", "name": f"chap_tick_{i}", "parent": parent, "x": pad + dx, "y": pad + 4, "width": 1, "height": 4 if i == 0 else 3, "props": {"fill": SUNRISE_SOFT if i == 0 else IVORY_SOFT}}})
    return cmds, post


def make_card_plate(parent: int, w: float = 512, h: float = 512) -> tuple[list[dict], list[dict]]:
    """Build strictly 9-sliceable ticket card plate for Menu / Pause / Credits / End."""
    pad = 8
    bw, bh = w - pad * 2, h - pad * 2  # 496 x 496
    # All punches & ticks stay inside 56px of corners -> 9-slice border = 56px @1x (112px @2x)!
    cmds = [
        {
            "command": "vector.create",
            "params": {
                "path": chamfer_path(bw, bh, 12),
                "x": pad,
                "y": pad,
                "parent": parent,
                "props": {
                    "name": "card_body",
                    "fills": [{"type": "linearGradient", "stops": ["#13182AF2", "#181E34EE"], "from": [0.5, 0], "to": [0.5, 1]}],
                    "stroke": LILAC_BORDER,
                    "strokeWeight": 1.25,
                    "strokeAlign": "inside",
                },
            },
        },
        # Corner-zone punches (x=36 from L/R, or y=36 from T/B -> completely safe from 9-slice middle!)
        {"command": "node.create", "params": {"type": "ellipse", "name": "punch_tl", "parent": parent, "x": pad + 36 - 4.5, "y": pad - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "punch_tr", "parent": parent, "x": pad + bw - 36 - 4.5, "y": pad - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "punch_bl", "parent": parent, "x": pad + 36 - 4.5, "y": pad + bh - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "punch_br", "parent": parent, "x": pad + bw - 36 - 4.5, "y": pad + bh - 4.5, "width": 9, "height": 9, "props": {"fill": "#FF0000"}}},
    ]
    post = [
        {
            "command": "vector.create",
            "params": {
                "path": chamfer_path(bw - 12, bh - 12, 8),
                "x": pad + 6,
                "y": pad + 6,
                "parent": parent,
                "props": {
                    "name": "card_inner_frame",
                    "fills": [],
                    "stroke": IVORY_DIM,
                    "strokeWeight": 1,
                    "strokeAlign": "inside",
                },
            },
        },
        # Corner registration ticks inside 56px corner zones
        {"command": "node.create", "params": {"type": "rectangle", "name": "reg_tl", "parent": parent, "x": pad + 18, "y": pad + 18, "width": 8, "height": 1.5, "props": {"fill": SUNRISE, "opacity": 0.6}}},
        {"command": "node.create", "params": {"type": "rectangle", "name": "reg_tr", "parent": parent, "x": pad + bw - 26, "y": pad + 18, "width": 8, "height": 1.5, "props": {"fill": LILAC, "opacity": 0.55}}},
        {"command": "node.create", "params": {"type": "rectangle", "name": "reg_bl", "parent": parent, "x": pad + 18, "y": pad + bh - 19.5, "width": 8, "height": 1.5, "props": {"fill": LILAC, "opacity": 0.45}}},
        {"command": "node.create", "params": {"type": "rectangle", "name": "reg_br", "parent": parent, "x": pad + bw - 26, "y": pad + bh - 19.5, "width": 8, "height": 1.5, "props": {"fill": SUNRISE, "opacity": 0.5}}},
    ]
    return cmds, post


def make_button_plate(
    parent: int,
    top_hex: str,
    bot_hex: str,
    border_hex: str,
    inner_hex: str,
    accent_hex: str,
    w: float = 280,
    h: float = 52,
) -> tuple[list[dict], list[dict]]:
    """Build 9-sliceable ticket button sprite with corner notches & crisp border."""
    pad = 4
    bw, bh = w - pad * 2, h - pad * 2  # 272 x 44
    cmds = [
        {
            "command": "vector.create",
            "params": {
                "path": chamfer_path(bw, bh, 5),
                "x": pad,
                "y": pad,
                "parent": parent,
                "props": {
                    "name": "btn_body",
                    "fills": [{"type": "linearGradient", "stops": [top_hex, bot_hex], "from": [0.5, 0], "to": [0.5, 1]}],
                    "stroke": border_hex,
                    "strokeWeight": 1.1,
                    "strokeAlign": "inside",
                },
            },
        },
        # Corner-zone micro-notches (x=18 from edge -> strictly inside 24px 9-slice border)
        {"command": "node.create", "params": {"type": "ellipse", "name": "btn_notch_tl", "parent": parent, "x": pad + 16 - 3, "y": pad - 3, "width": 6, "height": 6, "props": {"fill": "#FF0000"}}},
        {"command": "node.create", "params": {"type": "ellipse", "name": "btn_notch_br", "parent": parent, "x": pad + bw - 16 - 3, "y": pad + bh - 3, "width": 6, "height": 6, "props": {"fill": "#FF0000"}}},
    ]
    post = [
        {
            "command": "vector.create",
            "params": {
                "path": chamfer_path(bw - 6, bh - 6, 3),
                "x": pad + 3,
                "y": pad + 3,
                "parent": parent,
                "props": {
                    "name": "btn_inner",
                    "fills": [],
                    "stroke": inner_hex,
                    "strokeWeight": 1,
                    "strokeAlign": "inside",
                },
            },
        },
        # Subtle right-stub rail indicator tick (inside 24px right border)
        {"command": "node.create", "params": {"type": "rectangle", "name": "btn_tick_r", "parent": parent, "x": pad + bw - 14, "y": pad + 13, "width": 2, "height": bh - 26, "props": {"fill": accent_hex, "cornerRadius": 1}}},
    ]
    return cmds, post


def make_divider_rule(parent: int, w: float = 120, h: float = 12) -> list[dict]:
    """Build crisp timetable divider hairline with diamond origin & perforated tail."""
    cy = h / 2
    return [
        # Origin diamond
        {
            "command": "vector.create",
            "params": {
                "path": "M 3.5 0 L 7 3.5 L 3.5 7 L 0 3.5 Z",
                "x": 1,
                "y": cy - 3.5,
                "parent": parent,
                "props": {"name": "origin_diamond", "fill": SUNRISE, "opacity": 0.95},
            },
        },
        # Main lavender rule
        {"command": "node.create", "params": {"type": "rectangle", "name": "main_rule", "parent": parent, "x": 13, "y": cy - 1.0, "width": w - 45, "height": 2.0, "props": {"fill": LILAC, "opacity": 0.92}}},
        # Perforation tail
        {"command": "vector.create", "params": {"path": "M 0 0 L 26 0", "x": w - 28, "y": cy, "parent": parent, "props": {"name": "tail_perf", "fills": [], "stroke": "#D0BEE88C", "strokeWeight": 1.6, "dashes": [3, 4]}}},
    ]


def build_all() -> None:
    UNITY_RAIL_UI.mkdir(parents=True, exist_ok=True)
    SVG_DIR.mkdir(parents=True, exist_ok=True)
    PREVIEW_DIR.mkdir(parents=True, exist_ok=True)

    b = FigCraftBuilder()

    # Step 1: Create sprite frames on Page 1 ("RailUI Sprites")
    sprite_specs = [
        ("prompt-plate", 600, 64, 0, 0),
        ("memory-plate", 590, 479, 680, 0),
        ("chapter-plate", 268, 52, 0, 120),
        ("card-plate", 512, 512, 1340, 0),
        ("button-plate", 280, 52, 0, 220),
        ("button-primary-normal", 280, 52, 310, 220),
        ("button-primary-selected", 280, 52, 0, 300),
        ("button-secondary-normal", 280, 52, 310, 300),
        ("button-secondary-selected", 280, 52, 0, 380),
        ("divider-rule", 120, 12, 310, 380),
    ]
    frame_cmds = [
        {
            "command": "frame.create",
            "params": {"name": name, "width": w, "height": h, "x": x, "y": y, "props": {"fills": []}},
        }
        for name, w, h, x, y in sprite_specs
    ]
    frame_ids = b.run_batch(frame_cmds, infile=None, outfile=DOC)
    frames = {spec[0]: fid for spec, fid in zip(sprite_specs, frame_ids)}

    # Rename Page 1
    b.run_batch([{"command": "page.rename", "params": {"page": 1, "name": "RailUI Sprites"}}], infile=DOC, outfile=DOC)

    # Helper to execute boolean-subtracted sprite body + drop shadow + post-layers
    def build_punched_sprite(name: str, pre_cmds: list[dict], post_cmds: list[dict], shadow_color: str, shadow_y: float, shadow_r: float) -> None:
        ids = b.run_batch(pre_cmds, infile=DOC, outfile=DOC)
        bool_ids = b.run_batch([{"command": "bool.subtract", "params": {"ids": ids}}], infile=DOC, outfile=DOC)
        group_id = bool_ids[0]
        shadow_cmd = {
            "command": "node.set",
            "params": {
                "id": group_id,
                "name": f"{name}_silhouette",
                "effects": [{"type": "dropShadow", "color": shadow_color, "offset": [0, shadow_y], "radius": shadow_r, "spread": 0}],
            },
        }
        b.run_batch([shadow_cmd] + post_cmds, infile=DOC, outfile=DOC)

    # Populate each sprite frame
    p_pre, p_post = make_prompt_plate(frames["prompt-plate"])
    build_punched_sprite("prompt", p_pre, p_post, SHADOW_HUD, 3, 5)

    m_pre, m_post = make_memory_plate(frames["memory-plate"])
    build_punched_sprite("memory", m_pre, m_post, SHADOW_CARD, 4, 7)

    c_pre, c_post = make_chapter_plate(frames["chapter-plate"])
    build_punched_sprite("chapter", c_pre, c_post, SHADOW_HUD, 2, 4)

    k_pre, k_post = make_card_plate(frames["card-plate"])
    build_punched_sprite("card", k_pre, k_post, SHADOW_CARD, 4, 7)

    # White-tintable button base + explicit state variants
    btn_specs = [
        ("button-plate", "#FFFFFF", "#F4F2FA", "#FFFFFFCC", "#00000018", "#00000024"),
        ("button-primary-normal", BTN_PRI_TOP, BTN_PRI_BOT, "#EFE4FFCC", "#FFFFFF45", "#6A568C66"),
        ("button-primary-selected", BTN_PRI_SEL_TOP, BTN_PRI_SEL_BOT, "#EAC49BFF", "#FFFFFF88", "#9D6E3C99"),
        ("button-secondary-normal", BTN_SEC_TOP, BTN_SEC_BOT, "#7F8AB878", "#F0E8DD18", "#D0BEE84D"),
        ("button-secondary-selected", BTN_SEC_SEL_TOP, BTN_SEC_SEL_BOT, "#D0BEE8E6", "#F0E8DD38", "#EAC49BCC"),
    ]
    for bname, tcol, bcol, brd, inn, acc in btn_specs:
        pre, post = make_button_plate(frames[bname], tcol, bcol, brd, inn, acc)
        build_punched_sprite(bname, pre, post, "#03050C55", 2, 3)

    b.run_batch(make_divider_rule(frames["divider-rule"]), infile=DOC, outfile=DOC)

    # Export all PNG sprites (@2x) to Assets/_Game/Art/RailUI and SVGs to ArtSource/FigCraft/svg
    for name, *_ in sprite_specs:
        png_out = UNITY_RAIL_UI / f"{name}.png"
        svg_out = SVG_DIR / f"{name}.svg"
        subprocess.run([CLI, "export", str(DOC), "--node", name, "--scale", "2", "-o", str(png_out)], check=True)
        subprocess.run([CLI, "export", str(DOC), "--node", name, "--format", "svg", "-o", str(svg_out)], check=True)

    # Step 2: Create Page 2 ("Unity Screen & State Previews") compositing exported PNGs over real screenshots
    page2_id = b.run_batch([{"command": "page.add", "params": {"name": "Unity Screen & State Previews"}}], infile=DOC, outfile=DOC)[0]
    pframes = b.run_batch(
        [
            {"command": "frame.create", "params": {"name": "preview-01-menu", "width": 1280, "height": 720, "x": 0, "y": 0, "parent": page2_id, "props": {"fill": "#101525"}}},
            {"command": "frame.create", "params": {"name": "preview-02-hud-prompt", "width": 1280, "height": 720, "x": 1380, "y": 0, "parent": page2_id, "props": {"fill": "#101525"}}},
            {"command": "frame.create", "params": {"name": "preview-03-memory", "width": 1280, "height": 720, "x": 2760, "y": 0, "parent": page2_id, "props": {"fill": "#101525"}}},
            {"command": "frame.create", "params": {"name": "preview-04-states", "width": 1280, "height": 720, "x": 4140, "y": 0, "parent": page2_id, "props": {"fill": "#101525"}}},
        ],
        infile=DOC,
        outfile=DOC,
    )
    pv_menu, pv_hud, pv_mem, pv_states = pframes

    def place_img(parent: int, path: Path, x: float, y: float, w: float, h: float, mode: str = "fill") -> dict:
        return {"command": "image.place", "params": {"path": str(path), "parent": parent, "x": x, "y": y, "width": w, "height": h, "mode": mode}}

    def txt(parent: int, value: str, x: float, y: float, w: float, size: float, color: str = INK, family: str = "Helvetica Neue", align: str = "left", style: str | None = None) -> dict:
        props = {"fontSize": size, "fontFamily": family, "fill": color, "textAlign": align}
        if style:
            props["fontStyle"] = style
        return {"command": "text.create", "params": {"text": value, "x": x, "y": y, "parent": parent, "width": w, "props": props}}

    # Preview 1: Main Menu
    menu_cmds = [
        place_img(pv_menu, ROOT / "Docs/ModularScreenshots/02-awakening.png", 0, 0, 1280, 720),
        {"command": "node.create", "params": {"type": "rectangle", "name": "Curtain", "parent": pv_menu, "x": 0, "y": 0, "width": 1280, "height": 720, "props": {"fill": "#0A0D16", "opacity": 0.34}}},
        place_img(pv_menu, UNITY_RAIL_UI / "card-plate.png", 64, 119, 503, 481),
        txt(pv_menu, "00:00     /     THE LAST SERVICE", 105, 149, 405, 16, LILAC, style="Bold"),
        place_img(pv_menu, UNITY_RAIL_UI / "divider-rule.png", 104, 179, 120, 12, mode="fit"),
        txt(pv_menu, "The Last Train", 102, 198, 425, 55, INK, "Baskerville"),
        txt(pv_menu, "Some things cannot wait.", 105, 282, 405, 22, IVORY_MUTED),
        place_img(pv_menu, UNITY_RAIL_UI / "button-primary-selected.png", 101, 347, 429, 51),
        txt(pv_menu, "Begin journey", 115, 360, 401, 20, NIGHT_INK, align="center", style="Bold"),
        place_img(pv_menu, UNITY_RAIL_UI / "button-secondary-normal.png", 101, 405, 211, 51),
        txt(pv_menu, "Sound  /  On", 111, 418, 191, 19, INK, align="center", style="Bold"),
        place_img(pv_menu, UNITY_RAIL_UI / "button-secondary-normal.png", 319, 405, 211, 51),
        txt(pv_menu, "Motion  /  Full", 329, 418, 191, 19, INK, align="center", style="Bold"),
        place_img(pv_menu, UNITY_RAIL_UI / "button-secondary-normal.png", 101, 458, 429, 51),
        txt(pv_menu, "Credits", 115, 471, 401, 19, INK, align="center", style="Bold"),
        txt(pv_menu, "WASD / arrows   Move     E   Interact     Esc   Pause", 105, 530, 429, 16, IVORY_MUTED),
    ]

    # Preview 2: Ride HUD (Chapter Strip + Prompt Plate + Locked variant)
    hud_cmds = [
        place_img(pv_hud, ROOT / "Docs/ModularScreenshots/02c-locked.png", 0, 0, 1280, 720),
        place_img(pv_hud, UNITY_RAIL_UI / "chapter-plate.png", 27, 23, 268, 52),
        txt(pv_hud, "01   /   AWAKENING", 47, 37, 210, 17, LILAC, style="Bold"),
        place_img(pv_hud, UNITY_RAIL_UI / "prompt-plate.png", 340, 616, 600, 64),
        txt(pv_hud, "Door locked   /   Something is still here", 360, 634, 560, 22, INK, align="center", style="Bold"),
    ]

    # Preview 3: Memory Overlay (Memory Plate with Photograph)
    mem_cmds = [
        place_img(pv_mem, ROOT / "Docs/ModularScreenshots/02-awakening.png", 0, 0, 1280, 720),
        {"command": "node.create", "params": {"type": "rectangle", "name": "Curtain", "parent": pv_mem, "x": 0, "y": 0, "width": 1280, "height": 720, "props": {"fill": "#0A0D16", "opacity": 0.40}}},
        place_img(pv_mem, UNITY_RAIL_UI / "memory-plate.png", 612, 121, 590, 479),
        place_img(pv_mem, UNITY_RAIL_UI / "divider-rule.png", 656, 159, 96, 10, mode="fit"),
        txt(pv_mem, "PHOTOGRAPH", 657, 180, 360, 21, LILAC, style="Bold"),
        txt(pv_mem, "A crease runs through the photograph. I’m squinting. Mom’s still holding the bento bag.", 657, 234, 282, 27, INK),
        place_img(pv_mem, ROOT / "ArtSource/YunaCinematic/References/memory-photo.png", 967, 237, 185, 147),
        txt(pv_mem, "You always got there first.", 657, 444, 491, 22, IVORY_MUTED, style="Italic"),
        place_img(pv_mem, UNITY_RAIL_UI / "button-primary-selected.png", 653, 507, 508, 51),
        txt(pv_mem, "Continue    E", 667, 520, 480, 20, NIGHT_INK, align="center", style="Bold"),
    ]

    # Preview 4: Decision ("Reach out E") + Button & Prompt State Sheet
    state_cmds = [
        place_img(pv_states, ROOT / "Docs/ModularScreenshots/04-reach-out.png", 0, 0, 1280, 720),
        {"command": "node.create", "params": {"type": "rectangle", "name": "TopSheet", "parent": pv_states, "x": 40, "y": 36, "width": 660, "height": 470, "props": {"fill": "#0E1322E8", "stroke": "#D0BEE84D", "strokeWeight": 1, "cornerRadius": 8}}},
        txt(pv_states, "RAILUI COMPONENT & STATE SPECIMEN", 68, 58, 560, 15, LILAC, style="Bold"),
        place_img(pv_states, UNITY_RAIL_UI / "chapter-plate.png", 68, 92, 268, 52),
        txt(pv_states, "04   /   ACCEPTANCE", 88, 106, 210, 17, LILAC, style="Bold"),
        place_img(pv_states, UNITY_RAIL_UI / "prompt-plate.png", 68, 160, 580, 62),
        txt(pv_states, "E   /   Inspect photograph", 88, 177, 540, 22, INK, align="center", style="Bold"),
        place_img(pv_states, UNITY_RAIL_UI / "button-primary-normal.png", 68, 246, 280, 52),
        txt(pv_states, "Primary · Normal", 78, 260, 260, 19, NIGHT_INK, align="center", style="Bold"),
        place_img(pv_states, UNITY_RAIL_UI / "button-primary-selected.png", 374, 246, 280, 52),
        txt(pv_states, "Primary · Selected", 384, 260, 260, 19, NIGHT_INK, align="center", style="Bold"),
        place_img(pv_states, UNITY_RAIL_UI / "button-secondary-normal.png", 68, 314, 280, 52),
        txt(pv_states, "Secondary · Normal", 78, 328, 260, 19, INK, align="center", style="Bold"),
        place_img(pv_states, UNITY_RAIL_UI / "button-secondary-selected.png", 374, 314, 280, 52),
        txt(pv_states, "Secondary · Selected", 384, 328, 260, 19, INK, align="center", style="Bold"),
        place_img(pv_states, UNITY_RAIL_UI / "button-plate.png", 68, 386, 280, 52),
        txt(pv_states, "White Tintable Base", 78, 400, 260, 18, NIGHT_INK, align="center", style="Bold"),
        place_img(pv_states, UNITY_RAIL_UI / "divider-rule.png", 374, 404, 180, 18, mode="fit"),
        # Bottom decision bar matching TrainUI.cs (477, 596, 326, 72)
        place_img(pv_states, UNITY_RAIL_UI / "prompt-plate.png", 380, 594, 520, 64),
        place_img(pv_states, UNITY_RAIL_UI / "button-primary-selected.png", 492, 601, 296, 50),
        txt(pv_states, "Reach out     E", 502, 614, 276, 20, NIGHT_INK, align="center", style="Bold"),
    ]

    b.run_batch(menu_cmds + hud_cmds + mem_cmds + state_cmds, infile=DOC, outfile=DOC)

    for pname in ("preview-01-menu", "preview-02-hud-prompt", "preview-03-memory", "preview-04-states"):
        subprocess.run([CLI, "export", str(DOC), "--node", pname, "-o", str(PREVIEW_DIR / f"{pname}.png")], check=True)

    print("Exported RailUI sprites to:", UNITY_RAIL_UI)
    print("Exported SVG sources to:", SVG_DIR)
    print("Exported previews to:", PREVIEW_DIR)


if __name__ == "__main__":
    build_all()
