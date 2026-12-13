# Shinigami low-poly source

Status: generated with Tripo Studio, exported as a Blender-preset FBX, and inspected/rendered with Blender 5.2.1.

## Deliverables

- `TripoCandidate.fbx` — final Blender-preset FBX, with the 2048 × 2048 color atlas embedded.
- `References/Turnaround.png` — 4192 × 1024 horizontal turnaround in front, right, back, left order.
- `References/front.png`, `right.png`, `back.png`, `left.png` — 1024 × 1024 orthographic renders from the final FBX.
- `mesh-stats.json` — Blender polygon, triangle, vertex, texture, and bounding-box measurements.
- `review_candidate.py` — imports the FBX, records the measurements, and renders the four views.
- `compose_turnaround.py` — composes the four renders into `Turnaround.png`.

The supplied `References/Prompt.md` remains the planned 2D turnaround prompt. Tripo's multiview image operation accepts an uploaded image but no text prompt, so that prompt was not sent to Tripo. The final turnaround images are rendered from the completed 3D FBX.

## Tripo workflow and IDs

1. Uploaded the supplied close-up reference to Tripo and ran `generate_multiview_images`.
   - Image task: `01a26e14-1bed-794c-a85c-49da33c033ea`
   - Output image IDs: front `01a26e14-6c0e-7c8a-a6d8-8ed9f9884588`, left `01a26e14-6c0f-71c6-b74a-1dab6153707c`, back `01a26e14-6c0f-74a9-bf33-c6bc369ba647`, right `01a26e14-6c0f-7749-ad8e-cdfc258494ea`
   - Those images stayed close-up and introduced obstructing/military-style equipment, so they were not used as the model inputs.
2. Generated a complete character with `text_to_model`, Smart Mesh P2.0 (`Nexus-v2.0-20260801`), quad mode, symmetry enabled, a 6,300-face target, and standard texture quality (2K).
   - Generation task: `01a26e15-c734-7131-9535-7ea05ff6cbe3`
   - Model: `01a26e16-897a-7c17-8347-758a9c0e9da0`
3. Applied a separate standard 2K texture pass using the supplied close-up as the style reference and a specific charcoal, ochre, ash porcelain, black socket, gold pupil, and ivory teeth palette.
   - Texture task: `01a26e1a-9038-792c-9676-b3def82f8588`
   - Textured model: `01a26e1a-ff4b-73c4-8add-7e906d756200`
4. Exported that textured model as `TripoCandidate.fbx` using the Blender preset, embedded texture packaging, and 2048 texture size.
   - Final export task: `01a26e1b-3ad8-7631-a375-8c00712cfeac`
   - Export: `01a26e1b-4932-7880-a221-0ef6419ff9c9`
5. Blender 5.2.1 imported the final FBX and rendered the references. A preliminary export (`01a26e17-5aa7-7c31-ada0-661ce6fe2e55`, export `01a26e17-69e0-788c-b3c7-1d0c77779bfe`) was replaced after its first render showed a pale palette.

### Exact model prompt

```text
Full-body stylized low-poly 3D game character, a tall, gaunt Shinigami phantom standing upright in a relaxed A-pose, arms angled slightly down and outward, palms forward, long bony hands with five clearly separated skeletal fingers and sharp simple claws. Narrow elongated body, full silhouette visible from hood crown to boots. A cracked pale-ash porcelain skull mask with a sharp vertical black fissure splitting the forehead and nose bridge, huge deep pitch-black hollow eye sockets with tiny pale-gold glowing pupils, and a wide eerie dark grin filled with narrow vertical ivory teeth. A deep hood frames the mask. Wear a long dark charcoal and weathered ochre shroud-coat with broad matte angular folds and a ragged jagged hem, simple layered panels, no armor, backpack, straps, equipment, weapons, or props. Keep the face and both hands unobstructed. Preserve a readable head, neck, shoulders, torso, long sleeves, hands, coat, two legs and feet under the hem. Stylized Japanese train-horror character, eerie and unsettling, muted charcoal, ash and ochre palette, clean low-poly planes, simplified geometry-friendly details, matte cel-shaded diffuse materials, restrained surface texture, neutral studio lighting. One character only, centered, upright, symmetrical neutral stance, suitable for a game mesh and orthographic turnaround.
```

## Blender measurements

Verified from the final FBX with `/Applications/Blender.app/Contents/MacOS/Blender -b --python ArtSource/ShinigamiLow/review_candidate.py`:

- Mesh objects: 1
- Vertices: 6,809
- Source polygons: 7,538 (the 6,300 target is approximate; Tripo returned about 20% more)
- Triangulated triangles: 13,252 (under the 15,000 triangle ceiling)
- Polygon types: 5,714 quads and 1,824 triangles; no n-gons (quad mode yields mixed topology)
- Packed color texture: 2048 × 2048
- Bounding box in Blender units: min `(-0.181885, -0.333740, 0.000000)`, max `(0.181885, 0.333740, 0.999512)`; dimensions `(0.363770, 0.667480, 0.999512)`

The generated mesh keeps the full hooded silhouette, porcelain mask, glowing pupils, tattered coat, and clawed hands. The mask grin is smaller than the close-up reference, and Tripo added a few small strap-like details despite the prompt. The final palette is dark charcoal with ochre panels, though the ochre is prominent.

## Credit estimate

Tripo's published Studio pricing lists Smart Mesh P2.0 at 100 credits per generation. Texturing is a separate tier-based charge; the 2K standard tier's exact charge and the initial multiview image-generation charge were not returned by MCP. The task responses did not report actual credits or remaining balance, so the total charge is unknown. See [Tripo Studio pricing and credits](https://www.tripo3d.ai/product-doc/studio/getting-started/pricing-credits) and [Tripo texture and PBR guidance](https://www.tripo3d.ai/product-doc/studio/module-post-processing/texture-pbr).
