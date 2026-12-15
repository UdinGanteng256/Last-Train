# The Last Train — Exit-8 Competitor Polish Plan (Story & Gameplay Blueprint)

**Owner:** Lead Game Designer & Narrative Director  
**Date:** 2026-12-15  
**Scope:** Design & engineering blueprint only (no `.cs` / `.unity` modifications in this pass). Grounded directly in the live codebase (`LastTrain.cs`, `TrainMemories.cs`, `TrainAtmosphere.cs`, `ShinigamiGaze.cs`, `YunaExpression.cs`, `TrainCarriage.cs`, `TrainHaunting.cs`, `TrainUI.cs`, `TrainUIPolish.cs`).  
**Hard Constraints Preserved:** Single modular `14 m × 2.9 m` carriage, zero strobes/flicker/screen-shake/gore, 100% playable muted and with Reduced Motion, keyboard + gamepad parity, WebGL-friendly (`≤100` draw calls, `≤60 MB`).

---

## 1. Competitive Positioning vs *The Exit 8*

*The Exit 8* owns the anomaly-observation genre because it stripped everything down to a razor-sharp cognitive loop. *The Last Train* should not try to become a clone of *The Exit 8*'s sterile white subway corridor—it should match *The Exit 8*'s mechanical snap and observational paranoia while weaponizing what *The Exit 8* completely lacks: **an emotional soul, an embodied protagonist, tactile intimacy, and endings that linger after the tab closes.**

### 1.1 Where *The Exit 8* Excels (Table Stakes We Must Match)

| Pillar | What *The Exit 8* Nails | Why It Hooks Players & Streamers |
|---|---|---|
| **Instant spatial rule clarity** | A single diegetic wall board in Loop 0 states the whole game in 4 short lines (`Observe -> Anomaly = Turn Back -> Clear = Advance -> Reach Exit 8`). | Zero tutorial friction; players understand the contract within 5 seconds. |
| **Subtle-to-chilling anomaly spectrum** | Ranges from micro-changes (a slightly larger poster, a tile face, missing door knob) to uncanny dread (the Salaryman's eyes tracking you, twins, flood). | Trains players to scan *everything*—creating genuine second-guessing even in normal loops. |
| **Snappy 20–45 s loop cadence** | Seamless 2-second L-bend corner walk between loops. No fade-to-black cutscenes locking input. | Keeps flow state unbroken; "one more car" momentum stays high. |
| **High replay tension** | Randomized anomaly deck across 30+ anomalies with a counter that visually drops back to `0` on failure. | Second and third runs remain unpredictable and clip-worthy. |
| **Iconic recurring figure** | The walking Salaryman is the baseline anchor; the moment *he* changes, players panic. | Gives the game a recognizable silhouette and psychological focal point. |
| **Zero-friction reset** | Instant restart and unmistakable progress sign (`EXIT 0` -> `EXIT 8`). | Failure hurts just enough to create suspense without tedium. |

### 1.2 Where *The Last Train* Currently Loses Players (Codebase Audit)

Ground-truth inspection of the current implementation reveals **seven concrete friction points** where *The Last Train* currently falls behind *The Exit 8*:

1. **Global anomaly tells spoil observation at spawn (Critical):**  
   In `TrainMemories.cs:325–334` and `TrainAtmosphere.cs:128–136`, every `Current.isAnomaly` car automatically activates `patina` wall oxidation, `backdrop` `_Fracture` window banding, and `handStraps` counter-sway (`i == 2, 6, 11`). Players do not have to observe clocks, props, or posters—one glance at the floor/windows on frame 1 reveals whether the car is anomalous.
2. **Only 4 authored anomalies in a 100% deterministic 7-car order:**  
   `LastTrain.CreateBeats()` (`LastTrain.cs:420–429`) hardcodes `F, B, F, B, B, F, B` (`receipts`, `office`, `overtime`, `self`). On Run 2 (which the `Endings 0/3` tracker explicitly encourages), every car is already memorized. All paranoia dies on replay.
3. **Rule contradiction between README/spec and `ChooseDoor()`:**  
   `README.md` promises *"A wrong choice brings the masked passenger into the next carriage. The third encounter ends the journey."* In `LastTrain.cs:705–725`, however:
   - Walking **forward into an anomaly** increments `IgnoredAnomalies`, shows **no Shinigami**, and **still advances `beatIndex++`**! The player never experiences Exit-8 failure dread—they just mysteriously get Bad Ending 01 at the end even if they replied to Ibu.
   - The Shinigami *only* appears if you make the reverse mistake (stepping **back in a normal car**) twice (`LoopCount % 2 == 0`), or walk too close to the front door in Car 07. Most normal players finish their first run barely seeing the Shinigami at all!
4. **Transition latency breaks loop flow:**  
   Every correct door triggers `Cross()` (`TrainMemories.cs:502–538`): `2.24 s` gangway push + `0.62 s` fade-in + mandatory lock until `3.52 s` before skip (`6.75 s` auto) + `0.8 s` fade-out = **4.3–7.6 s per car** (~35–50 s of locked transitions in a 5-minute run). Walking the `12 m` aisle and turning back at `WalkSpeed = 1.52 m/s` adds another ~16 s.
5. **Turn-back settling hides evidence prematurely:**  
   `LastTrain.cs:588–599` resets `clockText`, `frontSignText`, and hides anomaly props when `settle > 0.65f`. While conceptually cool ("composure"), if a player turns early to double-check the rear door, props popping out of existence reads like a bug unless clearly framed as sensory relief.
6. **Mixed English / Indonesian copy whiplash:**  
   Menus, door prompts (`Step forward`), object labels (`Examine phone`), Beat 0–5 whispers (`"Almost past the river."`), and Ending 01 staff lines (`"Excuse me... final stop."`) are in **English**; meanwhile `hudCarText` (`GERBONG 01`), all inspection notes, all 7 `Reminders`, `DenialWhispers`, `loopLine`, Beat 5 conditional whisper (`"Ponselku di kursi..."`), and ending labels (`HAPPY ENDING · SEDANG`) are in **Indonesian**. This breaks immersion immediately.
7. **Under-used environmental real estate & opaque Secret Ending trigger:**  
   `TrainCarriage.cs:452–462` already authors 6 overhead `TransitPoster` frames with 5 route dots—currently static colored boxes. Meanwhile, Secret Ending 03 (`LoopCount >= 4 && Meetings >= 2`) has zero diegetic breadcrumb explaining *why* or *how* a player would deliberately step backward in normal cars four times.

### 1.3 *The Last Train*'s Unfair Advantage Over *The Exit 8*

We should double down on the four pillars *The Exit 8* cannot replicate:

| Unfair Advantage | Existing Codebase Asset | How We Weaponize It |
|---|---|---|
| **1. Emotional Anchor (Ibu & Homecoming)** | `Memories 01–07`, `Reunion.png`, Ibu's phone messages, `LyraEnding.wav` | Every anomaly is a manifestation of **overtime burnout, guilt, and microsleep**. Turning back isn't just winning a puzzle—it is refusing to let work swallow your life before you make it home. |
| **2. Embodied Protagonist** | `YunaLow.fbx`, `YunaExpression.cs` (`Blink`, `Relief`, breathing, head-glances, ponytail sway) | Yuna's eyelids droop as fatigue rises, her breathing quickens after a mistake, and her head subtly steals glances toward things *she* notices before the player fully registers them. |
| **3. Tactile Handheld Prop Inspection** | `BeginHoldProp()` / `LateUpdate()` in `TrainMemories.cs` (`PhoneGrip` socket + 3/4 portrait camera) | Players can pick up receipts, cups, coats, and Yuna's dying 4%-battery phone into her palm—unlocking **close-up micro-anomalies** impossible in Exit 8's non-interactive walk. |
| **4. 3-Tier Earned Ending Arc & Living Stalker** | `ShinigamiGaze.cs` (live pupil/head tracking + `Stare`/`Grin` blendshapes) + 3 distinct finales (`Exhausted`, `Home`, `Missing`) | Instead of one abrupt staircase exit, players earn three thematically linked outcomes—and the **Penjaga Gerbong (Shinigami)** evolves from an uncanny peripheral presence into the physical embodiment of the endless midnight shift. |

---

## 2. Gameplay Loop & Anomaly Polish (Exit-8 Grade)

### 2.1 Evolving from Fixed 7 Beats -> Hybrid Spine + Randomized Anomaly Deck

Keep the **7-car finite journey** (5–7 minutes per run, matching D-001) so the story keeps its tight pacing and emotional crescendo, while replacing the hardcoded `CreateBeats()` array with a **Hybrid Spine + Curated Anomaly Deck**.

#### Run Structure (7 Cars: `STOP 1/7` -> `STOP 7/7`)

| Car Slot | First Playthrough (`RunsCompleted == 0`) | Repeat Playthroughs (`RunsCompleted >= 1`) | Emotional / Narrative Anchor |
|---|---|---|---|
| **Car 01** | **Guaranteed Clean Baseline** (no anomaly; rear door locked). Establishes every visual/audio anchor + diegetic rules. | **Guaranteed Clean Baseline** (faster intro; skips teaching whisper). | Boarding after overtime (`23:42`). |
| **Car 02** | **Curated First Anomaly** (Tier 1–2 obvious pick, e.g., `A06 · Impossible Clock 25:60` + duplicate receipt). One subtle turn-back whisper if player passes `z > -1.0`. | **Randomized** (60% Anomaly / 40% Normal; draws from Tier 1–2 deck). | First hairline crack in reality. |
| **Car 03** | **Randomized** (50% Normal / 50% Tier 1 Subtle or Tier 2 Medium). | **Randomized** (50% Normal / 50% Tier 1–2). | Routine vs paranoia sets in. |
| **Car 04** | **Randomized** (Tier 2 Medium anomaly guaranteed if Car 03 was Normal, else 55% Anomaly). | **Randomized** (60% Anomaly, Tier 1–3). | Office burnout bleeds into the train. |
| **Car 05** | **Randomized** (Tier 2–3; if Car 03 & 04 were both anomalies, guaranteed Normal breather). | **Randomized** (60% Anomaly, Tier 2–3). | Exhaustion & temporal drift. |
| **Car 06** | **Story Anchor Car (Phone Appears on Right Bay 4):** Can be **Normal (60%) or Subtle Anomaly (40%)**! Phone is always inspectable so Ibu's message & Reply choice are never missed, even on an anomaly roll. | **Story Anchor Car (Phone Appears):** 50% Normal / 50% Subtle-or-Medium Anomaly. | Ibu's unread message (`23:54`). The heart of the choice. |
| **Car 07** | **Climax Car (`Final Approach`):** 75% Tier 3 Climax Anomaly (Self-Presence / Shinigami Apparition / Dead Station) or 25% Uncanny-Clean False-Calm Normal (on replays only, keeping Car 07 genuinely nerve-wracking!). | **Climax Car:** Drawn from Tier 3 pool (or 25% eerily clean Normal). | Threshold between depot death, homecoming, or `CAR 00`. |

**Deck Rules (Guaranteeing Exit-8 Tension & Zero Dead Runs):**
- Every 7-car run guarantees **at least 3 Anomalies and at least 2 Normal cars** (excluding Car 01 baseline).
- **Anti-Repeat Memory (`LastTrain.SeenAnomalies` in `PlayerPrefs`):** The deck prioritizes anomalies the player has *not yet seen* across runs, ensuring Runs 1, 2, and 3 feel fresh while hunting all 3 endings.
- **No Global Spoiler Effects:** `patina` oxidation, window `_Fracture`, and random strap jitter are **removed from automatic anomaly triggers**! They now fire **only** when (a) a specific anomaly explicitly owns that visual, (b) `IgnoredAnomalies >= 2` (exhaustion bleed), or (c) `LoopCount >= 2` (approaching `CAR 00`).

---

### 2.2 The 16-Anomaly Catalog (Subtle / Medium / Unsettling)

Every anomaly below is tailored specifically to *The Last Train*'s **overtime burnout & homecoming** theme, obeys **zero strobe / zero gore / muted-legible**, and builds directly on existing scene objects in `TrainCarriage.cs`, `TrainAtmosphere.cs`, `TrainHaunting.cs`, and `TrainMemories.cs`.

#### Tier 1 — Subtle (Forces Genuine Exit-8 Scanning; Single-Channel Tells)

| ID | Name | Thematic Tie | Exact Scene Tell (Visual + Audio) | Muted-Legible? | Primary File Hook |
|---|---|---|---|---|---|
| **A01** | **Duplicate Receipt** | Repeating the same tired errand | Second identical folded receipt sits beside the baseline receipt on right bay 2 (`z = -2.36`). Inspecting shows identical `No. 0417 / 23:36` (`"Aku hanya membeli satu."`). No other car change! | Yes (visual + inspect) | `LastTrain.cs`, `TrainCarriage.cs` |
| **A02** | **Dead Hand Straps** | Stagnant exhaustion | While the train moves normally (`+0.95`), **all 14 hand straps hang dead-still** at `0°`—except **one strap** (right bay 3, `HandStrap_1_4`) swinging steadily against the train's momentum as if an invisible hand just let go. | Yes (motion contrast) | `TrainAtmosphere.cs` |
| **A03** | **Backward Route Map** | Losing your way home | Overhead `TransitPoster` LEDs invert: the progress dots light up **right-to-left** (moving away from `RUMAH` back toward `KANTOR`), and the glowing route bar shifts from warm gold to flat cold grey. | Yes (signage) | `TrainCarriage.cs`, `TrainAtmosphere.cs` |
| **A04** | **Wrong Car Number** | Disorientation | Front bulkhead plate reads `CAR 09` (or repeats the *exact previous car number*, e.g. `CAR 03` again) while `clockText` quietly drops one minute behind the prior car. | Yes (text observation) | `LastTrain.cs` |
| **A05** | **Silent Footsteps / Delayed Heel** | Dissociation | Yuna's own footsteps gain a crisp `0.24 s` second heel-click (`otherHeel`) behind her—*paired with a visual tell for muted players*: subtle dust motes (`dustParticles`) drift **backward** from front to rear instead of gently floating. | Yes (dust drift + audio) | `LastTrain.cs`, `TrainAtmosphere.cs` |

#### Tier 2 — Medium (Unmistakable Once Spotted; Overtime & Domestic Guilt)

| ID | Name | Thematic Tie | Exact Scene Tell (Visual + Audio) | Muted-Legible? | Primary File Hook |
|---|---|---|---|---|---|
| **A06** | **Impossible Clock & Reverse Skyline** *(Curated Run-1 Beat 1)* | Time collapsing after midnight | Clock reads `25:60`; 3D city poles and buildings drift slowly backward (`travelSpeed = -0.35`); `citySweepLight` sweeps rear-to-front. | Yes | `LastTrain.cs`, `TrainAtmosphere.cs` |
| **A07** | **Overtime Coffee Row** | Endless late shifts | Four identical paper coffee cups (`cupRow`) lined in military precision on left bay 2–3; right overhead lamps (`dimmedLamps`) shift to sickly office-fluorescent green-grey (`#7d8a84`); steady 120 Hz ballast hum (`humClip`). Inspecting shows timestamps `19:00 / 20:00 / 21:00 / 22:00`. | Yes | `LastTrain.cs`, `TrainMemories.cs` |
| **A08** | **OVERTIME Bulkhead** | Work refusing to release you | Front sign swaps `EXIT` -> `OVERTIME` (or `LEMBUR` in ID mode); clock silently ticks backward (`23:42 -> 23:41 -> 23:40`) every `2.5 s`; exterior city lights go almost dark (`travelSpeed = 0.08`). | Yes | `LastTrain.cs` |
| **A09** | **Impossible Station Name** | Commuter dread | Overhead `TransitPoster` LED ticker / front sign replaces destination with `STASIUN 00:00` or `KANTOR (ULANG)` while `cityNearProps` catenary poles vanish—leaving only dark viaduct walls stretching endlessly. | Yes | `TrainCarriage.cs`, `TrainAtmosphere.cs` |
| **A10** | **Left-Behind Coat (Early)** | Forgetting yourself | Yuna's own folded coat + brass house key (`coatProp`) sits already placed on right bay 4 (`z = 4.04`) in a mid-run car, *even though she hasn't sat down*. Inspecting triggers: `"Kunci rumah di sakuku... kenapa mantel ini sudah di sini?"` | Yes | `LastTrain.cs`, `TrainMemories.cs` |
| **A11** | **Unattended Shoes / Passenger Trace** | Someone who never got off | A neat pair of dark commuter shoes (or a forgotten wet umbrella / folded newspaper—lightweight primitive prop on left bay 4 floor) sits beneath an empty seat with the seat cushion faintly indented/darkened and a single overhead lamp off directly above it. | Yes | `TrainCarriage.cs`, `LastTrain.cs` |

#### Tier 3 — Unsettling (Late-Car Climax & Shinigami Micro-Sightings; Zero Jump Scares)

| ID | Name | Thematic Tie | Exact Scene Tell (Visual + Audio) | Muted-Legible? | Primary File Hook |
|---|---|---|---|---|---|
| **A12** | **Window Reflection / Platform Watcher** | Being watched on the late line | The exterior 3D city freezes into a dim empty platform wall outside the right windows; the **Shinigami** stands motionless *outside* the glass (`x = 2.15, z = 2.6`) with `ShinigamiGaze` silently tracking Yuna as she walks past. Turning back moves him out of sight. | Yes (pure visual chill) | `TrainHaunting.cs`, `ShinigamiGaze.cs`, `LastTrain.cs` |
| **A13** | **The Doorway Lean (Car 07 Signature)** | Death waiting at the terminal | Train slows to dead stillness (`travelSpeed = 0`, `trainVolume = 0.04`). Clock corrupts (`--:--` -> `0#:!8` -> `*(#$%`) as Yuna walks past `z = 1.0`. The Shinigami slowly leans out from behind the front-left jamb (`z = 6.49`) with `Stare` blendshape ramping up. | Yes | `TrainMemories.cs`, `ShinigamiGaze.cs` |
| **A14** | **The Already-Sent Phone** | Losing agency / microsleep | Yuna's phone lies face-up and glowing on bay 4 (`z = 4.8`) with a faint chime every `4.5 s`. If inspected, the chat shows an unsent/corrupted draft Yuna never typed: `"Bu, aku tidak jadi pulang. Keretanya belum berhenti."` | Yes (inspect + glow) | `TrainMemories.cs`, `TrainAtmosphere.cs` |
| **A15** | **Seated Across the Gangway** | The car ahead is wrong | Front door inset window (`DoorLeaf` glass cutout or subtle gangway reveal) shows the **Shinigami standing dead-center** beyond the closed glass (`z = 8.4`) with glowing golden pupils (`Shinigami Pupil Glow`), completely still until Yuna approaches within `3.5 m`, when its head tilts 12° toward her. | Yes | `TrainHaunting.cs`, `ShinigamiGaze.cs` |
| **A16** | **Corrosion Crawl (Memory Fracture)** | Exhaustion eating reality | The carriage looks normal at `z = -5.25`, then as Yuna crosses mid-aisle (`z > -0.5`), `patina` oxidation and `_Fracture` skyline banding smoothly creep forward from the front bulkhead (`Wear` ramps `0 -> 0.85`), accompanied by rail pitch dipping from `1.0` to `0.86`. | Yes | `TrainMemories.cs`, `LastTrain.cs` |

> **Why this 16-anomaly pool beats generic horror:** Not one anomaly relies on blood, loud bangs, or flashing screens. Every single one is an authentic late-night commuter experience twisted by 14-hour-shift exhaustion—and 11 of the 16 require **zero new 3D models**, only smart scripting of existing carriage modules, lights, straps, posters, props, and the Tripo Shinigami rig.

---

### 2.3 Fixing the Wrong-Door Rule (Unifying Exit-8 Tension + 3 Endings)

Right now, walking forward into an anomaly feels consequence-free during gameplay and hides the Shinigami. Let's make the door contract **100% honest, tense, and readable**:

| Player Choice | What Happens Immediately | Run State Impact | Thematic Meaning |
|---|---|---|---|
| **Normal + Front Door (Correct)** | Clean door slide -> crisp passage -> **Memory Still** (auto-advances or skippable) -> **Advances to next car** (`Stop +1`). | `confusionLevel = 0`, `Streak++`. | You stayed awake and moved closer to home. |
| **Anomaly + Rear Door (Correct)** | Door opens calmly -> Yuna's posture/expression relaxes (`Relief`) -> **Memory Still** -> **Advances to next car** (`Stop +1`). | `confusionLevel = 0`, `Streak++`. | You trusted your instincts and refused to walk into burnout's trap. |
| **Anomaly + Front Door (Missed Anomaly — Exit-8 Mistake)** | Door slides open into the **dark gangway with the Shinigami standing closer each time** (`Meetings++`, silent tracking gaze, low sub-bass thud—no jumpscare screech). Fade -> **You are pushed back to the same car (or dropped 1 stop back on Hard/Repeat feel, capped so you never endlessly loop)**. | `IgnoredAnomalies++`, `Meetings++`, `confusionLevel = min(2, +1)`. After the retry, a **fresh anomaly or clean roll** replaces the car so you can't just blindly press back without checking! | Ignoring red flags lets exhaustion catch up to you. On **3rd meeting (`Meetings >= 3`)** if you haven't reached home -> triggers **Ending 03 (`Hilang / Car 00`)** *or* if you finish all 7 cars with `IgnoredAnomalies >= 2` (or without replying to Ibu) -> **Ending 01 (`Exhausted`)**. |
| **Normal + Rear Door (False Alarm / Refusal)** | Door opens to a cold, empty repeating car; `CAR` sign flickers subtly toward `CAR 00`. **Does not advance** (`beatIndex` stays). On the 2nd & 3rd false turn-back, the Shinigami watches from the far car. | `LoopCount++`, `confusionLevel = min(2, +1)`. Reaching `LoopCount == 3` shifts the carriage into **`CAR 00` (The Midnight Car)**—unlocking the deliberate path to **Secret Ending 03**! | Doubting reality or refusing to go forward traps you in `00:00`. |

**Why this fixes everything at once:**
1. **Matches `README.md` & Exit-8 muscle memory:** Missing an anomaly *actually hurts* and reveals the Shinigami immediately—giving every single door choice real stomach-drop stakes!
2. **Fixes the Replay Exploit:** When you fail an anomaly and retry that stop, rolling a fresh card from the deck prevents mindless trial-and-error.
3. **Makes all 3 endings intuitive and earnable:**
   - **Ending 02 (`Pulang` / Happy):** Reach Stop 7 cleanly (`IgnoredAnomalies == 0`) **AND** reply to Ibu on the phone.
   - **Ending 01 (`Perhentian Terakhir` / Bad):** Reach Stop 7 having **ignored anomalies (`IgnoredAnomalies >= 1`)** *OR* **never replying to Ibu**. *(Note: forgiving 0 mistakes vs 1 mistake—recommend requiring `IgnoredAnomalies == 0` OR giving a "Grace" where 1 caught retry still lets you survive if you replied, while `IgnoredAnomalies >= 2` or `!Replied` guarantees Exhausted. Let's make the rule crystal-clear: **Reply + ≤1 missed anomaly = Home; No Reply OR ≥2 missed anomalies = Exhausted**—fair for first-time players while still rewarding mastery!)*
   - **Ending 03 (`Hilang di Jam 00:00` / Secret):** Triggered either by **(a) 3rd direct Shinigami encounter (`Meetings >= 3`)**, OR **(b) deliberately entering `CAR 00` by turning back 3 times on coherent cars** and walking into the Shinigami's open doorway at `00:00`.

---

### 2.4 Pacing, Game Feel & Diegetic Feedback Upgrades

1. **Snappier Locomotion & Camera Turn-Back (`LastTrain.cs`):**
   - Raise `WalkSpeed` from `1.52f` -> `1.88f` m/s (`ConfusedWalkSpeed` `1.58f`), cutting a one-way aisle walk from `7.9 s` to `6.3 s`.
   - Add optional **Brisk Walk (`Left Shift` / `Gamepad Left Trigger` or `B`)** at `2.35 m/s` (gentle brisk pace, never a cartoon sprint; disabled during high confusion `>= 2` so exhaustion feels physical!).
   - Speed up rear camera transition `cameraTransition` from `0.55 s` -> `0.38 s` (`0.20 s` Reduced Motion) and tighten `FaceBackHold` from `0.45 s` -> `0.28 s` so turning around feels responsive instead of sticky.
2. **Keep Evidence Readable While Turning Back:**
   - Modify `LastTrain.cs:588–599`: when Yuna faces `-Z` (`settle -> 1`), **keep audio/lighting/vignette relief** (hum softens, light warms slightly, Yuna's `Relief` expression rises, composure audio sigh plays), **but do NOT vanish props or reset the clock/sign text** unless it is specifically a Tier 3 mirage anomaly (`A13`/`A16`). That preserves composure feel while letting players double-check their decision without confusion.
3. **Snappy Door Transitions (`TrainMemories.cs:502–538`):**
   - **First Run (`RunsCompleted == 0`):** Gangway push `1.55 s` -> Memory fades in at `1.55 s` -> Skippable with `E / A` after `2.35 s` (auto-advance at `5.2 s`). Add a subtle bottom-right prompt `E / Continue` once skippable so players know they aren't trapped.
   - **Repeat Runs (`RunsCompleted >= 1`):** Skippable as soon as the memory settles (`1.35 s`), or allow a pause/menu toggle **"Quick Transitions"** for Exit-8 speedrunners hunting Endings 02 & 03!
4. **Diegetic Progress Board (Our Answer to *Exit 8*'s Yellow Sign):**
   - **Overhead Route Map (`TransitPoster_{side}_{bay}`):** Upgrade the 6 existing luggage-rack strips into a clean world-space LED strip showing 7 stations (`KANTOR ●—●—●—○—○—○—○ RUMAH`). Each completed stop advances the warm amber LED (`#e5c98a`) by one node. When `LoopCount >= 3`, all 7 LEDs turn dim lavender-grey and read `00:00`.
   - **Bulkhead Stop Counter (`carNumberText`):** Enlarge slightly and align cleanly beside the clock: `CAR 01 / 07` -> `CAR 07 / 07` (and `CAR 00 / ??` in the Midnight Loop). Remove redundant HUD duplication by keeping `hudCarGroup` ultra-minimal (fade in for `2.5 s` on entering each new car, then fade out to `0` so the viewport stays cinema-clean!).
   - **Car 01 Diegetic Rules Plaque:** Place a small, understated transit notice mounted beside the rear entrance jamb on Car 01 (only visible as you start or look back):
     - *ID:* `LAYANAN TERAKHIR · Jika gerbong terasa biasa, lanjut ke depan. Jika ada yang janggal, berbaliklah.`
     - *EN:* `LAST SERVICE · If the carriage is ordinary, step forward. If anything is wrong, turn back.`
5. **Layered Audio Dread (Zero Jump Scares, 100% Muted-Safe):**
   - **Layer 1 (Baseline):** Warm rhythmic rail clack (`Train.wav`, steady `pitch = 1.0`).
   - **Layer 2 (Tension / Confusion):** Low-pass filter or subtle `-0.04` pitch drop on `trainAudio` + faint rhythmic cabin air/vent drone when `confusionLevel >= 1`.
   - **Layer 3 (Anomaly Signature):** Only the active anomaly's own sound plays (120 Hz office ballast on `A07`, delayed heel on `A05`, distant terminal chime on `A13`/`A14`, complete rail drop-out on `A12`/`A15`).
   - **Layer 4 (Subtle Confirmation):** Correct door = crisp pneumatic latch + warm soft chime (`0.18` vol); Wrong door = heavy muffled latch (`pitch = 0.76`) + low hollow resonance (`0.22` vol) when the Shinigami appears.
   - **Subtle Visual Mirror for Muted Play:** Every audio shift pairs with a visual cue (lamp warmth, dust drift, `YunaExpression` breathing rate, subtle vignette shift) so muted players never miss a single anomaly.

---

## 3. Story & Emotional Arc Polish

### 3.1 Language Consistency Directive (Fixing EN/ID Whiplash)

Right now the game alternates erratically between Indonesian and English—even inside a single screen (`"HAPPY ENDING · SEDANG"`, `"Examine phone"` -> `"Terkirim"`).

**Recommended Solution (P0):** Ship with **clean unified language** via a single lightweight `GameLanguage` toggle (`Bahasa Indonesia` default — since Ibu's iconic verbatim line `"Yuna, kamu di mana? Kamu nggak pulang hari ini?"` and the memories are emotionally sharpest in Indonesian — with **full English parity** toggleable in Main Menu / Pause).
- **Diegetic Exception Allowed:** Standard commuter bulkhead signage (`EXIT`, `CAR 01`) may remain universal transit English (matching real Jakarta KRL/MRT bilingual signage), while **every UI button, prompt, whisper, inspection note, memory caption, staff cue, and ending card** strictly matches the active language!

### 3.2 Sharpening Yuna's Arc & Ibu's Evolving Message Thread

Right now, Yuna's phone only appears at the very end (Car 06/07) with a single line. Giving the phone a **4-message chronological thread** transforms it from a binary switch into a gut-punching record of a daughter who kept working past every promise to come home:

| Timestamp | Sender | Indonesian (Primary) | English (Parity) | Story Function |
|---|---|---|---|---|
| `19:45` | **Ibu** | *"Yuna, jadi pulang makan malam?"* | *"Yuna, are you making it home for dinner?"* | Establishes the ordinary evening she missed. |
| `21:18` | **Yuna** *(draft / sent)* | *"Bentar lagi Bu, revisi terakhir."* | *"Almost done, Mom. One last revision."* | Shows the familiar lie of overtime. |
| `23:39` | **Ibu** | *"Ibu bungkuskan lauknya. Hangatkan sebentar, ya."* | *"I wrapped your dinner. Just heat it up when you get in."* | Quiet unconditional love—no scolding, which hurts more. |
| `23:54` | **Ibu** *(Car 06–07)* | *"Kalau sudah dekat, kabari Ibu. Pintu belum dikunci."* | *"Text me when you're close. I left the door unlocked."* | Triggers the player's **Reply** choice (`R / X`). |
| *(If Replied)* | **Yuna -> Ibu** | *"Bu, aku pulang. Tunggu aku."* -> **Ibu:** *"Ibu tunggu di depan pintu."* | *"Mom, I'm coming home. Wait for me."* -> **Mom:** *"I'll be by the door."* | Locks in emotional hope; shifts Yuna's `Relief` expression. |
| *(Ending 01 Only · `00:18`)* | **Ibu** *(verbatim)* | **`Yuna, kamu di mana? Kamu nggak pulang hari ini?`** | **`Yuna, kamu di mana? Kamu nggak pulang hari ini?`** *(keep iconic ID or localized subtitle underneath)* | Delivered in total silence beside her slack hand. Devastating. |

### 3.3 Tightening the 7 Homecoming Memories (Zero Bloat, Rising Arc)

The 7 monochrome stills (`Memory01.png`–`Memory07.png`) are already great—their captions should map onto a clear emotional arc from **childhood warmth -> quiet sacrifice -> the threshold of home**:

| # | Image Beat | Indonesian (Tightened) | English (Tightened) |
|---|---|---|---|
| **01** | Bento | *"Ibu selalu menyelipkan telur dadar di bawah nasi."* | *"Mom always hid an omelette under the rice."* |
| **02** | Small umbrella | *"Payungnya kekecilan. Kami tetap tertawa sampai rumah."* | *"The umbrella was too small. We laughed all the way home."* |
| **03** | Bridge sky | *"Di jembatan itu, kami menebak warna langit esok."* | *"On that bridge, we used to guess tomorrow's sky."* |
| **04** | Two mugs | *"Katanya mau tidur duluan. Tapi selalu ada dua cangkir."* | *"She said she'd sleep early. There were always two mugs."* |
| **05** | Sewing sleeve | *"Ibu menjahit lenganku sambil aku masih memakainya."* | *"She mended my sleeve while I was still wearing it."* |
| **06** | Blurry wallpaper | *"Fotonya buram. Ibu tetap menjadikannya layar ponsel."* | *"The photo was blurry. She kept it on her lock screen anyway."* |
| **07** | Open doorway | *"Belum sempat mengetuk, pintu sudah terbuka."* | *"Before I could knock, the door was already open."* |

### 3.4 Tightening Whispers, Inspection Notes & Environmental Copy

Keep total readable text per playthrough **under 220 words**. Cut explanatory filler; trust concrete details.

- **Main Menu Subtitle:**
  - *ID:* `Kereta terakhir malam ini. Jangan sampai tertidur.`
  - *EN:* `Last service tonight. Don't fall asleep before your stop.`
- **Contextual Prompts:**
  - *ID:* `E / Melangkah maju` · `E / Berbalik` · `E / Periksa [struk / kopi / ponsel / mantel]`
  - *EN:* `E / Step forward` · `E / Turn back` · `E / Examine [receipt / coffee / phone / coat]`
- **Whispers (Sparse—Max 3–4 per clean run):**
  - Car 01: *ID:* `"Kereta terakhir. Tahan sebentar lagi."` / *EN:* `"Last train. Just stay awake."`
  - First Anomaly (Run 1 only, past `z > -1.0`): *ID:* `"Ada yang janggal. Jangan maju—berbaliklah."` / *EN:* `"Something's wrong. Don't walk into it—turn back."`
  - Car 06 (Phone untouched): *ID:* `"Ponselku di kursi. Ibu masih menunggu."` / *EN:* `"My phone's on the seat. Mom is still waiting."`
  - Missed Anomaly Retry: *ID:* `"Aku terlalu lelah... tadi aku melewatkan sesuatu."` / *EN:* `"Too tired... I walked right past something."`
  - Normal Turn-Back (Loop 1 -> 2 -> 3):
    1. `"Gerbong ini... bukankah tadi tidak ada yang salah?"`
    2. `"Sosok di balik pintu itu menatapku. Jamnya mendekati 00:00."`
    3. `"CAR 00. Kereta ini tidak lagi menuju rumah."`
- **Prop Inspection Notes (Tactile & Thematic):**
  - **Normal Receipt:** `No. 0417 · 23:36 — Dua roti kacang merah. Satu untuk Ibu.`
  - **Anomaly Receipt (`A01`):** `No. 0417 · 23:36 — Nomor dan detiknya persis sama. Aku hanya beli satu.`
  - **Coffee Cups (`A07`):** `Yuna · 19:00 / 20:00 / 21:00 / 22:00 — Empat gelas dingin. Semuanya namaku.`
  - **Folded Coat (`A10`/`A13`):** `Kunci rumah masih di saku. Kenapa mantelku sudah duduk di sini?`
  - **Unattended Shoes (`A11`):** `Sepatu kerja hitam, rapi di bawah kursi. Tidak ada orangnya.`

### 3.5 Polishing All 3 Endings for Maximum Payoff

| Ending | Thematic Identity | Current Gap | Concrete Polish Upgrade |
|---|---|---|---|
| **01 · Perhentian Terakhir** *(Final Stop / Exhausted)* | **Burnout wins.** You pushed through the red flags—or never answered the person waiting for you. | Staff lines are in English while Ibu's final message is Indonesian; pacing is already strong. | Match staff subtitle language (`"Permisi, Mbak... stasiun terakhir."` / `"Kontrol. Gerbong tujuh. Penumpangnya tidak bernapas."` in ID mode; keep existing EN lines in EN mode). Hold **total silence** for `6.5 s` on Ibu's lock screen—untouched, perfection. |
| **02 · Pulang** *(Home / Happy)* | **Presence wins.** You stayed lucid, rejected work's illusions, and told Ibu you're coming. | Cuts straight from dark gangway to static `Reunion.png`; feels less cinematic than Ending 01's 3D shots. | Add a **2.5 s 3D prelude shot** before `Reunion.png`: front doors open onto warm dawn/station amber (`#EAC49B`, repurposing `endingLight`), rail hum dissolves into `LyraEnding.wav`, camera gently orbits to Yuna's 3/4 profile as `YunaExpression` ramps `Relief = 100` with a soft exhale—*then* cross-fade to full-color `Reunion.png` (`"Bu, aku pulang."` -> `"Selamat pulang, Yuna."`). |
| **03 · Gerbong 00** *(Midnight Loop / Secret)* | **Refusal / The Shinigami's quiet.** You turned away from ordinary nights until midnight claimed you. | Currently requires blind backtracking 4+ times with no clue; feels hidden like a cheat code. | Give it an **earned mystery arc**: (1) Turning back 3× on normal cars transforms the car into **`CAR 00`** (`00:00` clock, still exterior, silent dust, subtle `patina`). (2) Reaching `Meetings >= 3` *or* stepping through `CAR 00`'s open front doorway triggers the chilling Shinigami close-up gaze (`ShinigamiGaze.SetLoom(true)`) -> empty train gliding forever at `00:00` -> Yuna's phone left on the seat displaying `00:00 · Tidak ada layanan` -> crisp 2-line epitaph (`"Pukul 00:00. Kereta terakhir tidak pernah sampai."` / `"Satu kursi kosong. Ponselnya masih menyala."`). Add a subtle hint on the `Finished` screen after unlocking Ending 01 or 02: *"Apa yang terjadi jika kamu berbalik saat semuanya baik-baik saja?"* |

---

## 4. Prioritized Implementation Roadmap (P0 / P1 / P2)

> **Coordination Rule for Parallel Agents:** Every runtime change must keep `TrainPlaytest.cs` smoke tests green (preserve existing serialized field names on `LastTrain` or add defaults/Fallbacks; support a deterministic `seededRun` / `fixedOrderForQA` flag so automated playtests remain reproducible!).

### P0 — Must-Have Exit-8 Foundation (Highest Impact, Immediate Execution)

| Task | Target Files | Exact Data Structures / Code Changes | Acceptance Criteria |
|---|---|---|---|
| **P0.1 Decouple Global Spoiler Tells** | `TrainMemories.cs`, `TrainAtmosphere.cs`, `LastTrain.cs` | Add `bool enablePatina`, `bool enableWindowFracture`, `bool enableStrapAnomaly` flags to `Beat` / `AnomalyDefinition`. Gate `patina`, `_Fracture`, and `handStraps` anomaly sway on those per-anomaly flags (plus `LoopCount >= 3` / `IgnoredAnomalies >= 2`) instead of raw `Current.isAnomaly`. | On `A01 (Duplicate Receipt)` and `A07 (Coffee Row)`, walking in shows clean walls, intact skyline, and normal straps—anomaly must be discovered by actual observation. |
| **P0.2 Fix Wrong-Door & Shinigami Contract** | `LastTrain.cs`, `TrainMemories.cs` | In `ChooseDoor(bool isFront)`: when `Current.isAnomaly && isFront`, set `transitionAdvance = false` (do not silently skip the car!), increment `IgnoredAnomalies++`, trigger `ShowWatcherInDoor()` (`Meetings++`), and re-roll the current stop's car from the deck on retry. Reaching `Meetings >= 3` triggers `BeginLost()` (`Ending 03`). Keep `LoopCount >= 3` opening `CAR 00` for deliberate Ending 03 discovery. Update Ending 02 condition to `Replied && IgnoredAnomalies <= 1` (or `== 0` for strict mode). | Walking forward into an anomaly visibly reveals the Shinigami in the gangway, increments `Meetings`, and forces a fresh observation at that stop. Third meeting triggers Ending 03. Matches `README.md` 100%. |
| **P0.3 Hybrid Spine + Randomized Deck (First 10 Anomalies)** | `LastTrain.cs`, `TrainMemories.cs`, `TrainAtmosphere.cs` | Introduce `[Serializable] public enum AnomalyTier { Subtle, Medium, Unsettling }` and `AnomalyId` enum (`None, DuplicateReceipt, DeadHandStraps, BackwardRouteMap, WrongCarNumber, DelayedHeelDust, ImpossibleClock, OfficeCoffeeRow, OvertimeSign, ImpossibleStation, EarlyCoat, UnattendedShoes, WindowWatcher, DoorwayLean, AlreadySentPhone, GangwayStare, CorrosionCrawl`). Add `BuildRunBeats(int seed, bool isFirstRun)` preserving Car 01 baseline, Car 02 Run-1 guided anomaly, Car 06 phone anchor, Car 07 climax, and deck-shuffled middle stops with `PlayerPrefs` seen-history priority. Expose `bool useDeterministicQAOrder` for `TrainPlaytest.cs`. | Starting 3 consecutive runs produces distinct anomaly lineups on Cars 02–05 & 07 while never generating 0 anomalies or 6 straight anomalies. `TrainPlaytest` passes with deterministic flag. |
| **P0.4 Language Unification (ID Primary + EN Toggle)** | `LastTrain.cs`, `TrainMemories.cs`, `TrainUI.cs`, `TrainUIPolish.cs` | Create lightweight static `TrainCopy.cs` lookup table (`enum Lang { ID, EN }`, persisted in `PlayerPrefs`). Route all UI buttons, prompts, whispers, `Reminders`, inspection notes, staff subtitles, and ending cards through `TrainCopy.Get(key, lang)`. Add `Language / ID` toggle in Main Menu & Pause. | Zero mixed EN/ID strings in either language mode (only diegetic `EXIT` / `CAR` bulkhead signs remain universal). |
| **P0.5 Pacing, Locomotion & Turn-Back Polish** | `LastTrain.cs`, `TrainMemories.cs` | Increase `WalkSpeed = 1.88f`, add brisk walk (`Shift` / `LT`, `2.35f` when `confusionLevel < 2`), shorten `cameraTransition = 0.38f` (`0.20f` Reduced), shorten `FaceBackHold = 0.28f`. Keep props/clock visible during turn-back composure (only soften audio/wash/vignette). Reduce memory skip unlock to `2.35 s` (Run 1) / `1.35 s` (Replay) with subtle `E / Lanjut` hint. | Full 7-car clean run completes comfortably in **4.0–5.5 min**; turning back feels instant and never makes evidence vanish confusingly. |

### P1 — High-Impact Standout Polish (Makes It Beat *The Exit 8* Emotionally & Visually)

| Task | Target Files | Exact Data Structures / Code Changes | Acceptance Criteria |
|---|---|---|---|
| **P1.1 Diegetic 7-Stop Route Map & Car 01 Rules Plaque** | `TrainCarriage.cs`, `TrainAtmosphere.cs`, `TrainUIPolish.cs` | Upgrade the 6 `TransitPoster` strips into live 7-node LED arrays (`Renderer[][] routeNodes` + `Renderer[] routeBars` in `TrainAtmosphere`) reflecting `beatIndex` (`0..6`), inverting on `A03 (BackwardRouteMap)` and greying out on `CAR 00`. Add subtle Car 01 entrance notice plaque. Auto-fade top-left `hudCarGroup` after `2.5 s` per new car. | Player can read exact trip progress (`Stop 1..7`) purely from the carriage interior with HUD hidden. |
| **P1.2 Complete the 16-Anomaly Pool + Shinigami Micro-Sightings** | `TrainCarriage.cs`, `TrainHaunting.cs`, `ShinigamiGaze.cs`, `TrainAtmosphere.cs`, `LastTrain.cs` | Author lightweight primitive prop for `A11 (UnattendedShoes)`, window-outside anchor (`x = 2.15, z = 2.6`) for `A12 (WindowWatcher)`, closed-glass gangway anchor (`z = 8.4`) for `A15 (GangwayStare)`, and corrupted phone draft for `A14 (AlreadySentPhone)`. Add subtle `YunaExpression` glance hook toward active anomalies when within `2.4 m`. | All 16 anomalies trigger cleanly, stay 100% legible when muted, respect zero-strobe comfort rules, and add `< 8` draw calls total. |
| **P1.3 Evolving 4-Message Ibu Thread & Tactile Phone Polish** | `TrainMemories.cs`, `TrainAtmosphere.cs`, `TrainUI.cs` | Expand phone inspection card to display the scrollable/stacked 4-timestamp thread (`19:45`, `21:18`, `23:39`, `23:54`) with live `4%` battery bar. Allow phone inspection on Car 06 *even if Car 06 rolls a Subtle anomaly*, plus subtle soft vibration/glow cue so players naturally spot it. | Players consistently find Ibu's messages on Car 06 without a mandatory checklist blocking doors, and clearly understand the weight of pressing `R / Balas`. |
| **P1.4 Elevate Ending 02 (Home) & Ending 03 (`CAR 00`) Cinematics** | `TrainMemories.cs`, `LastTrain.cs`, `YunaExpression.cs` | Add a `2.5 s` warm-doorway 3D prelude shot with `Relief = 100` before `Reunion.png` on Ending 02. Add `CAR 00` visual state (`clock = 00:00`, `carNumberText = CAR 00`, silent dust, Shinigami doorway invitation) on `LoopCount >= 3` plus a subtle post-run mystery hint on the `Finished` screen once Ending 01 or 02 is unlocked. | All 3 endings feel equally crafted and discoverable without external guides. |

### P2 — Replayability & Streamer Polish (Post-Core Release)

| Task | Target Files | Exact Data Structures / Code Changes | Acceptance Criteria |
|---|---|---|---|
| **P2.1 Anomaly Field Log ("Catatan Gerbong" — Post-Clear)** | `TrainUI.cs`, `TrainMemories.cs` | After unlocking at least 1 ending, reveal a compact `Anomalies Seen: X/16` counter on the Main Menu / Finished screen (never shown during gameplay to protect immersion). | Motivates *Exit 8*-style 100% anomaly hunting across replays without cluttering the first playthrough. |
| **P2.2 Quick-Transitions & Muted Visual Cue Polish** | `LastTrain.cs`, `TrainUI.cs`, `TrainAtmosphere.cs` | Add `Quick Crossings` toggle (unlocked after Run 1) that shortens memory transitions to `1.0 s` for speedruns/ending hunts. Add subtle environmental dust/breath/lamp visual mirrors for every audio anomaly cue. | Repeat ending-hunt runs drop to a crisp ~2.5–3 min cadence; muted controller smoke test verifies 100% anomaly detectability. |
| **P2.3 Dynamic Audio Dread Mix Snapshots** | `TrainMix.cs`, `LastTrain.cs` | Wire the currently unused `AudioMixerSnapshot[] chapterMix` (`LastTrain.cs:61`) to smoothly crossfade between 4 snapshots: `Baseline`, `Suspicion`, `OfficeBleed`, and `MidnightVoid` (`>= 0.8 s` transitions, zero abrupt cuts). | Audio atmosphere breathes seamlessly between normal cars, anomalies, and turn-back relief. |

---

## 5. Summary of Design Guardrails (Non-Negotiables)

1. **Never sacrifice emotional stillness for cheap horror:** No jump-scare screeches, no flashing red lights, no camera shake, no blood. The Shinigami is scarier when it simply *stands still and tracks you with golden eyes* (`ShinigamiGaze.cs`).
2. **Never telegraph anomalies globally:** If every anomaly turns on wall patina and broken windows at spawn, observation dies. Let subtle cars look 99% normal until the player notices one wrong detail.
3. **Never let replayability dilute the story:** Car 01 (baseline), Car 06 (Ibu's phone), Car 07 (climax), and the 7 memories remain the unchanging emotional spine—randomization lives inside the anomalies between them.
4. **Keep `TrainPlaytest.cs` deterministic:** Always guard deck randomization behind a seedable/overrideable flag so automated Editor QA and WebGL verification stay 100% reliable.
