# The Last Train · Unity Editor QA

## M6 · Low-poly Yuna and memory interactions · Unity 6000.3.23f1

**70 automated Play Mode assertions passed**, plus the completion marker. The final route logged no exceptions. See the [filtered run](TactileScreenshots/PlayMode.txt) and [15 Game View captures](TactileScreenshots/). Open the saved scene and run **The Last Train → Run Play Mode smoke test**. This uses a virtual keyboard, direct pointer handler calls and button callbacks. Physical mouse hit testing, gamepad navigation, manual listening and a fresh human playthrough remain open.

- The imported Generic Avatar has three clips, Blink and Relief, a single atlas and 13,272 triangles. The pose measured 1.730 m including the ponytail. The former modular model had 23,856 triangles. See the [character notes](../ArtSource/YunaLow/README.md).
- The route covers pause, a locked door, window travel, the [ticket grip](TactileScreenshots/02d-ticket.png), cancelling and retrying the photo hold, the [phone](TactileScreenshots/03b-phone.png), draft B, its [final echo](TactileScreenshots/04-reach-out.png), camera handover, the [00:01 sunrise](TactileScreenshots/06-sunrise.png), epilogue and replay. Each arrival checks that the sliding door has closed. The alternate draft needs a separate player pass.
- Printed props and the phone follow the right hand. Fingers can intersect paper or leave small gaps around the phone. The grouped grip, simple facial morphs, dark bangs and possible hair clipping remain visible limitations. The seven Blender parts are an editing study with open cuts.
- The 1920 × 1080 background Editor samples reported 9.7–10.0 FPS, 73–80 draws and 72,752–72,926 submitted triangles. Foreground performance remains unverified. WebGL export is deferred by request.

## Earlier milestones

## Modular Yuna · Unity 6000.3.23f1 · 1920 × 1080

**Automated Editor route passed.** 44 checks plus the loop completion marker. See the [filtered final run](ModularScreenshots/PlayMode.txt) and [13 Game View captures](ModularScreenshots/). Reproduce with The Last Train → Run Play Mode smoke test from the saved game scene.

- Unity imported a valid Generic Avatar, three clips and three textured slots including Hosiery. The test confirmed Walk during traversal and advancing window scroll. [Stride](ModularScreenshots/02b-stride.png)
- Virtual keyboard input covered boarding, pause, locked exit, the ticket, photograph and phone, all chapter transitions, Reach out with selection cleared, and walking through the doorway. The audio toggle used a direct button callback. [Decision](ModularScreenshots/04-reach-out.png)
- The phone is attached to PhoneGrip. The camera faced the open doorway before movement resumed. The epilogue led to the end card and replay restored the entrance, active prop, barrier and audio state. [Exit](ModularScreenshots/06-sunrise.png) · [Replay](ModularScreenshots/08-replay.png)
- The FBX has 23,856 triangles. Idle and Walk loop endpoints matched after reimport. The default 1 mm check flagged 31 close triangle pairs. None were coincident at 0.01 mm. [Geometry findings](../ArtSource/YunaModular/README.md)
- Open review covers fixed fingers around the phone, possible foot sliding and thin surface intersections in motion, pacing, listening and other aspect ratios. Some Editor samples exceed 100k submitted triangles. No manual player session or WebGL benchmark was performed in this pass.

## Previous cinematic milestone

**Milestone:** Cinematic pass, Editor playtest
**Environment:** Unity 6000.3.23f1, URP 17.3.0, MacBookAir10,1, 1920 × 1080 Game View.

## Results

| Area | Result | Evidence |
|---|---|---|
| Complete loop and replay | Pass in automated Editor Play Mode | Unity Input System virtual keyboard completed menu, boarding, pause/resume, locked-door check, three memory interactions, phase doors, final Reach out action, walk to epilogue, credits and replay. The route ended back at the menu. |
| Tripo Yuna integration | Pass for current Generic rig | Valid Generic Avatar; Idle, Walk and Inspect clips assigned; 24,797 imported vertices, one material and a texture; animated renderer bounds are 1.84 m high. The source model's authored height is about 1.68 m. |
| Character and presentation | Pass with visual polish remaining | Identity anchors are visible in the captured shots: platinum ponytail and bangs, lavender ribbed sweater, dark slit skirt, stockings, boots and left-ear jewelry. |
| Moving train exterior | Pass in Editor capture | Scrolling skyline and lights are visible through the carriage windows; the ending shifts to warm sunrise. |
| Narrative and interaction | Pass in automated route | Ticket, photograph and phone open their chapter text. The last door waits for a separate Reach out choice. Yuna's subtitle and the epilogue appear before replay. |
| UI and input | Pass at 16:9 in tested route | Mouse opened Credits and Replay in the earlier visual QA; the latest route confirmed keyboard interaction and replay. Smaller aspect ratios and a full accessibility pass remain open. |
| Audio wiring | Pass for source/mixer presence | Rail, cue, music and voice sources are routed through chapter mixer snapshots. Menu mute controls all sources. Human listening and final dialogue/music mix review remain open. |
| WebGL build and runtime | Deferred | Per the user's instruction, no WebGL export or browser build was made. WebGL startup, performance, browser audio and package size remain unmeasured. |

## Editor measurements

Latest observed gameplay samples were approximately **132–142 FPS**, **about 74 draw calls**, and **114,460–114,584 submitted triangles** at 1920 × 1080. These are Editor-only measurements; they do not establish WebGL performance. The higher triangle count includes the detailed Tripo character and its shadow rendering.

## Visual QA captures

- [Main menu](CinematicScreenshots/01-menu.png)
- [Awakening](CinematicScreenshots/02-awakening.png)
- [Photograph memory](CinematicScreenshots/03-photograph.png)
- [Reach out choice](CinematicScreenshots/04-reach-out.png)
- [Acceptance](CinematicScreenshots/05-acceptance.png)
- [Sunrise](CinematicScreenshots/06-sunrise.png)
- [Epilogue](CinematicScreenshots/07-epilogue.png)

The run is reproducible from The Last Train → Run Play Mode smoke test with the Last Train scene active. The automation injects keyboard events through Unity's Input System and records per-assertion results in the Editor Console. It is an automated gameplay route, not a human play session.

## Remaining QA and polish

- Run a fresh-player session with natural pacing; the automated route is much shorter than the brief's five-to-eight-minute target.
- Listen to every voice line, cue, ambience and BGM transition in Unity; check dialogue ducking, levels and chapter snapshot changes by ear.
- Review at smaller resolutions and wider/taller aspect ratios.
- Inspect the Reach out pose and close-up hair strands. The reaching arm is intentional, but thin ponytail strands cross close to the torso in some frames.
- Build and benchmark WebGL only after the Editor milestone is accepted.
- Unity logged SceneView/ShortcutManager NullReferenceException messages during editor repaint. The automated gameplay route had no failed assertions or game-code errors; the stack traces point to Unity Editor SceneView internals. Investigate if they recur outside this run.
