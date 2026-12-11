"""Build the editable cinematic UI boards with the FigCraft CLI."""
import json
import subprocess
from pathlib import Path

FOLDER = Path(__file__).resolve().parent
ROOT = FOLDER.parent.parent
DOC = FOLDER / "TheLastTrain.figcraft"
PALE = "#F0E8DD"
NIGHT = "#171C2B"
ASH = "#B7B7C9"
LILAC = "#C5B5DB"
commands = []

def command(operation, **params):
    commands.append({"command": operation, "params": params})

def rect(parent, name, x, y, w, h, fill, **style):
    command("node.create", type="rectangle", name=name, parent=parent, x=x, y=y, width=w, height=h,
            props={"fill": fill, **style})

def label(parent, value, x, y, width, size, color=PALE, family="Helvetica Neue"):
    command("text.create", text=value, x=x, y=y, parent=parent, width=width,
            props={"fontSize":size, "fontFamily":family, "fill":color})

def image(parent, path, x, y, width, height):
    command("image.place", path=str(ROOT / path), parent=parent, x=x, y=y, width=width, height=height, mode="fill")

def button(parent, caption, x, y, width, primary=False):
    rect(parent, caption, x, y, width, 43, "#D0BEE8" if primary else "#333952")
    label(parent, caption, x+16, y+10, width-30, 19, NIGHT if primary else PALE)

with subprocess.Popen(["figcraft-cli", "run", str(FOLDER / "frames.json"), "--out", str(DOC)], stdout=subprocess.PIPE, text=True) as process:
    boards = [json.loads(line)["result"]["id"] for line in process.stdout if line.startswith("{")]
    if process.wait() or len(boards) != 3:
        raise SystemExit("FigCraft could not create the three boards")
title, memory, decision = boards
image(title, "Docs/Screenshots/02-awakening.png", 0, 0, 1280, 720)
rect(title, "Quiet carriage scrim", 0, 0, 1280, 720, "#121626", opacity=0.26)
rect(title, "Last service card", 72, 127, 487, 465, NIGHT, opacity=0.97)
label(title, "00:00     /     THE LAST SERVICE", 105, 149, 406, 15, LILAC)
rect(title, "Printed service rule", 105, 186, 99, 1, LILAC)
label(title, "The Last Train", 102, 199, 450, 57, PALE, "Baskerville")
label(title, "Some things cannot wait.", 105, 284, 405, 24, ASH)
button(title, "Begin journey", 105, 351, 421, True)
button(title, "Sound  /  On", 105, 409, 194)
button(title, "Motion  /  Full", 314, 409, 212)
button(title, "Credits", 105, 462, 421)
label(title, "WASD / arrows   Move     E   Interact     Esc   Pause", 105, 530, 430, 16, ASH)

image(memory, "Docs/Screenshots/03-photograph.png", 0, 0, 1280, 720)
rect(memory, "Memory backdrop", 0, 0, 1280, 720, "#1D1825", opacity=0.40)
rect(memory, "Memory card", 620, 129, 574, 463, NIGHT)
rect(memory, "Printed service rule", 657, 166, 43, 2, LILAC)
label(memory, "PHOTOGRAPH", 657, 182, 360, 21, LILAC)
label(memory, "A crease runs through the photograph. I’m squinting. Mom’s still holding the bento bag.", 657, 230, 282, 29)
image(memory, "ArtSource/YunaCinematic/References/memory-photo.png", 967, 237, 185, 147)
label(memory, "You always got there first.", 657, 444, 500, 23, ASH)
button(memory, "Continue    E", 657, 511, 500, True)

image(decision, "Docs/Screenshots/04-sunrise.png", 0, 0, 1280, 720)
rect(decision, "Quiet decision scrim", 0, 0, 1280, 720, "#151621", opacity=0.42)
rect(decision, "Phone action", 477, 596, 326, 72, NIGHT)
button(decision, "Reach out     E", 492, 610, 296, True)

layers = FOLDER / "layers.json"
layers.write_text(json.dumps(commands, ensure_ascii=False, indent=2) + "\n")
subprocess.run(["figcraft-cli", "run", str(layers), "--in", str(DOC), "--out", str(DOC)], check=True)
for board, file in zip(boards, ("01-title.png", "02-memory.png", "03-reach-out.png")):
    subprocess.run(["figcraft-cli", "export", str(DOC), "--node", str(board), "-o", str(FOLDER / file)], check=True)
