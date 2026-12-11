# The Last Train development worklog

## M0 · Preflight

- Connected to the live Unity MCP editor for Sunset Kota. The project contains a URP template scene and has no Git repository. Keep existing assets and settings, and author the game under Assets/_Game.
- Read all 15 brief sections and inspected the original five-view character sheet. The platinum high ponytail, fringe, lavender turtleneck, side-slit skirt, stockings and buckled ankle boots are the character's visual anchors.
- Unity 6000.3.23f1, URP 17.3.0, Blender 5.2.1 and Chrome available on MacBookAir10,1 (Apple Silicon). Web support absent at discovery. Check the exact-version module while graybox work proceeds.
- Antigravity Brain search returned no matching project history. Sculta responds with an empty scene. Tripo Studio responds and shows no active tasks. No paid generation budget was provided. No image or 3D generation submitted.
- Implementation plan: serialize the carriage, UI and four phase definitions in a new scene. Validate movement, gating, transitions and restart in an early playable build. Integrate modular surfaces, character fallback, readable props and original audio. Package Web output and record observed results.

## M0 · Toolchain and repository

- Initialized Git and committed the original URP project before adding gameplay. Connected the requested GitHub origin and preserved its existing initial commit and Unity ignore policy.
- Retrieved the 1,610,276,046-byte ARM64 Web support package from Unity's release API for editor 6000.3.23f1 (09d2ecc7fb28). Verified the Unity Technologies installer certificate. Extracted only the WebGLSupport payload into that editor's writable PlaybackEngines folder. A fresh editor registered the WebGL extension.
- Dispatched independent hero, carriage, and media tasks through T3 Code. Antigravity was requested as gemini-4-hydrogen and reported gemini-4-hydrogen-high. OpenCode requested opencode/deepseek-v4.1-flash-free. GitHub Copilot requested auto. No paid asset generation.
- Tripo pricing was checked separately for Studio and OpenAPI so API rates are not presented as Studio charges. A specific authorized credit cap is still pending.

## M1 · Graybox implementation

- Added a single serialized URP carriage scene authoring workflow, four phase definitions, keyboard movement and prompts, locked doors, memory overlays, pause and title screens, fades, ending, credits, and replay. Reused the installed Input System and Unity Canvas.
- The first Web build uses a separate scratch Unity project and the identical editor version. User's open editor and template scene remain available. Graybox builds without inherited art and audio; release generation consumes the imported art and audio.

## M2 · Local production and integration

- Hero FBX and editable Blender file delivered with packed source textures, three base-color atlases, an 8,784-triangle skinned mesh, and three embedded clips. Unity materials use the authored atlases. Unity validates a Generic Avatar; Humanoid retargeting remains outside this fallback's QA.
- Modular carriage Blender source and FBX delivered. Unity import measurements are 2.90 m wide, 2.72 m tall including floor and ceiling thickness, and 14.00 m long. Initial Editor screenshots revealed an axis mismatch. The scene author now rotates the imported assembly when its length comes through as vertical.
- Sculta exported the watertight 44-triangle chamfered phone case. Python produced the original photograph, rumble, footsteps, UI and door cues, and ending motif. Audio was imported as mono Vorbis.
- First scene integration uncovered a stale animation controller and missing Avatar. Repaired the imported controller state machine, attached the Generic Avatar, and verified all three clip motions in the saved scene.

## M3 · Editor playtest handoff

- Per user direction, stopped the early Web batch process before it produced an export and stopped its local HTTP server. The active milestone is a Unity Editor Play Mode test.
- First Editor smoke run completed the opening, locked-door check, all three memories, four phases, final cinematic and replay using the Input System's virtual keyboard. Visual review caught the carriage orientation issue. The corrected scene was reauthored in the live editor.
- Corrected-scene game view passed the three memory interactions again and reached the cinematic. The test driver recorded ten Editor performance samples and captured four in-engine images. Timing cutoff stopped the driver near the final card; live pointer events then opened Credits and replayed to phase 1. Increased the driver time budget for future runs.
- Kept the live Unity session running for hands-on play. The handoff contains the source project and Editor QA. Web export and browser QA are intentionally deferred.

## Carriage export handoff

- Stopped the OpenCode carriage run at the user's request. Antigravity ran as `gemini-4-hydrogen-high` and took over the FBX verification with one isolated Unity 6000.3.23f1 import comparison against `e663ef8`.
- The updated FBX exports its axis correction on the root. The saved scene applies the same rotation as a prefab override. Both imports measured 2.90 × 2.72 × 14.00 m, matching the existing scene. The raw asset has 10,900 triangles. Unity imports 10,516 after dropping degenerate seat faces.
- Inspected the newly rendered reverse-end clock image. Recorded the importer setting required by the existing scene in the source generator and its QA notes.
- Reran the complete live Editor smoke test on the updated FBX. It passed menu, pause, the locked door, all three memories, the ending, and replay, then returned to the menu. Updated the Game View captures and Editor-only metrics in the QA report.
