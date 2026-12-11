# THE LAST TRAIN
## Agentic AI — One-Shot Game Development Brief

**Version:** 1.0 | **Status:** Ready for prototype | **Working title:** The Last Train

> Build a complete, memorable, lightweight 3D anime narrative game for the desktop browser. Use agentic workflows to accelerate production, but prioritize a finished playable experience over generating assets or building tooling for its own sake.

## 1. Project mandate

This is a small solo free-time project and an experiment in AI-assisted game production. The agent acts as a practical game developer, art integrator, and QA operator. Deliver a playable beginning-to-ending game, not only a design document, screenshots, or an editor scene.

| Specification | Target |
|---|---|
| Genre | Atmospheric mystery / emotional narrative adventure |
| Perspective | Third-person, semi-fixed cinematic camera |
| Engine | Unity 6 URP (use compatible installed version; do not upgrade unnecessarily) |
| Platform | Desktop WebGL / Unity Web, itch.io-ready |
| Session length | 5–8 minutes, maximum ~10 minutes |
| Playable characters | One adult female MC |
| Environment | One modular train carriage, reused across all phases |
| Mechanics | Walk, inspect, progress through door |
| Ending | One definitive emotional ending |
| Production | 1–3 focused sessions as an aspiration, not a guaranteed schedule |

**Design pillars:** Character-driven visuals; atmospheric storytelling; meaningful interaction; minimal scope; low browser overhead.

**Non-goals:** Combat, NPC AI, inventory, open world, multiple endings, dialogue trees, save system, online services, procedural world generation, custom editor framework, runtime AI, elaborate cloth simulation, and mobile-specific UI. No dependency on AI services at gameplay runtime.

## 2. Story and emotional direction

The MC awakens alone on a late-night train. The clock is stuck at 00:00. Each time she walks through the end door, she finds herself in the same carriage, with a new object that recalls a journey she never took with her mother. The train is a symbolic journey through grief; it is not necessary to explain whether it is a dream or a supernatural event.

She had kept postponing a trip home. Her mother's last message never received a reply. The final memory is not a demand for guilt; it gives her permission to live and move forward. End on a quiet sunrise, not a jump scare or a large exposition dump.

Working character name: **Yuna** (provisional; do not alter the supplied character design). All dialogue below is provisional, editable data. Default in-game language: English, with no localization system required for v1.

| Phase | Player action | Visual / audio change | Story beat |
|---|---|---|---|
| 01 — Awakening | Walk to a ticket on a seat, inspect, proceed through door | Cold blue carriage, low train hum | Ticket: a journey home, date faded. MC: “I was supposed to go home.” |
| 02 — Familiarity | Inspect a photo on the opposite seat, open door | Warmer highlights, faint memory-like ambience | Photo of mother and daughter represented as a small, stylized image. MC: “I kept saying there would be another time.” |
| 03 — Denial | Locate and inspect a phone at the far end, read saved message, then walk to exit | Reduced exterior lights, quiet train, brief lighting fade; no jump scare | Message: “You don't have to rush. Just take care of yourself. Come home whenever you can.” MC: “I wish I had answered.” |
| 04 — Acceptance | Walk to final door and interact | Sunrise, silence resolves into gentle piano, camera moves to a side profile | MC: “I'll keep going, Mom.” Door opens toward warm light, fade out, title and credits. |

Target total narrative text: under 200 words. Let the player advance text at their own pace. All essential information must be readable without audio. No need to generate a second 3D character; the mother only appears as a photograph or implied presence. The ending should not be extended into a sequel hook.

## 3. Gameplay and presentation

### Controls and loop

- WASD / arrows: move; E: inspect or use a nearby door; Esc: pause or dismiss an overlay; mouse optional for UI.
- No sprint or jump in v1. Camera follows the MC with gentle damping and a fixed or semi-fixed orientation. Avoid tight free-orbit cameras, wall clipping, and abrupt shake.
- Show an interaction prompt only near the current target. Use a consistent outline, small icon, or highlight, not a large permanent HUD.
- Inspect object → show short memory overlay → dismiss or continue → unlock exit → fade briefly → reset player at carriage entrance → apply next phase state.
- One required memory per phase for phases 1–3. Phase 4 only needs final door interaction. Make required items clearly discoverable; no hidden puzzle or arbitrary timer.
- Lock player movement while memory overlays or transitions are active. Prevent repeated triggering, overlapping panels, or skipped phases. Esc must close the topmost panel first.
- At the ending, show title, credits and Replay / Main Menu. Restart must reset phase, audio, lighting, interaction and player state.

### Scene and code scope

Use a single gameplay scene plus a main menu scene (or a simple menu overlay if faster). Suggested components: `PlayerMotor`, `CinematicCamera`, `Interactable`, `InteractionController`, `MemorySequence`, `DoorController`, `AudioDirector`, and `GameUI`. Combine components if the implementation is simpler; names are not mandatory. Store four phase configurations in serialized data or a small ScriptableObject list. Do not build a general-purpose quest or event framework. Use editor scripting for repetitive authoring, not to construct all visual assets/UI at runtime. Use prefabs and serialized scene assets so changes are inspectable in Unity.

## 4. Art direction and character requirements

### Main character: supplied design is authoritative

Reference: `references/MC_Character_Sheet.png` (included in starter bundle). If using only this Markdown brief, attach the original character sheet separately. The source sheet identifies a female character, mature/modern styling, approximate height 168 cm; age is unspecified in the sheet. For this project, portray her as an adult. Preserve the source design rather than inventing a new outfit.

- Platinum/silver-white hair, straight bangs, long high ponytail, loose face-framing strands.
- Lavender eyes, restrained expression, pale skin, refined anime facial proportions.
- Muted lavender ribbed long-sleeve turtleneck, dark high-waist skirt with side slit, dark thigh-high stockings and black heeled ankle boots with buckles.
- Silver ear cuff, stud earrings and small purple teardrop dangle. Simplify tiny details if necessary without changing overall silhouette.
- Target 1.68 m character scale. Stylized anime face and clean color blocks take priority over photorealistic surface detail.
- Preserve apparent proportions and silhouette across front/side/back views. Avoid baked perspective, baked dramatic lighting, duplicate limbs, fused fingers, distorted face and hair intersecting the torso.

Create neutral A-pose front / side / back reference views as separate images with identical proportions, orthographic framing, flat lighting, blank neutral backgrounds, no labels, no accessories sheet within the frame. Use an optional isolated hair/accessory reference only when required. Do not send the entire multi-panel character sheet as a single image-to-3D input. Use multiview generation if supported by the configured Tripo interface.

### Visual identity

Color palette: midnight `#171B29`, steel `#343C55`, lavender `#7F8AB8`, warm memory `#E6E0D8`, sunrise `#EAC49B`. Character source palette takes precedence over environment palette. Use anime-inspired lighting, soft shadows, restrained highlights, subtle material gradients, clean silhouettes. Environment should look intentional, not photorealistic or asset-pack inconsistent.

One carriage, approximate 12–16 m long and 2.7–3 m wide, with doors at both ends, seat banks, simple poles and handles, ceiling lamps, windows and a clock. Dimensions are fictional production guides, not engineering specifications. Fake motion using a scrolling exterior backdrop or emissive strip animation; do not simulate the train's travel, build a city or duplicate carriages. Use one mesh/material set where practical and repeat modules. Camera framing should show the MC's design, including a side or 3/4 view at inspect moments.

## 5. Agent tool routing

Use available configured tools, not speculative commands. First inspect actual installed tool versions, MCP resources, authentication status, Unity/Blender executables and available build support. Never claim a generation or test happened without evidence. Do not expose API keys in files or logs; use environment variables/secret storage. No automatic purchase, plan upgrade, or extra credit spend beyond the user's authorized budget. If no paid generation budget is known, use preview/placeholder work and report the amount needed before consuming credits.

| Tool | Use | Avoid |
|---|---|---|
| Nano Banana 3 | Reference extraction/re-rendering, consistent turnaround, concept frames | Repeated variants without a specific defect |
| GPT Image 2 | 2D props, photo, UI icon/texture assets, optional concept refinement | Generating a screenshot of a UI in place of usable UI elements |
| Tripo AI (MCP / CLI / API) | Hero character; complex organic or sculpted props if justified; retopology/rig if available | Entire train carriage as one uncontrolled mesh; boxes, poles, windows, seats by default |
| Sculta (MCP / CLI) | Deterministic hard-surface shapes, seat shells, poles, handles, door frames, simple clock/phone shells | Organic skinning, facial sculpting or assuming mesh UVs are production-ready |
| Blender (Python/CLI or available bridge) | Modular environment, UVs, cleanup, material setup, rigging, weight painting, animation and FBX export | Over-detailed unseen geometry or manual rework of acceptable output |
| Unity | Prefab creation, gameplay, cinematics, audio, quality settings, build/test | Runtime API calls to external AI, custom infrastructure unrelated to shipping |

### Asset routing decision rule

1. If a simple primitive/extrude/bevel/repeated module can produce the asset, use Sculta or Blender. If Sculta is unavailable, use Blender directly; do not block on installing it.
2. If organic complexity, irregular shape or detailed sculpting makes manual creation costly, use Tripo. No requirement to use Tripo on environment geometry if none qualifies. Example optional complex prop: soft fabric bag, only if needed for visual composition.
3. If an asset is flat (photo, ticket, decal, UI icon), generate/create a 2D image and map onto a simple plane or UI image; text should remain actual Unity text for legibility.
4. Before regenerating a usable asset, fix scale, materials, pivot, topology or UVs locally. Default maximum one initial + one targeted retry per paid asset, within approved credits. If still unusable, use local cleanup, an authorized fallback or placeholder; document the issue.

## 6. Asset register and budgets

P0 = mandatory; P1 = only after working browser build; P2 = omit by default. Count triangles after optimization, not source mesh. These budgets are initial targets, not validated performance guarantees.

| ID | Asset | Tool / technique | Priority | Target |
|---|---|---|---|---|
| CHR_001 | Hero mesh, textures, humanoid rig | Image references → Tripo → Blender | P0 | 15–25k tris total; 1–3 material slots; 2K max main maps |
| CHR_002 | Idle, walk, inspect | Existing licensed clips / Blender / Tripo if suitable | P0 | 3 clips, in-place locomotion |
| CHR_003 | Ponytail and earring motion | Blender rig + simple Unity motion | P1 | 3–5 hair bones, optional earring bones; no physics cloth |
| ENV_001 | Carriage floor, walls, ceiling, windows | Blender / Sculta modular meshes | P0 | 5–10 reusable modules |
| ENV_002 | Seats, poles, handles, door/frame | Sculta / Blender | P0 | Shared mesh instances, ~200–1,500 tris per piece |
| ENV_003 | Lights, clock, signs | Blender + UI text / decals | P0 | Simple primitives, emissive accents |
| ENV_004 | Exterior moving backdrop | 2D image or procedural strip | P0 | 1–2 low-res textures, no real city |
| PROP_001 | Ticket, photo, phone | 2D image + plane / Blender phone shell | P0 | 256–512px textures where feasible |
| PROP_002 | Fabric bag / complex decoration | Tripo if really required | P2 | ≤2k tris after cleanup |
| UI_001 | Title, prompts, pause, memory, credits | Unity Canvas + imported image assets | P0 | Minimal; one font family, reusable panels |
| SFX_001 | Train ambience, door, footsteps, UI | Licensed assets / authorized audio tools | P0 | Compressed, short loops |
| MUS_001 | Quiet ambient / piano motif | Original or licensed music | P0 | One loop or short ending cue |

No copyrighted music, ripped game models or unlicensed external assets. Record source, license/usage rights, and tool metadata for each external/generated asset. AI image tools are for visuals; do not assume they provide audio or rigging. Avoid placeholder visuals/audio in the final release unless explicitly documented and accepted.

## 7. Hero character pipeline — highest-risk stage

1. Inspect supplied reference and generate clean consistent views. Save original and derived refs separately. Compare hairstyle, face, clothing, side slit, color and proportion before submitting.
2. Generate Tripo model; keep job ID, chosen settings, preview, credit cost and original GLB/FBX. Poll with a bounded timeout; failed tasks must not trigger unlimited retries. Cache by input/settings to prevent duplicate submissions.
3. Import into Blender. Inspect front/back/side render, wireframe, UVs, material IDs, normals, disconnected geometry, texture bleeding and scale. Separate ponytail/accessories if useful. Do not blindly decimate face, hands, shoulders or skirt.
4. Retopologize or decimate selectively; preserve facial silhouette and clothing. Bake clean textures if necessary; do not bake scene shadows into the character base color. Use limited materials and alpha clip/opaque materials where visually acceptable.
5. Rig with Tripo auto-rig if available and suitable, otherwise Blender humanoid rig. Verify deformation at shoulder/elbow/hip/knee, fingers if visible, skirt hem, boots and ponytail. Correct skin weights. If skirt clips during walking, adjust walk stride and weighting before considering cloth physics.
6. Export Unity-ready FBX + textures. Keep editable `.blend` and raw generation outside runtime Assets. Verify Unity humanoid Avatar mapping, clips and ground contact. Check idle, walk and inspect in the actual gameplay camera and on WebGL. Auto-rig success alone is not acceptance.
7. Hero quality gate: recognizable source design; no obvious broken topology/shading or major clothing intersections at normal camera distance; animation and silhouette consistent. Use a temporary rigged placeholder to keep gameplay development moving if generation is blocked; label it clearly.

## 8. Environment, cinematics and UI pipeline

Block out carriage with primitives first; walk end-to-end and verify camera. Build modules using Sculta/Blender; export with consistent units, applied transforms, predictable pivots and clean normals. Reuse geometry and materials for repeated seats and lights. Use simple box colliders rather than detailed mesh colliders for architecture. Avoid complete AI-generated carriage meshes because modular dimensions, walkability, UVs and collider control matter more than raw detail.

Create four lighting states using color/intensity, emissive materials, exterior backdrop and active prop toggles. Keep a neutral baked/static lighting base where supported; use lightweight runtime accents for changing mood. Avoid reliance on rebaking lighting at runtime. Fade via Canvas overlay to hide repositioning. For the ending, use a short 5–10 second in-engine camera animation or interpolation. No pre-rendered video required.

UI: quiet lavender/white typography, restrained dark translucent panels, small key prompts, readable contrast and a single accent. Use Unity TextMeshPro or installed equivalent. Build actual reusable Canvas/prefab layouts; import image assets for decorative elements. No AI-generated lettering embedded in textures for essential dialogue. Main menu: Play, audio toggle, Credits; pause: Resume, audio toggle, Restart, Main Menu. No browser Quit button. Provide visible keyboard instructions and a click-to-start flow for audio restrictions.

## 9. Production milestones and autonomy rules

| Milestone | Deliverable | Gate to next phase |
|---|---|---|
| M0 — Preflight | Confirm project path, tool access, installed Web support, credits, reference, Git state; write plan and asset manifest | Tool gaps and budget known or placeholder fallback selected |
| M1 — Graybox | One carriage, placeholder MC, interaction, four phase states, ending, replay, first browser build | Full loop playable with placeholder assets in browser |
| M2 — Asset production | Hero pipeline and modular carriage, generated 2D assets | Hero import/rig and environment camera/scale verified |
| M3 — Integration | Final prefabs, animation, lighting, sound, UI, narrative | All phases and ending work with final assets |
| M4 — Polish and release | Profile, optimize, browser QA, clean build and report | Acceptance tests pass or remaining failures explicitly listed |

Parallelize independent tasks after preflight (hero reference/model, environment modules, and gameplay graybox); one owner per file/scene. Never let multiple agents simultaneously edit the same Unity scene or prefab. Use existing project conventions and keep changes scoped. Do not modify unrelated projects or overwrite user work. Make local Git checkpoints if repository permits; no push or publish unless explicitly requested. Do not create a new orchestration platform to run this game project.

Keep an append-only work log with milestone, tool, asset/job ID, input/output path, cost if known, actual outcome, failure reason and next action. Track elapsed effort only if measured. Store generation prompts and selected outputs for reproducibility. On recoverable failure use fallback; stop for secrets, unauthorized paid calls, destructive operations or truly blocked build setup. If a visual issue is not blocking P0, log it and finish the playable loop first.

## 10. WebGL / Unity Web optimization

| Metric | Initial target |
|---|---|
| Total compressed initial download | ≤60 MB; stretch ≤35 MB; investigate if >60 MB |
| Framerate | ≥30 FPS at 1280×720 on a named reference desktop; 60 FPS stretch |
| Visible scene triangles | ≤100k typical, excluding transient editor/debug assets |
| Draw calls | Aim ≤100 typical; measure and adjust |
| Hero textures | 2K max, smaller supporting maps |
| Environment textures | 512–1024 typical, shared atlases |
| Lighting | Mostly baked/static or unlit; at most one primary realtime shadow light |
| Rendering | URP lightweight quality, no expensive SSAO/SSR/volumetrics or full-screen heavy effects |
| Audio | Mono where suitable, compressed clips, avoid uncompressed long tracks |

Use compatible Web texture compression (test desktop targets; DXT/BC or supported configured format), mipmaps for 3D textures, sensible shadow resolution/distance, shared materials, batching where beneficial, compressed animations and managed stripping at a tested level. Avoid heavy transparent hair layers and excessive shader variants. Do not include raw source files in Unity runtime Assets or build resources. Test release build with correct compression/server headers; if hosting cannot supply headers, test Unity's supported decompression fallback and its cost. Serve over HTTP(S), not `file://`. No runtime external AI or asset downloads required to finish the game. A local development build is useful for debugging, but benchmark a release build.

Desktop browser target first: Chrome/Edge and Safari if available (record exact versions/platforms). Test 16:9 layout and smaller window. Mobile is not an acceptance requirement. Performance is not “passed” unless actually measured. Record browser, machine, resolution, compressed network transfer and observed FPS (warm gameplay); distinguish total archive size from initial transfer. Test audio starts after user interaction, no missing shaders, no console errors blocking gameplay.

## 11. Acceptance checklist (definition of done)

- [ ] Main menu launches gameplay and audio toggle works.
- [ ] Player can move; camera does not visibly clip into walls or jitter.
- [ ] All three memories can be inspected, read, dismissed; no memory can be accidentally skipped or repeatedly advance the phase.
- [ ] Doors remain locked until required memory; correct visual/audio state after each transition.
- [ ] Final door triggers ending and credits exactly once.
- [ ] Replay/restart restores initial state, including props, camera and audio.
- [ ] MC remains recognizable and rig/animation is usable from intended camera angles.
- [ ] UI text is legible at supported window sizes; mouse is not required for core loop.
- [ ] No missing references, pink materials, or blocking errors in tested release build.
- [ ] Browser build served and played from menu to ending at least once; platform/browser/version recorded.
- [ ] Report measured size, FPS, known issues and failed/not-run tests honestly.
- [ ] Build and source are organized, generated asset provenance/credits and licenses are documented.

## 12. Suggested folder structure and deliverables

```text
TheLastTrain/                    # project repository root
  Assets/_Game/
    Art/Characters/
    Art/Environment/
    Art/Textures/
    Audio/
    Animations/
    Materials/
    Prefabs/
    Scenes/
    Scripts/
    UI/
  ProjectSettings/
  Packages/
  ArtSource/                    # outside Unity Assets; .blend, raw models, refs
  Docs/
    DEVELOPMENT_BRIEF.md
    ASSET_MANIFEST.md
    AGENT_WORKLOG.md
    QA_REPORT.md
  Builds/WebGL/                 # release output, index.html at root
```

Use existing folder structure instead if a project already exists. Ignore generated caches and unnecessary raw/build binaries in Git as appropriate; do not delete original files without authorization. Final handoff: Unity project, editable source files, WebGL build directory, itch.io-ready ZIP with `index.html` at archive root, manifest/worklog/QA report, and 2–3 genuine gameplay screenshots if capture is available. Do not publish the build automatically.

Asset manifest minimum columns: ID, priority, tool, input reference, prompt/settings, job ID, source path, imported path, license, triangle count, texture resolution, status, observed cost, notes. QA report minimum: build version, browser/hardware, measured metrics, checklist pass/fail/not run, known defects, next recommended work.

## 13. Starter prompts for asset agents

**Character reference generation:**

> Using the supplied character sheet as the identity reference, create one clean full-body orthographic [FRONT / RIGHT SIDE / BACK] view of the same adult female character in a neutral A-pose, same height and proportions across views. Preserve platinum-white high ponytail with bangs, lavender eyes, lavender ribbed turtleneck, dark side-slit skirt, black thigh-high stockings and black heeled buckle ankle boots. Anime stylized, neutral diffuse lighting, plain light gray background, no text, no panels, no watermark, no props, no extreme perspective. Keep hair and arms clearly separated where possible for 3D reconstruction. Do not redesign the character.

**Train concept:**

> Compact stylized 3D anime late-night commuter train carriage, one reusable modular interior, steel-blue and muted lavender palette, empty seats, simple architectural forms, narrow aisle, soft overhead lights, windows with abstract passing city lights, quiet and melancholic, low-complexity game environment, clean materials, no passengers, no signage text. Design for a cinematic third-person camera in a lightweight browser game.

**Memory photo:**

> A small nostalgic printed photograph of an adult mother and her daughter on a quiet railway platform, warm late-afternoon light, subtle anime illustration consistent with the supplied character identity, intimate and peaceful rather than dramatic, no lettering or watermark. Intended as an in-game 2D prop texture.

## 14. Integration reference links

Read the documentation matching installed versions; the brief does not prescribe exact API calls or assume all capabilities are enabled.

- Tripo MCP / CLI: https://developers.tripo3d.com/en/mcp
- Tripo developer quick start: https://developers.tripo3d.ai/en/docs/quick-start
- Tripo model conversion: https://developers.tripo3d.com/en/docs/models-convert
- Sculta agent connection guide: https://github.com/wrong-nebula/sculta/blob/main/docs/how-to/connect-ai-agents.md
- Unity Web optimization agent skill: https://github.com/Unity-Technologies/skills/blob/main/skills/optimize-web/SKILL.md
- Unity Web texture compression: https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/develop/texture-compression

## 15. Execution directive

Start by inspecting the actual environment and source reference. Produce a minimal plan and asset manifest, then implement the graybox to completion while independently preparing the hero if authorized. Favor available tools and reversible changes. Build for Web early. Do not report generation, integration, benchmarks, or release as complete until verified. If blocked, deliver the best runnable partial result and an exact blocker report rather than promising future work. The experiment succeeds when a player can finish a polished, small experience in a browser and the workflow is reproducible without unnecessary tooling.
