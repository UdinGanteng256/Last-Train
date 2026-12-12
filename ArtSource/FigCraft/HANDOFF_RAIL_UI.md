# The Last Train — RailUI Handoff Guide (FigCraft -> Unity uGUI)

Authored with `figcraft-cli` from `ArtSource/FigCraft/build_rail_ui.py` into editable `ArtSource/FigCraft/RailUI.figcraft`.
All sprites in `Assets/_Game/Art/RailUI/` are **alpha RGBA PNGs exported at `@2x`** with **no baked live text**; vector sources live in `ArtSource/FigCraft/svg/`.

## Unity TextureImporter Settings (All `Assets/_Game/Art/RailUI/*.png`)

- `Texture Type`: `Sprite (2D and UI)`
- `Sprite Mode`: `Single`
- `Pixels Per Unit`: `100` (with CanvasScaler `1280×720`, `ScaleWithScreenSize`, `Expand`)
- `Filter Mode`: `Bilinear`
- `Compression`: `None` or `HighQuality` (RGBA32 / BC7 recommended so subtle dark midnight gradients & hairlines stay crisp without banding)
- `Sprite Mesh Type`: `Full Rect` (required for clean `Image.Type.Sliced` 9-slicing)
- `Sprite Border` (`L, B, R, T` in `@2x` sprite pixels — set on `TextureImporter.spriteBorder`): see table below.

## Asset & Mapping Specification

| Sprite Path (`Assets/_Game/Art/RailUI/`) | `@2x` px Size | Logical `@1x` Size (Pad) | `spriteBorder` `(L, B, R, T)` @2x | `Image.Type` | Unity `TrainUI.cs` Targets & Placement |
|---|---:|---|---:|---|---|
| `prompt-plate.png` | `1200 × 128` | `600 × 64` (`6px` shadow pad; body `588 × 52`) | `108, 32, 108, 32` | `Sliced` | Ride HUD `promptText` backing (`340, 616, 600, 64`), `Walk hint` (`480, 654, 320, 48`), `Phone action` (`466, 594, 348, 72`), `Subtitle scrim` (`272, 575, 736, 76`). Note: `promptText` in `TrainUI.cs` currently has no background `Image` — add `prompt-plate` behind `promptText` and toggle visibility when `string.IsNullOrEmpty(promptText.text)` (or hide when empty). |
| `memory-plate.png` | `1180 × 958` | `590 × 479` (`8px` shadow pad; body `574 × 463`) | `340, 120, 340, 224` | `Simple` (exact 1:1) or `Sliced` | `Memory card` (`620, 129, 574, 463`). Use as a stretched child background with `offsetMin = (-8, -8)`, `offsetMax = (8, 8)` (or expand panel to `612, 121, 590, 479` and offset children `+8, +8`) so the header stub perforation sits cleanly at `y=92` between `memoryLabel` (`y=48..83`) and `memoryText` (`y=101`) with zero overlap on `memoryPhoto` (`x=347..532`). |
| `chapter-plate.png` | `536 × 104` | `268 × 52` (`6px` shadow pad; body `256 × 40`) | `48, 28, 168, 28` | `Sliced` | `Chapter tab` (top-left anchored, recommended `268 × 52` at `(27, -23)` with `chapterText` at `x=20, w=206` so `02 / FAMILIARITY` and `04 / ACCEPTANCE` stay clear of the right perforated stub & punched hole). |
| `card-plate.png` | `1024 × 1024` | `512 × 512` (`8px` shadow pad; body `496 × 496`) | `112, 112, 112, 112` | `Sliced` | Shared ticket card backing for `Last service` (`487 × 465`), `Pause card` (`464 × 406`), `Credits card` (`596 × 420`), `End card` (`718 × 420`). Apply `8px` pad expansion (`offsetMin=(-8,-8), offsetMax=(8,8)` on child plate or `+16` on panel width/height) so text margins align cleanly. |
| `button-plate.png` | `560 × 104` | `280 × 52` (`4px` shadow pad; body `272 × 44`) | `56, 28, 56, 28` | `Sliced` | Universal white-tintable base compatible with existing `Button.colors` (`ColorTint` mode) for all primary & secondary buttons (`4px` pad expansion around `43px` button height -> `51px` total visual height). |
| `button-primary-normal.png` | `560 × 104` | `280 × 52` (`4px` pad) | `56, 28, 56, 28` | `Sliced` | Optional `SpriteSwap` primary normal state (Lavender `#D8C8EE->#C4B0DF`, pair with `#151A2B` dark ink text). |
| `button-primary-selected.png` | `560 × 104` | `280 × 52` (`4px` pad) | `56, 28, 56, 28` | `Sliced` | Optional `SpriteSwap` primary selected/highlighted state (Warm Ivory `#F6ECD3->#EAD8B0` + `#EAC49B` rim, pair with `#151A2B` dark ink text). |
| `button-secondary-normal.png` | `560 × 104` | `280 × 52` (`4px` pad) | `56, 28, 56, 28` | `Sliced` | Optional `SpriteSwap` secondary normal state (Midnight Slate `#2A314A->#343B57`, pair with `#EEF0FA` ink text). |
| `button-secondary-selected.png` | `560 × 104` | `280 × 52` (`4px` pad) | `56, 28, 56, 28` | `Sliced` | Optional `SpriteSwap` secondary selected/highlighted state (Elevated Lavender-Slate `#444E72->#525D86` + `#D0BEE8` focus border, pair with `#EEF0FA` ink text). |
| `divider-rule.png` | `240 × 24` | `120 × 12` | `24, 0, 64, 0` | `Simple` or `Sliced` | Replaces flat 1px `Lavender rule` in `Main menu` (`x=104, y=179, w=120, h=12`) and `Memory card` (`x=36, y=34, w=96, h=10`). |

## Previews & Source Files

- Editable FigCraft source: `ArtSource/FigCraft/RailUI.figcraft`
- Generator script: `ArtSource/FigCraft/build_rail_ui.py`
- SVG exports: `ArtSource/FigCraft/svg/*.svg`
- Composited previews:
  - `ArtSource/FigCraft/previews/preview-01-menu.png`
  - `ArtSource/FigCraft/previews/preview-02-hud-prompt.png`
  - `ArtSource/FigCraft/previews/preview-03-memory.png`
  - `ArtSource/FigCraft/previews/preview-04-states.png`
