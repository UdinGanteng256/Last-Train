# Yuna Hero Fallback — Asset Handoff

## Summary
Local Blender-built stylized adult female character fallback for **Yuna** (~1.68 m figure; head crown 1.648 m, ponytail arc peak 1.703 m, boot soles at `Z = 0.000`), faithful to `ArtSource/References/MC_Character_Sheet.png` and `Docs/DEVELOPMENT_BRIEF.md`.

## Deliverables
- **Unity-ready FBX**: `Assets/_Game/Art/Hero/Yuna.fbx` (1.70 MB, embedded textures)
- **Editable source `.blend`**: `ArtSource/Hero/Yuna.blend` (textures packed)
- **Procedural build & texture scripts**:
  - `ArtSource/Hero/generate_yuna_textures.py`
  - `ArtSource/Hero/build_yuna.py`
  - `ArtSource/Hero/qa_render.py`
- **Source textures (`ArtSource/Hero/textures/`)**:
  - `T_Yuna_Body_BaseColor.png` (2048×2048) — pale skin, lavender eyes, brows, nose/lip, sheer thigh-high stockings + top elastic band
  - `T_Yuna_Outfit_BaseColor.png` (2048×2048) — ribbed lavender turtleneck (`#7F8AB8`), dark high-waist skirt (`#202330`), glossy black heeled boots (`#14161F`), silver buckles/earrings, purple gem
  - `T_Yuna_Outfit_Roughness.png` (1024×1024)
  - `T_Yuna_Outfit_Metallic.png` (1024×1024)
  - `T_Yuna_Hair_BaseColor.png` (1024×1024) — platinum silver-white hair strands (`#E6E6EE` / `#CBCBD9`)
- **Visual QA renders**: `ArtSource/Hero/qa_renders/01_front.png` .. `08_inspect_frame25.png`

## Technical & Unity Import Notes
- **Coordinate & Scale Contract**:
  - Modeled in Blender meters (`1 unit = 1 m`), facing `-Y` (`+Z` up), ground contact at `Z = 0.000`.
  - Exported with Unity FBX settings (`apply_scale_options="FBX_SCALE_ALL"`, `axis_forward="-Z"`, `axis_up="Y"`, `bake_space_transform=False`, `use_triangles=True`, `use_tspace=True`, `add_leaf_bones=False`, `embed_textures=True`).
  - Re-import verified: root scale `(1, 1, 1)`, rotation `(0, 0, 0)`, bounds `min = [-0.3398, -0.185, 0.0]`, `max = [0.3398, 0.215, 1.7035]`.
  - In Unity Model Importer: enable **Bake Axis Conversion** if needed so the skeletal root faces Unity `+Z`, or leave default Humanoid import and verify `Scale Factor = 1`, `Convert Units = On`.
- **Geometry & Materials**:
  - Single skinned mesh `Yuna_Mesh`: **4,508 vertices**, **8,784 triangles** (well within `CHR_001` 15–25k budget), 0 n-gons, 0 non-manifold edges, 0 degenerate faces, 0 unweighted vertices, max 4 bone influences/vertex.
  - **3 named material slots**: `M_Yuna_Body`, `M_Yuna_Outfit`, `M_Yuna_Hair` with textures embedded in `Yuna.fbx` (use Unity **Extract Textures / Extract Materials** or URP Lit remapping if custom shader/toon shading is desired).
- **Rig & Animation Clips (`Yuna_Rig`, 25 bones)**:
  - Humanoid-ready hierarchy: `Root` -> `Hips` -> `Spine` -> `Chest` -> `Neck` -> `Head`, symmetric `.L`/`.R` `Shoulder`, `UpperArm`, `LowerArm`, `Hand`, `UpperLeg`, `LowerLeg`, `Foot`, `Toe`, plus `Ponytail_01`..`Ponytail_03`.
  - 3 embedded in-place actions:
    - `Yuna_Idle` (frames 1–61 @ 30 fps)
    - `Yuna_Walk` (frames 1–33 @ 30 fps)
    - `Yuna_Inspect` (frames 1–49 @ 30 fps)
  - Note: in Unity Animation Rig tab, set `Avatar Definition = Create From This Model`, `Animation Type = Humanoid`, and mark `Yuna_Idle` and `Yuna_Walk` as `Loop Time`.

## QA Gate Summary
- `qa_check.py --objects Yuna_Mesh --profile game`: **PASS** (`errors: []`, `tris: 8784`, `uv_zero_area_faces: 0`, `ground_z: 0.0`, `zfighting: []`, `floating: []`).
- Accepted non-blocking warnings from `qa_check.py`:
  - `uv_overlap_pct: 99.29%` (expected: symmetric/shared parametric UV regions across legs, hair locks, and clothing parts).
  - `back_to_back: 26 pairs` / `enclosed: 1 island` (expected: under-skirt pelvis cap inside skirt waist and overlapping boot/sleeve cuff joints).
  - `duplicate_verts: 1` (single skirt slit apex seam vertex).
- Visual QA (`qa_renders/01_front.png`..`08_inspect_frame25.png`): verified recognizable platinum high ponytail, straight bangs, lavender eyes, left-ear cuff + studs + purple teardrop dangle, ribbed lavender turtleneck, high-waist dark skirt with right-side (`-X`) high slit, dark thigh-high stockings, and glossy black heeled ankle boots with silver buckles.
