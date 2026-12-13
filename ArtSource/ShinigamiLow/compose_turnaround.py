from pathlib import Path

from PIL import Image


REFERENCES = Path(__file__).resolve().parent / "References"
views = [
    Image.open(REFERENCES / f"{name}.png").convert("RGB")
    for name in ("front", "right", "back", "left")
]
width, height = views[0].size
if any(view.size != (width, height) for view in views):
    raise ValueError("All four views must use the same dimensions")

gutter = 32
background = views[0].getpixel((0, 0))
turnaround = Image.new("RGB", (4 * width + 3 * gutter, height), background)
for index, view in enumerate(views):
    turnaround.paste(view, (index * (width + gutter), 0))

turnaround.save(REFERENCES / "Turnaround.png", optimize=True)
print(f"Saved Turnaround.png: {turnaround.width}x{turnaround.height}")
