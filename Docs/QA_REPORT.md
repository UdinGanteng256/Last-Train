# The Last Train · Unity Editor QA

## M9 · Three endings and connected cars

Both Unity Editor Play Mode routes passed. The counts exclude the final completion marker. The keyboard route continues after replay to trigger three wrong doors.

| Automated input | Assertions | Captures |
|---|---:|---:|
| [Muted virtual gamepad · reduced motion](EndingScreenshots/Controller/PlayMode.txt) | 71 | 24 |
| [Virtual keyboard](EndingScreenshots/PlayMode.txt) | 84 | 30 |

- [Connected front](EndingScreenshots/passage-0.png) and [rear](EndingScreenshots/passage-1.png). The coupling and second carriage are active before each of seven flashbacks. The camera passes through, then the active gameplay car resets under the image. There is no free movement between two simultaneous playable cars.
- [01 · Exhaustion](EndingScreenshots/08-ending-phone.png) after reading the message without sending a reply. Silent phone notification, end card and replay.
- [02 · Home](EndingScreenshots/Controller/home.png) after [sending a reply](EndingScreenshots/Controller/reply.png) in car six. The music source was playing with mute enabled. The color image is an illustrated cutaway.
- [03 · Missing](EndingScreenshots/missing.png) after [three encounters](EndingScreenshots/encounter-3.png). [Empty train](EndingScreenshots/empty-car.png), title card, then Yuna restored on replay.
- Follow-up [camera regression](EndingScreenshots/Camera.txt) after the full routes moved the close-up past the door jamb. Reran the disappearance sequence and replay, then checked the new mask capture. The focused run refreshed car 1 and disappearance images. Editor frame samples varied down to 10 FPS in this run. No standalone performance claim.
- The tests cover one complete route per input device and a second keyboard run to disappearance. Manual pacing, physical gamepad, the alternate reply in car seven, sound balance by ear, and WebGL remain unverified. M8 below is historical.

## M8 · Homecoming · Unity Editor 6000.3.23f1

Both automated Play Mode routes finished the journey and replayed it. Each row excludes the completion marker. Tests use virtual input devices and invoke settings callbacks. Measurements are samples during movement in the Editor at 1920 × 1080.

| Route | Assertions | Captures | FPS | Draws | Submitted triangles |
|---|---:|---:|---:|---:|---:|
| [Keyboard](HomecomingScreenshots/PlayMode.txt) | 77 | 25 | 107.2–131.2 | 71–129 | 59792–115344 |
| [Gamepad, muted and reduced motion](HomecomingScreenshots/Controller/PlayMode.txt) | 79 | 25 | 101.3–135 | 63–123 | 59336–114830 |

- Approach, open and dismiss [receipt](HomecomingScreenshots/item-receipt.png), [coffee](HomecomingScreenshots/item-coffee-cups.png), [phone](HomecomingScreenshots/item-phone.png) and [coat](HomecomingScreenshots/item-coat.png). A controller press that closes the panel is consumed before the next interaction.
- Both [front](HomecomingScreenshots/passage-0.png) and [rear](HomecomingScreenshots/passage-1.png) exits reveal the corridor. The test checks the passage and zero blackout opacity on all seven correct choices. Every crossing checks its own image binding and a live caption. [First memory](HomecomingScreenshots/memory-1.png) and [last memory](HomecomingScreenshots/memory-7.png).
- [Final approach](HomecomingScreenshots/05c-still.png) verifies the coded clock, masked figure and corrosion together. Backtracking clears them. A player choosing the rear door immediately can miss the figure.
- Both heel clips are bound. Level and silence checks do not substitute for listening. The gamepad is virtual. Manual pacing, physical controls, player comfort, in-browser performance and audio balance remain unverified. The mask and props use simplified geometry. Earlier sections document previous versions.

## M7 · The journey home · Unity Editor 6000.3.23f1

Both scripted routes reached the staff discovery, silent message, end card and replay. The game then returned to the main menu. Each count excludes the completion marker. The scripts inject Input System events and set options through UI callbacks.

| Evidence | Assertions | Captures | FPS | Draws | Submitted triangles |
|---|---:|---:|---:|---:|---:|
| [Virtual keyboard](AnomalyScreenshots/PlayMode.txt) | 51 | 12 | 127.6–136.2 | 63–90 | 59336–74122 |
| [Virtual gamepad, muted with reduced motion](AnomalyScreenshots/Controller/PlayMode.txt) | 53 | 12 | 131.2–146.4 | 65–90 | 59394–74208 |

The samples cover movement at 1920 × 1080 in the Editor. Earlier unfocused Editor samples fell near 10 FPS. The numbers depend on Editor focus and do not predict browser performance.

- The test checks the first front crossing, the first rear crossing, a turn and recheck, three consecutive wrong rear choices, a wrong front choice and recovery in the same carriage. It checks the confusion cap and reset.
- [Office lights](AnomalyScreenshots/04b-office.png), [the overtime sign](AnomalyScreenshots/05b-overtime.png) and [the last approach](AnomalyScreenshots/05c-still.png) show successive visual clues. The test reads the window shader parameter during retreat and the final approach.
- [Staff discovery](AnomalyScreenshots/06-ending-staff.png), [radio subtitle](AnomalyScreenshots/07-ending-slumped.png) and [Ibu’s message](AnomalyScreenshots/08-ending-phone.png) document the terminal. The run checks the exact text and all four game sources for silence during the notification. Staff dialogue is presented as subtitles.
- Open checks include human comprehension, perceived duration, controller hardware, comfort during the camera pivot, listening and WebGL. The silhouette and seated pose are simplified. The authored sequence repeats in the same order. Earlier QA sections refer to retired routes.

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


## M10 · Tiered endings, handheld inspection, and Tripo Shinigami

- **Automated Unity Editor QA (`TrainPlaytest.cs`):** **153 / 153 PASS**, **0 FAIL** across both routes:
  - **Keyboard route:** Handheld prop inspection (`receipt`, `coffee cups`, `phone`, `coat` anchored within `0.04–0.07 m` of `PhoneGrip` with `Inspect` clip active), **Ending 01 — Bad Ending (Mudah)** via ignoring suspicions forward, Replay reset, and **Ending 03 — ★ Secret Ending Unlocked (Langka) ★** via 6 deep loops + 3 Shinigami sightings + clock glitches (`00:00` → `*(#$%`) + gold badge and persistent tracker.
  - **Muted Controller + Reduced Motion route:** Turn-back settling, handheld inspection + phone reply (`R` / Gamepad West), **Ending 02 — Happy Ending (Sedang)** with zero ignored anomalies and full-color reunion + music, and Replay comfort-setting preservation.
- **Editor 1080p performance samples:** `112.0–134.0 FPS` (`71–129` draw calls, `59.8k–137.0k` submitted triangles including `YunaLow` + `ShinigamiLow`).
- **Evidence captures:** `Docs/EndingScreenshots/` and `Docs/EndingScreenshots/Controller/` (`item-receipt.png`, `item-coffee-cups.png`, `item-phone.png`, `item-coat.png`, `05c-still.png`, `encounter-3.png`, `09-finished-bad.png`, `secret-ending-03.png`, `Controller/reply.png`, `Controller/09-finished-happy.png`).
- **Open manual checks:** Human pacing of the 6-loop secret discovery, direct listening pass on audio mix, and WebGL build (intentionally deferred).
- **M10b Animated Shinigami Regression:** Rebuilt scene with `Shinigami.controller` (`avatarValid=True`, clips `Shinigami_Freaky` + `Shinigami_Loom`) and passed **75 / 75** Play Mode assertions (`0 FAIL`), visually verified in `Docs/EndingScreenshots/05c-still.png`, `encounter-1.png`, and `encounter-3.png`.
