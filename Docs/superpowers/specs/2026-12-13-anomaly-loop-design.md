# The Last Train anomaly observation loop

**Status:** implemented

## Intent

Replace the four-phase sunrise memory loop in [2026-12-12-cinematic-pass-design.md](2026-12-12-cinematic-pass-design.md) with an original, finite anomaly observation loop about commuting home from exhausting overtime. Keep [DEVELOPMENT_BRIEF.md](../../DEVELOPMENT_BRIEF.md) and the earlier cinematic spec intact as historical project records.

The player begins in a coherent late-night carriage to learn a clean visual and audio baseline, then walks through an apparently repeated carriage as subtle, increasingly unsettling memory fractures appear. Coherent carriages advance through the front door; fractured carriages require Yuna to physically turn back and exit through the rear door. Facing back visibly settles distortions without erasing the decision. Wrong choices deepen exhaustion. The first two encounters allow another attempt.

### Three endings · M9

| Priority | Trigger | Result |
|---|---|---|
| First | Third encounter with the masked passenger | 03 · Hilang. The train keeps running without Yuna. Her phone remains on the seat. |
| Otherwise | Complete the seven cars after sending a reply | 02 · Pulang. The monochrome doorway gives way to a full-color embrace and the player’s music. |
| Otherwise | Complete the seven cars without replying | 01 · Perhentian terakhir. Yuna dies from exhaustion on the train. Staff find her and Ibu’s last message arrives in silence. |

The text reply is a design choice. Examine the phone on car 6 or 7 and press R, gamepad West or click Balas. Opening the message alone leaves it unanswered. A wrong door reveals the watcher in the connected car. Walking toward the broken clock until the mask leans out in car 7 also counts. One visit contributes at most one encounter, even with repeated turns. Retries count as new visits. Neither waiting in place nor inspecting objects adds meetings. Replay resets both variables.

## Core loop and rules

1. **Observe the carriage** while walking from the rear entrance (`z = -5.25`) toward the front door (`z = +6.92`).
2. **Decide whether the memory is coherent or fractured:**
   - **Coherent (normal round):** walk to the **front door** (`+Z`, `z = +6.92`) and interact (`E` / Gamepad South).
   - **Fractured (anomaly round):** physically **turn Yuna back** toward the rear (`-Z`) and walk to the **rear door** (`z = -6.92`) to interact (`E` / Gamepad South).
3. **Turn-back settling (without erasing decision):**
   - When Yuna faces the rear (`Vector3.Dot(character.forward, Vector3.back) >= 0.55` held for `0.45 s` `[ASSUMPTION]`), active visual/audio distortions smoothly ease back toward neutral stillness over `0.8 s` (`0.35 s` in Reduced Motion).
   - Settling is a composure/relief cue only: the round remains flagged as anomalous, and the rear door remains the correct exit. If the player turns forward again, the contradictions ease back into view. Let the player check their observation again before committing at a door.
4. **Wrong exit**
   - A wrong door opens into a connected carriage with the watcher in the aisle. Until the third encounter, Yuna returns to the entrance of the same car. No flashback plays.
   - Confusion caps at two. A correct exit clears confusion while preserving encounters and the sent message.
5. **Strict comfort and HUD rules:**
   - **No flashing:** zero strobes, zero hard light cuts, zero screen shake. All lighting, material, and audio shifts use smooth interpolation (`>= 0.6 s`).
   - **Minimal HUD:** no anomaly counter, no score, no timer, no persistent objective banner. Show a small contextual prompt near props or within `InspectRange` (`1.17 m`) of a door, plus the existing Pause overlay (`Esc` / `Start`). All essential cues remain legible with audio muted.

The skyline separates into horizontal bands as Yuna approaches a fractured exit. The bands grow further apart with later anomalies and wrong choices. Their positions stay fixed to the carriage to avoid flicker. Turning back realigns the view and restores the clock, sign and ordinary props. Facing forward reveals the contradiction again.

## Homecoming

Approach either receipt, the coffee cups, the phone or the folded coat. Press E or gamepad South to examine it, then use the same control, Esc or Start to leave. A close shot and a short note connect overtime to Yuna’s ordinary plans for home. No collectible checklist blocks either door.

On a correct choice, the camera travels through ribs and lights toward the next set of seats. A different monochrome still and Indonesian recollection appear at each crossing, in order from the bento to the open door at home. The next carriage loads behind the picture. E or South advances it after 3.52 seconds from the door input. It advances automatically at 6.75 seconds. Reduced Motion shortens the camera travel. A second 14 m carriage shares the first car’s geometry. Its entrance sits across a 1.2 m coupling at the chosen door.

In fractured cars, the walls and seats corrode as Yuna advances. In the final car a cracked mask leans into view near the forward doorway while the clock breaks into symbols. Backtracking hides the watcher and restores the carriage. If the player turns immediately, they can miss the apparition.

## Diegetic teaching

No tutorial modal, rule poster, or permanent control checklist. The first two beats teach every rule through framing and one-line internal whispers:

- **Beat 0 (Baseline, Normal):** establishes every anchor—clock `23:42`, `EXIT` sign above front door, all 12 overhead strips evenly lit, steady forward exterior lights (`travelSpeed = 0.95`), regular rail hum, one folded commuter receipt on right seat bay 2 (`z = -2.61`), empty seats elsewhere. The rear door is closed and shows no prompt on Beat 0, naturally guiding the player to the front door (`E / Step forward`).
- **Beat 1 (First Anomaly, Guided Turn-Back):** introduces two clear, calm discrepancies (impossible clock `25:60` + exterior lights drifting slowly backward at `-0.35`). Once Yuna crosses mid-carriage (`z > -1.0`), a single bottom whisper fades in once: `"Something is off. Don't walk into it—turn back."` Turning physically toward `-Z` triggers the visible settling effect and reveals the rear door prompt (`E / Step back`).
- **Beats 2–6:** no instructional whispers. Normal rounds (`Beats 2, 5`) and varied anomaly rounds (`Beats 3, 4, 6`) rely purely on observation against the Beat 0 baseline.

## Playable beat sequence

Seven playable carriage walks (`Beats 0–6`, target `5–7 min [ASSUMPTION, unmeasured human pacing]` total) lead to the depot or home unless the third encounter ends the journey early.

| Beat | Car / Clock | State | Correct door | Clue category | Sensory details (within existing carriage) | Exact short copy (bottom whisper, optional / once) |
|---|---|---|---|---|---|---|
| **0** | Car 01 / `23:42` | Normal (baseline) | Front (`+Z`) | Baseline anchors | Cool-blue wash (`#a8b9ea`), sky `#304a7c`, forward exterior (`+0.95`), all 12 strips even, steady rail hum (`0.30`), single commuter receipt on right bay 2 (`z = -2.61`), front sign `EXIT`. | `"Last train home. Just stay awake."` |
| **1** | Car 02 / `25:60` | Anomaly | Rear (`-Z`) | Signage + Exterior motion | Clock reads impossible `25:60`; exterior lights drift slowly backward (`-0.35`); two identical folded receipts sit side-by-side on right bay 2; rail hum drops slightly in volume (`0.22`). Facing `-Z` eases exterior back to its normal speed (`0.95`) and softens hum. | `"Something is off. Don't walk into it—turn back."` |
| **2** | Car 03 / `23:47` | Normal | Front (`+Z`) | Normal check | All anchors match Beat 0: `EXIT` sign, all 12 strips even, forward exterior (`+0.95`), single receipt on right bay 2, steady rail hum (`0.28`). | `"Almost past the river."` |
| **3** | Car 04 / `23:51` | Anomaly | Rear (`-Z`) | Lighting + Props + Audio (office bleed) | Right-side overhead strips in bays 1–3 hold a steady dim greenish-grey (`#7d8a84`, no flicker); left bench bay 2–3 holds four identical paper coffee cups / overtime slips lined in a rigid row; faint steady fluorescent hum layers under muted rails (`0.16`). Facing `-Z` restores even lamp tint and fades office hum. | *(none — pure observation)* |
| **4** | Car 05 / `23:42 -> 23:40` | Anomaly | Rear (`-Z`) | Architecture/Signage + Audio + Exterior | Front door sign reads `OVERTIME` instead of `EXIT`; clock steps silently backward (`23:42`, `23:41`, `23:40` every `2.5 s` `[ASSUMPTION]`); exterior is near-black (`#05070e`, `travelSpeed = 0.08`); Yuna's footsteps gain a quiet `0.22 s` delayed echo. Facing `-Z` silences the echo and eases wash back from stark desaturation. | *(none — pure observation)* |
| **5** | Car 06 / `23:54` | Normal | Front (`+Z`) | Normal tension check | Coherent late-night wash (`#b4bfd8`), forward exterior (`+0.95`), `EXIT` sign, all 12 strips even, normal footsteps, single phone resting face-down on right bay 4 (`z = 4.8`) as Yuna's own belonging. | `"Two more stops."` |
| **6** | Car 07 / `--:--` | Anomaly (climax) | Rear (`-Z`) | Self-presence + Stillness | Train hum fades to near-silence (`0.04`), exterior stops completely (`0.0`), clock changes from `--:--` to `0#:!8` and `*(#$%`, front door glass shows dark void (no dawn), and Yuna's lit phone + folded coat/bag sit already placed on the far-right corner seat (bay 4, `z = 4.8`) while a muffled, distant terminal chime repeats every `5.0 s`. Facing `-Z` quiets the distant chime and calms the carriage wash; rear door leads through the last memory into Beat 7. | *(none — pure observation)* |
| **7** | Terminal / `00:18` | Ending (non-loop) | None | Unanswered route | Stopped carriage, flat cold depot light, staff discovery, slumped adult Yuna (no gore), final silent close shot on phone notification from Ibu. | Staff (soft): `"Excuse me... final stop."` / Phone: `"Yuna, kamu di mana? Kamu nggak pulang hari ini?"` |

## Ending 01 · Terminal (Beat 7)

The depot sequence stays quiet and non-graphic.

1. **Shot 1 — Terminal Stillness (`4.5 s` `[ASSUMPTION]`):**
   - The carriage is completely stopped (`travelSpeed = 0`), rail audio stopped, leaving only faint dying station-air stillness that fades to silence.
   - Lighting is flat, cool depot fluorescent (`#c9d1df`, no warm sunrise point light). The front sliding doors (`+Z`) are already open to a dark terminal vestibule.
   - Two slow footsteps approach from the vestibule; a steady, soft flashlight cone (repurposed `sunriseLight` as a cool-white spot/point wash, zero flicker) sweeps slowly across the empty aisle and stops gently on the right corner seat (bay 4, `z = 4.8`).
   - A restrained dark transit-staff silhouette pauses just inside the open doorway (minimal low-poly/silhouette mesh or framed shoulder—no detailed NPC rig required).
   - One understated subtitle fades in and out cleanly: `"Excuse me... final stop."`
2. **Shot 2 — Adult Yuna Slumped (`4.0 s` `[ASSUMPTION]`):**
   - Cut smoothly to a quiet medium shot of bay 4. Adult Yuna sits slumped gently against the window wall, head tilted down, shoulders relaxed, eyes closed (`Blink = 100`, `Relief = 0`, auto-blink paused). Completely still, dressed cleanly in her existing outfit—exhaustion only, **no gore**.
   - The staff silhouette halts respectfully at the doorway. The staff radio subtitle reads “Dispatch. Carriage seven. She's not breathing.” The discovery and stillness imply Yuna’s death without a diagnosis. All ambient audio drops to **complete silence**.
3. **Shot 3 — Final Close Shot & Silence (`6.5 s` `[ASSUMPTION]`):**
   - Tight close shot on Yuna's phone resting on the seat cushion beside her slack hand.
   - The screen illuminates softly (smooth `0.4 s` glow, no chime, no flash).
   - Lock-screen notification displays in crisp live Unity UI / world-space overlay:
     - **Sender:** `Ibu`
     - **Message (verbatim):** `Yuna, kamu di mana? Kamu nggak pulang hari ini?`
   - Hold in **complete silence** for `6.5 s`. Do not add a moral caption, sunrise glow, or musical resolution.
   - Slow fade to black (`1.6 s`), then display clean title `The Last Train` with `Replay` and `Main menu` (no tagline).

## Exact short copy

All in-game text stays brief, understated, and readable with audio muted:

- **Main menu subtitle:** `Late service. Stay awake until your stop.` *(replaces `"Some things cannot wait."`)*
- **Controls footer (menu):** `WASD / Stick   Move     E / A   Use     Esc / Start   Pause`
- **Door prompts (contextual only, within `1.17 m`):**
  - Front door: `E   /   Step forward`
  - Rear door (Beats 1–6): `E   /   Step back`
- **Confusion whispers (wrong choice retry):**
  - Level 1: `Sosok itu... tadi dia melihatku.`
  - Level 2: `Dua kali. Kalau dia melihatku sekali lagi...`
- **Ending staff cue:** `Excuse me... final stop.`
- **Ending phone notification (verbatim):**
  - Sender: `Ibu`
  - Body: `Yuna, kamu di mana? Kamu nggak pulang hari ini?`

## Single-carriage, camera, and input constraints

- **Single carriage geometry:** Reuse the existing `14 m × 2.9 m` carriage (`z = -6.92` to `+6.92`, 6 imported two-seat bench bays per side, `Carriage.fbx`, `Moving Windows` shader, `YunaLow.fbx`). No second carriage, no full station environment, no detailed second character rig.
- **Rear door activation:** `TrainCarriage.cs` already authors sliding leaves at `end = -1` (`z = -6.92`). Wire those leaves (`rearDoorLeft`, `rearDoorRight`), add a `rearExit` interaction point (`z = -6.70`), and keep `Entrance collision` as the solid end wall behind the closed leaves.
- **Camera and controls (Keyboard + Controller):**
  - Movement stays world-aisle aligned (`W`/`Up`/`Left Stick Up` walks toward `+Z` front door; `S`/`Down`/`Left Stick Down` walks toward `-Z` rear door) so reversing direction never flips controls mid-turn.
  - Current `RideCameraPosition()` sits behind Yuna at `z - 1.81` looking toward `z + 1.52`. When Yuna turns and walks toward `-Z` (rear door), smoothly ease the camera's look-ahead (`z - 1.52`) and offset (`Mathf.Min(6.62f, p.z + 1.81f)` clamped inside carriage bounds) over `0.55 s` (`0.25 s` in Reduced Motion), staying inside the central aisle (`x` between `-0.45` and `+0.45`) to avoid clipping into grab poles (`x = ±0.92`).
  - Both Keyboard (`WASD`/Arrows, `E`, `Esc`) and Gamepad (`Left Stick`, `buttonSouth`, `startButton`) operate every walk, turn-back, door interaction, pause menu, and replay action. Mouse remains optional for UI.
- **Reduced Motion:** Halves camera transition durations, reduces exterior scroll speed (`0.22x` as currently implemented), and uses fixed shot targets and a darker transition between the terminal frames.

## Implementation

Regenerate the saved scene with **The Last Train → Integrate release assets**. The runtime uses the existing carriage and Yuna rig.

1. **`Assets/_Game/Scripts/LastTrain.cs`:**
   - Replace linear 4-phase prop-inspection flow with a serialized `Beat[] beats` array (`7` entries for Beats 0–6: `carLabel`, `clockStart`, `isAnomaly`, `anomalyKind`, `frontSign`, `whisper`, `wash`, `outside`, `travelSpeed`, `trainVolume`, `dimmedLamps`, `echoFootsteps`).
   - Add rear-door fields (`rearExit`, `rearDoorLeft`, `rearDoorRight`, `rearLeftClosed`, `rearRightClosed`) and door-choice validation (`ChooseDoor(bool isFront)`).
   - Implement turn-back settling: track `facingBackTime` when `Vector3.Dot(character.forward, Vector3.back) >= 0.55f`; once `>= 0.45f`, set `settled = true` and smoothly lerp active anomaly intensity (`anomalyBlend`) to `0` without clearing `CurrentBeat.isAnomaly`.
   - Implement `confusionLevel` (`0..2`) on wrong door choice: play muted latch cue, reveal the watcher, retry same `beatIndex`, apply subtle wash/speed/clarity adjustments; reset `confusionLevel = 0` on correct door.
   - Replace `Decision` / `Ending` / `Epilogue` sunrise states with a single `TerminalEnding` state executing Shots 1–3 (`4.5 s`, `4.0 s`, `6.5 s` silent phone close-up, `1.6 s` fade to `Finished`). Stop all `AudioSource`s before Shot 3.
   - Update `UpdateCamera` to smoothly pivot framing when Yuna walks toward `-Z` while keeping `x` clear of grab poles.
2. **`Assets/_Game/Editor/TrainCarriage.cs`:**
   - Wire `end == -1` door leaves to `game.rearDoorLeft` / `game.rearDoorRight`, add `game.rearExit` at `(0, 0.8f, -6.7f)`, and add a front-door sign `Text` reference (`frontSignText`) so Beat 4 can swap `EXIT` -> `OVERTIME`.
   - Author lightweight pooled/toggled anomaly props on existing seat bays: duplicate receipt (Beat 1), row of 4 paper cups/slips on left bay 2–3 (Beat 3), face-down phone on right bay 4 (Beat 5), and lit phone + folded coat/bag on right bay 4 (Beat 6/7), plus a minimal staff silhouette prop at `z = 7.25` active only in Beat 7.
   - Repurpose `sunriseLight` as the Beat 7 cool-white flashlight/depot wash (disabled during Beats 0–6); disable `Sunrise beyond vestibule` dawn plane.
   - Expose per-bay lamp renderer references (or right-mid lamp group) for Beat 3 steady dim state.
3. **`Assets/_Game/Scripts/YunaExpression.cs`:**
   - Add a `slumped` / `ending` mode that holds `Blink = 100`, `Relief = 0`, and pauses auto-blink during Beat 7.
4. **`Assets/_Game/Editor/TrainUI.cs`:**
   - Remove chapter HUD tab (`Chapter tab`) and memory/draft/reach-out/epilogue moral-caption panels from active gameplay; keep only contextual `Prompt plate`, subtle bottom whisper `Text` (auto-fading), `Pause`, `Main menu`, `Finished` (without tagline), and a clean Beat 7 phone-notification overlay (`Ibu` / `"Yuna, kamu di mana? Kamu nggak pulang hari ini?"`).
   - Update menu subtitle and controls footer per Exact short copy.

### Acceptance criteria

- [x] The first carriage has no rear prompt and the front door advances. Both types of mistake retry locally and confusion caps at two. *(TrainPlaytest.Exercise, [keyboard run](../../AnomalyScreenshots/PlayMode.txt))*
- [x] Turning back restores the clock and window alignment on the first anomaly. Turning forward restores the contradiction. *(TrainPlaytest.Exercise, [controller run](../../AnomalyScreenshots/Controller/PlayMode.txt))*
- [x] Staff discovery, seated Yuna, Ibu’s exact message and silent sources lead to replay. *([Game View captures and input tests](../../QA_REPORT.md))*
- [x] Keyboard and gamepad complete the route with the controller run muted and Reduced Motion enabled. *(TrainPlaytest.Exercise, [both logs](../../QA_REPORT.md))*
- [ ] A new player understands the rule, finds the pacing effective and feels comfortable during turns. *(not proven by virtual input)*

## Decisions

M9 supersedes the single-ending rule in D-004. The original depot shots stay on route 01.

| ID | Date | Decision | Alternatives considered | Why | Affects |
|---|---|---|---|---|---|
| D-001 | 2026-12-13 | Pivot core loop from 4-phase sunrise memory walk to 7-beat overtime anomaly observation loop | Keep 4-phase sunrise loop; endless randomized anomaly loop | Playtest direction requested original anomaly observation grounded in overtime exhaustion, with finite pacing and no endless loop | [2026-12-13-anomaly-loop-design.md](2026-12-13-anomaly-loop-design.md) |
| D-002 | 2026-12-13 | Wrong choices deepen confusion (cap 2) and retry the current beat instead of resetting to Beat 0 | Reset to Car 0 on mistake; instant fail screen | Prevents endless-loop frustration while making wrong choices emotionally felt and recoverable | [2026-12-13-anomaly-loop-design.md](2026-12-13-anomaly-loop-design.md) |
| D-003 | 2026-12-13 | Facing `-Z` settles distortions visually/audibly without clearing the anomaly decision | Keep distortions full-strength while retreating; auto-lock rear door | Rewards physical turn-back with readable composure while preserving player agency and clarity | [2026-12-13-anomaly-loop-design.md](2026-12-13-anomaly-loop-design.md) |
| D-004 | 2026-12-13 | Single silent ending: staff find adult Yuna slumped dead from exhaustion (no gore), final phone close shot from Ibu, no sunrise or moral caption | Keep sunrise + `"Not everything can wait until tomorrow."`; branching endings | Lead direction after playtest; preserves quiet emotional weight without melodrama or preaching | [2026-12-13-anomaly-loop-design.md](2026-12-13-anomaly-loop-design.md) |
| D-005 | 2026-12-13 | Let clues reappear when Yuna faces forward again. Confirm her death before the notification. | Permanent settling and an ambiguous sleeping pose | A player needs to recheck a clue. The last message should carry the emotional weight after the discovery. | Observation and terminal scene |
| D-006 | 2026-12-13 | Reward each correct exit with a memory and make object inspection optional. | Door-only play or mandatory collection | The player wanted meaningful objects without losing the turn-back rule. | Homecoming |

## History

- 2026-12-13: Homecoming added after hands-on feedback about inactive items and black door changes. See [M8 QA](../../QA_REPORT.md) and the [asset manifest](../../ASSET_MANIFEST.md).

- 2026-12-13: Wired the rear doors, clues, retries, window displacement and terminal sequence. Added D-005 after reviewing how players can verify their choice.

- 2026-12-13: Authored anomaly observation loop design (design phase) after playtest; supersedes [2026-12-12-cinematic-pass-design.md](2026-12-12-cinematic-pass-design.md) gameplay loop and ending while keeping historical brief and prior spec intact (D-001–D-004).
