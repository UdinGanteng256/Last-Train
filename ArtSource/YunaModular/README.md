# Yuna modular character

The unmodified user attachment is Yuna_Modular_FINAL.glb (SHA-256 9dee9be53e9ea0c97864f6e1d37982ff4624a3ce333af58d38a81986cebeb5da). It contains 11 mesh parts, five 4096 px maps, nine materials, no skin and no clips. The boots already had a map. The leg material was plain white.

## Rebuild

Run Blender 5.2.1 in a separate background process from the project root with each command in order. Building replaces the derived FBX, maps and working blend. The source GLB and motion FBX are read only.

```sh
blender -b --factory-startup --python-exit-code 1 -P ArtSource/YunaModular/build.py
blender -b --factory-startup --python-exit-code 1 -P ArtSource/YunaModular/measure.py
blender -b --factory-startup --python-exit-code 1 -P ArtSource/YunaModular/review.py
```

Use **The Last Train → Integrate release assets** to regenerate the scene after changing the character. Save custom scene edits separately before regenerating.

## Motion and material sources

Tripo Studio task 01a26b50-4af4-7718-b438-378d0d1831cb applied preset:biped:walk to the previous rigged Yuna (01a2665b-48d6-7df7-945e-0c804fa0040f). TripoWalk.fbx contains the returned animation. Blender maps the first cycle's limb directions and hip sway to the new T-pose skeleton, removes forward translation, adjusts the feet for heels, and repeats the first pose at the loop point. Idle and Inspect are authored locally. The animated PhoneGrip socket is under Right_Hand. The hand uses a fixed shape with no individual finger controls.

Portrait keeps the face map at 2048 px. Wardrobe packs hair, knit, skirt and boots into one padded 2048 px atlas. Hosiery uses a height-based band and woven shading with small color patches for hands, lining and jewelry. Each atlas occupies its own UV space. The generic QA tool combines these spaces in its overlap estimate. The stocking shares coordinates between legs deliberately.

## Geometry and checks

The export is one skinned mesh with three materials and 23,856 triangles. The parts contribute 876 for hands, 938 for legs, 6,437 for head and neck, 4,029 for hair, 4,390 for top, 3,546 for skirt, 442 for lining, 2,758 for boots and 440 for earrings.

[Default geometry check](qa_default.json) flags 31 close triangle pairs at 1 mm, concentrated at the skirt hem and waist, with smaller details on the face, sleeve, hair and boot. [10 micron check](qa_10micron.json) found no coincident pairs after adjusting a waist fold. The broader check remains open. Split seam vertices and thin double surfaces were kept to preserve the supplied silhouette. Both checks found zero unweighted vertices, zero vertices over four influences, and no degenerate faces or inconsistent winding. See [contact samples](contacts.json) and [round-trip renders](QA_Renders). Floor bounds measure vertical clearance only. They cannot establish horizontal foot sliding.
