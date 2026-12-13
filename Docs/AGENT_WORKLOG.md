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

## M4 · Cinematic production and Editor acceptance

- Generated a Tripo Nexus Yuna from three Nano Banana orthographic references and rigged it in one Tripo Studio rig task. The task and rig completed successfully. The user authorized a ceiling of 600 Tripo credits; Tripo's MCP response did not expose per-task charges or the remaining balance, so the actual credit total is unverified. No further Tripo tasks were submitted.
- Refined the Tripo UV atlas with one Nano Banana call. The 1024² raw result hallucinated sweater detail on a dark skirt island and was rejected for direct use. Accepted a registered 2048² high-frequency blend that protects face, skin, hair and skirt colors. Blender source, FBX, atlas, comparison images and reports are retained.
- Integrated YunaTripo in the saved Editor scene with a valid Generic Avatar, three clips (Idle, Walk, Inspect), one material and one atlas. The complete keyboard-driven Unity Editor route passed after this integration.
- Added a user-selectable final “Reach out” action and an epilogue the player walks into. Added chapter-specific mixer snapshots and four Japanese voice lines and three ElevenLabs SFX. The API did not return per-call credit charges; the character counter stayed at 1,163. The user supplied the ending music as an MP4; a 52-second cue is integrated. Audio source wiring passed, while human listening and mix review remain open.
- Used FigCraft CLI to produce editable title, memory and Reach out boards; runtime screens remain live Unity uGUI.
- Latest automated Editor smoke route passed all 30 logged assertions and emitted the final loop pass, including menu sound toggle, movement, pause/resume, locked door, ticket/photo/phone memories, door gating, Reach out choice, final walk, credits and replay reset. Captured seven Game View frames in Docs/CinematicScreenshots/.
- Editor samples at 1920 × 1080 were about 132–142 FPS, about 74 draw calls and 114,460–114,584 submitted triangles. These figures are Editor observations, not WebGL benchmark results.
- No WebGL build/export was made, per the user's Editor-first direction. Fresh-player pacing, manual audio listening, smaller-resolution layout review and browser performance remain open. The current Inspect/reach pose intentionally extends the arm; close-up frames show thin ponytail strands passing near the torso.
- Unity Editor emitted SceneView/ShortcutManager NullReferenceException logs during repaint. The gameplay QA route passed without failed assertions; this is logged as an Editor issue pending recurrence.

## M5 · Modular Yuna and Editor polish

- Preserved the supplied GLB and the earlier hero. Built a skinned, three-material Unity FBX in Blender with dedicated stocking UVs and retained the textured boots. Added a hand socket for the decision phone.
- One Tripo Studio walk retarget on the existing rig supplied the motion. Adapted it locally for the replacement body and heels. Estimated 10 credits, exact charge and cumulative Studio balance unavailable. No additional character generation. See CHR_006 and CHR_007 in the manifest.
- DeepSeek V4.1 Flash Free (high) contributed UI focus recovery, movement onboarding, final door timing, camera handover and the longer epilogue. Integrated these with the authored HUD, revised close-up, dawn over water shader and scene.
- Extended Editor regression checks and captures. A previous attempt lost a held virtual movement key during a focus change and required manual requeueing. The test now reasserts dropped movement keys and restores input settings on early Play Mode exit. Production movement code does not simulate input.
- Character measurements, known geometry warnings, rebuild scripts and FBX renders are in ArtSource/YunaModular. WebGL remains deferred for Editor review.

## M6 · Low-poly Yuna and chapter interactions

- Gemini Hydrogen audited the playable scene and identified the repeated corridor, read-card and door-unlock rhythm. Its redesign gives each memory a different action and shortens the final approach to the sunrise.
- GPT Image generated a 2172 × 724 four-view turnaround from the user's new sheets. Saved four Tripo inputs and separate visual crops for part review. The Smart Mesh P2.0 quad task produced 7,338 source faces. Tripo Studio lists 100 base credits plus texturing. Actual charge remains unverified.
- Blender bound the 13,272-triangle export to a shared skeleton with a phone socket, finger/thumb controls, and Blink and Relief morphs. Reused the previous Tripo motion donor. The Editor imported 13,809 vertices with one atlas and a valid Generic Avatar. Render and reimport evidence is in ArtSource/YunaLow.
- Gemini Hydrogen authored the RailUI ticket and timetable sprites through FigCraft CLI. The editable document, SVG source and design previews are in ArtSource/FigCraft. PNGs were imported with sprite settings and alpha preserved.
- DeepSeek implemented the ticket flip, photograph hold, cancellation, phone draft and abbreviated fourth carriage. Integrated the full FigCraft sprite set, persistent button events, pointer handler, selected draft echo, hand-held keepsakes and midnight clock change in the regenerated Unity scene.
- Replaced a height test based on the whole animation envelope with a posed mesh measurement of 1.730 m. Reviewing the first complete route revealed dawn through the third carriage door. The transition now moves doors only before the chapter swap. Added a closed-door assertion for all three arrivals.
- Generated the four-view 4096 × 1728 render and a seven-piece rest-pose edit study in Blender. The split preserves the original 7,338 polygons. Runtime rendering keeps one skinned mesh.
- Final Editor regression passed 70 assertions plus completion. Saved the filtered log and 15 Game View captures under Docs/TactileScreenshots. The selected draft returns at Reach out, the clock advances to 00:01, and the route returns to the menu after replay. Background Editor samples were 9.7–10.0 FPS. Human pacing, listening, physical pointer input and foreground profiling remain open. No WebGL export.

## M7 · The journey home

- Playtest feedback changed the central question from finding the next keepsake to deciding whether the carriage matches Yuna’s memory. Preserve the earlier sunrise version at `900dc46`.
- Unity MCP preflight confirmed the saved scene was clean and stopped. The doors are at Z ±6.92 m. The old director references only the forward pair. The seat cushion in the imported carriage tops out at Y 0.47 m. Existing user material changes were recorded separately before integration.
- Acceptance checks for this pass include learning an ordinary carriage, seeing a contradiction, turning back to calm it, verifying the contradiction returns on approach, making a wrong choice, recovering at the opposite door, seeing the final notification and replaying without residual effects. Keep a muted, reduced-motion path legible. Separate script-driven evidence from human play.

## M7 · Anomaly loop implementation

- Replaced the four-phase sunrise route in `LastTrain.cs` with seven serialized beats, front/rear door validation, same-beat retries at `z = -5.25` with `confusionLevel` capped at 2, facing-back settling (`0.55` dot, `0.45 s` hold) that calms distortion without clearing the anomaly, confusion whispers and the terminal three-shot ending. The ending freezes the imported Generic rig into a slumped seated pose, places the phone beside the right hand, keeps the staff line restrained and shows the verbatim Ibu notification in silence.
- Regenerated `TrainUI.cs` around the contextual door prompt, fading bottom whisper, pause/menu/credits/finished cards, ending subtitle scrim and phone overlay; menu copy now uses `Late service. Stay awake until your stop.` and the requested controls footer. `TrainCarriage.cs` wires rear leaves, rear exit, front sign/clock text, anomaly props, right-side lamp group and the cool depot torch.
- Replaced the old `Exercise` in `TrainPlaytest.cs` with virtual-keyboard coverage of baseline, both anomaly resolutions, turn-back settle, wrong-choice recovery and confusion whisper, the full ending and replay. Captures now target `Docs/AnomalyScreenshots` so earlier evidence folders stay intact.
- Bounded compile of all runtime and editor scripts through Unity's bundled Roslyn (netstandard 2.1 reference plus `UnityEngine`, `UnityEditor`, Input System and URP assemblies) reports zero errors and zero warnings. This was a code-only check before regenerating the saved scene through The Last Train → Integrate release assets.

### Integration and review

- Rebuilt the Unity scene and inspected the Game View. The first run showed the front door opening again after a transition. Restricting door movement to the outgoing carriage and closing both pairs on replay fixed separate transition and replay defects.
- The original lamp references pointed to disabled graybox geometry. Three thin lenses now sit under the right-side diffusers in the imported mesh. Facing the rear restores ordinary props, signage, light and skyline alignment. Rechecking toward the front restores the contradiction. Horizontal bands in the window shader separate as Yuna advances without random flashing.
- A wall-clock delay sampled the subtitle before it became readable when Unity ran in the background. The test now checks live subtitle opacity and bounds screenshot waits. A later visual review found that the notification was anchored outside its plate. Reparented the notice, added a containment check, reduced phone glow, refined the staff silhouette and kept the final screen brightness constant during fade-out.
- Added a second route using a virtual gamepad, muted audio and reduced motion. The in-game camera uses fixed targets with fades at the terminal in that mode. No generation credits or WebGL build for M7.
- Final Unity Editor 6000.3.23f1 runs passed 51 keyboard assertions and 53 muted controller assertions, plus a completion marker per route. The virtual controller holds its requested direction across Editor focus changes. Saved 24 Game View captures and the filtered evidence under Docs/AnomalyScreenshots. The Editor returned to the menu. No claim of a human completion time or listening test.

## M8 · Homecoming

- Playtest report confirmed in the director. Only doors were evaluated in Ride. Added optional object prompts, inspection framing and an exit action for receipts, the coffee row, phone and coat. Tested virtual keys in the Editor.
- Added a depth-staged connecting corridor for both exits. Correct decisions pass through it before revealing one of seven Nano Banana memories with a live Indonesian caption. The supplied monochrome storyboard informed the lighting. The tool did not identify a numbered Nano Banana version. Wrong decisions preserve the retry without a picture.
- Made the train itself deteriorate with distance, using mesh overlays, streaks and horizontal tears. The closing anomaly adds a coded clock and an original masked figure modeled with Unity geometry. Retreat clears the cues. The terminal scene stays separate from the watcher.
- ElevenLabs generated two isolated heel strikes. A follow-up counter read showed a 26-credit increase at account level. Cut, faded and balanced the two clips with FFmpeg. See the audio source notes and receipt. No additional Tripo jobs or WebGL build.
- First Unity import rescaled the non-power-of-two images. Set NPOT scaling to None and verified the seven original widths. Game View inspection informed changes to the receipt print, cup positioning, phone lenses, coat details and the figure’s position relative to Yuna.
- M8 passed 77 virtual keyboard and 79 muted, reduced-motion gamepad assertions. Fixed a same-frame resubmit after closing inspection. Preserved the 50 Game View captures and both logs under Docs/HomecomingScreenshots.

## M9 · Three endings and a connected carriage

- Replaced the long placeholder tunnel with a 1.2 m coupling and a full second carriage that shares the original mesh and material assets. Both exit directions reuse it. The player gets a camera crossing before each memory. Wrong doors reveal the watcher in the new aisle.
- Added an optional reply on the phone in car 6 or 7. The first completed reply persists across retries. The unreturned message retains the original depot finale. A third meeting takes precedence and leaves an empty train. A new visit can add one meeting, with no idle timeout.
- The color homecoming uses GPT Image after Nano Banana returned HTTP 429. Reused the supplied ending music. See the M9 asset manifest entry. No WebGL work or additional Tripo costs.
- In the first controller preview the image started fading over the car too soon for a clear view. Moved the memory reveal to 2.24 seconds and updated the old retry whisper assertion for the new dialogue.
- Unity Play Mode passed 71 muted gamepad assertions and 84 keyboard assertions. Fixed door jamb occlusion in the third encounter, reran the focused missing ending route and replay, and visually confirmed the unobstructed mask. Logs and 54 captures are under Docs/EndingScreenshots.


## M10 · Tiered endings, handheld inspection, and Tripo Shinigami

- Rebalanced the three endings into distinct difficulty tiers: **01 Bad (Mudah)** when Yuna ignores anomalies and pushes forward (or misses replying to Ibu), **02 Happy (Sedang)** when she spots every anomaly (`0` ignored) and replies to Ibu on the phone, and **03 ★ Secret Ending Unlocked (Langka) ★** requiring 6 deliberate loops in normal carriages and 3 Shinigami encounters with escalating `00:00` / `*(#$%` decay, celebratory gold badge, and persistent `PlayerPrefs` ending tracker (`Endings X/3`) on the Menu and End Card.
- Wired Yuna's `Inspect` animation and `PhoneGrip` socket so she physically holds each examined object in her right hand (receipt, single coffee cup leaving the other three on the bench, glowing phone, or folded coat with a visible brass house key while the bag stays on the seat) framed cleanly on the left half of the viewport.
- Delegated Tripo low-poly Shinigami generation to GPT-6 Luna (`xhigh`), rigged it in Blender 5.2.1 (`13,980` tris, 2K atlas, `Head`/`LeftEye`/`RightEye` bones, recessed dark socket voids + glowing pinprick pupils, `Stare` & `Grin` blend shapes), and wired `ShinigamiGaze.cs` so its head and pupils smoothly track Yuna and the player camera.
- Rebuilt `Assets/_Game/Scenes/The Last Train.unity` via **The Last Train → Integrate release assets** and verified **153 / 153** automated Play Mode assertions (`0` failures) across Keyboard and Muted Controller + Reduced Motion runs (`112–134 FPS` Editor 1080p).
