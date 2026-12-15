# Yuna hair source

The [hair-only turnaround](YunaHair-Turnaround.png) uses the [original character sheet](../References/MC_Character_Sheet.png) for Yuna's silhouette and the [YunaLow turnaround](../YunaLow/References/Turnaround.png) for game proportions. The built-in ImageGen tool generated the hair reference. The brief called for a close platinum-silver scalp cap, six tapered fringe locks, two face-framing locks, a high rear tie, and four long, overlapping ponytail locks with open gaps between their tips. The front, right and back crops share the same scale and padding.

## Tripo Studio

- Smart Mesh Nexus v2 (`Nexus-v2.0-20260801`), multi-view, quad mode, 3,000 target faces, standard 2K texture and symmetry disabled.
- Source images [front](YunaHair-front.png), [right](YunaHair-right.png) and [back](YunaHair-back.png).
- Generation task `01a275b8-a0d3-754b-91d0-01c56c0fdbc6` succeeded and returned model `01a275b9-ccb6-7424-a6ef-231d985315db`.
- Blender FBX export task `01a275ba-5538-72b4-9907-e5d702a807b9`.

## Ponytail graft

[YunaTail.blend](YunaTail.blend) contains the rig, original crown and bangs, and the tail and tie from [YunaHair-Tripo.fbx](YunaHair-Tripo.fbx). The graft replaces 1,630 triangles with 2,994, for 14,636 triangles on one skinned mesh. The 2048² atlas has a padded silver-hair tile in the UV space freed by the previous tail. The reconstructed faces share a flat silver swatch within the tile. All retained UVs and all pixels outside that tile match the baseline.

The pre-graft Unity files are in [Backup](Backup). From the project root, create and verify a staged build with Blender before copying its FBX and PNG into `Assets/_Game/Art/YunaLow/`. Copy the staged `YunaTail.blend` into this directory for editing.

```sh
blender -b --python-exit-code 1 -P ArtSource/YunaHair/integrate_hair.py -- \
  --stage /tmp/yuna-tail
blender -b --python-exit-code 1 -P ArtSource/YunaHair/review_tail.py -- \
  --stage /tmp/yuna-tail \
  --baseline-fbx ArtSource/YunaHair/Backup/YunaLow.fbx \
  --review ArtSource/YunaHair/Review
```

[Verification](Review/Verification.json) records the FBX round trip and Blender deformation checks. Each of the 151 Idle, Walk and Inspect frames and the Blender recreation of the seated pose retained crown contact and cleared the character mesh below the head. Train backrest clearance still needs verification in Unity. The full-mesh audit still flags inherited winding and coplanar geometry in the retained asset.
