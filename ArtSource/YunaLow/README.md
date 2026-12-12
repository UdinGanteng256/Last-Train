# Yuna low-poly source

The two user sheets guided one built-in GPT Image turnaround at 2172 × 724. It keeps all four orthographic views on the same horizontal baseline. Tripo received four separate, full-height crops. PartGuides contains separate visual crops for the head and bangs, ponytail, sweater, skirt and stockings, boots and hand. These crops are reference images. The Blender file has selection groups for the corresponding areas on the unified mesh.

## Tripo and Blender

- Studio Smart Mesh P2.0, four uploaded views, textured standard 2K, quad mode and 6,300 target faces. Generation task `01a26b7a-ed1a-7a00-a139-4c6bf87a04fb`, model `01a26b7b-c7a8-7545-b003-5071d2c466c0`. Blender preset FBX export `01a26b7c-1c60-7b0f-8cbe-24e5106b613c` is saved as `TripoCandidate.fbx`.
- The result contains 5,934 quads and 1,404 triangles as source polygons. Unity triangulates this to 13,272 triangles and imports 13,809 vertices, with one textured material. The previous hero used 23,856 triangles and three materials.
- The custom Generic rig uses the existing Tripo Walk as a motion donor. Blender authors the Idle and Inspect poses. Fingers and thumb are grouped controls for the phone grip, with a right-hand socket. The original mesh UVs remain in use. Blink compresses the iris area into a line and Relief lifts the mouth corners slightly. The eyelids and expression are simple morphs on the same renderer.
- The quad topology is mixed and partly generated around the joints. Raw geometry needed local weight tuning at the sleeves and ponytail. Long hair can intersect near the back during motion. The grip shows finger contact on the phone in the Editor pose probe. Individual finger articulation and changing grip per prop are outside this pass.
- Tripo lists 100 base credits for one P2.0 generation, with a separate texture charge that depends on tier. The Studio account's actual charge is unavailable through MCP. No repeat generation or additional rigging task was submitted. [Studio credit reference](https://www.tripo3d.ai/product-doc/studio/getting-started/pricing-credits)

## Rebuild

From the Unity project root, run Blender 5.2.1 in background mode with `-P ArtSource/YunaLow/build.py`. Follow with `-P ArtSource/YunaLow/review.py` for pose and morph renders. These scripts read the saved Tripo export and the previous walk donor. Use **The Last Train → Integrate release assets** to regenerate the Unity scene and controller after re-export.

Run `-P ArtSource/YunaLow/parts.py` after building to produce [the 4096 × 1728 turnaround](Review/Turnaround-4K.png) and [YunaParts.blend](YunaParts.blend). The Blender study splits one generated character into seven rest-pose pieces by majority vertex region. The head, ponytail, sweater, skirt, stockings, boots and hands share the original coordinates and UVs. Cuts have open edges and may need local cleanup for outfit swaps. The game uses the unified rigged mesh. See [the image prompt](References/Prompt.md) for the original simplification pass.
