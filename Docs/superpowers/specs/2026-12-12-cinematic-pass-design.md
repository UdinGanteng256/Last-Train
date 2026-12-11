# The Last Train cinematic pass

## Intent

The player leaves sad, more aware of what they keep postponing, and motivated to reach out. The four-carriage-memory loop remains the playable foundation. The last door opens to sunrise and one small commitment Yuna can act on. The gameplay milestone remains Unity Editor Play Mode, with the verified `90972c5` snapshot available throughout.

## Story and sound

The story contributor proposed ordinary details that gradually reveal how Yuna was loved. Use the ticket, photograph, phone, and final door already in the scene. Proposed English text and subtitle meanings are below. Yuna speaks her lines in understated Japanese. An English text setting or English subtitles make every essential beat readable. Use a licensed stock adult voice, with no reference-person voice cloning.

| Phase | Player reads | Yuna’s line / English subtitle |
|---|---|---|
| Awakening | “Last spring. On the back, in Mom’s handwriting: Keep this side dry.” | “I meant to come home.” |
| Familiarity | “A crease runs through the photograph. I’m squinting. Mom’s still holding the bento bag.” | “You always got there first.” |
| Denial | “Take your time. When you get home, send me ‘I’m home.’ That’s enough.” | “I thought I had more time.” |
| Acceptance | The final door slides open and the warming window light reaches her face. | “When I get home, I’ll call someone I miss.” |

The recurring cue is a soft double chime during each memory reveal. The gap and decay between the taps lengthen as the mood changes. At Acceptance, the final chime leaves room for the last line, followed by a little silence and a short instrumental phrase. Readable subtitles stay paired to speech and are available with audio muted. Inspect, continue, chapter fades and credits stay operable through the existing controls regardless of voice playback. Replay returns voice, ambience, window time and UI to their opening states.

Use ElevenLabs for three short sound treatments (rail ambience, chime and door) and the four Yuna lines after approval. Reuse the current audio for any cue that fails the quiet listening test. The user will generate BGM in Gemini Lyra using the supplied prompt. Keep the existing original Unity score available for timing until the user provides the track. Mix the user’s track to preserve space for the Japanese voice. Generated assets on the free account are Editor-playtest assets until distribution rights are established. Keep API credentials outside the project and track actual usage when provider responses make it available.

## Yuna

Use the original supplied sheet as the identity reference. Prepare isolated neutral full-body views with aligned proportions before a single Tripo multiview generation. Target 15,000–25,000 triangles, up to three material slots, and textures at 2K or below. Keep the high silver ponytail and straight fringe, lavender eyes and ribbed turtleneck, dark skirt with side slit, thigh-high stockings, buckled boots and small earring. Keep anime proportions. Grounding comes from material response, close-up fabric detail and scene lighting.

Use Agy's Nano Banana 3 for aligned source views if needed and for restrained texture references. Transfer texture edits onto Tripo's UVs only when they preserve seams, face landmarks, and existing atlas alignment. Character albedo stays free of baked cinematic shadows. Use neutral side-by-side comparisons and a separate Unity asset slot until the model and animations pass mesh, UV, foot-contact, and face/silhouette checks. Rig and use idle, walk and inspect; pursue a single targeted correction if warranted, with the existing rigged model available during integration. The authorized Tripo ceiling is 600 Studio credits. Use existing Nano Banana quota and avoid subscription changes.

## Carriage motion, camera and UI

Make forward travel apparent through at least two exterior layers. Near lamps, tunnel columns or foreground silhouettes move toward the rear of the carriage faster than distant city lights or horizon. Keep the interior and movement collisions stationary. Give each phase its own light temperature and exterior density, then make the skyline open at dawn. Use a reusable shader or mesh strips, keeping render cost close to the existing carriage. Treat turn, latch, voice, transition and chime as quiet and timed feedback cues. Use eased camera/UI movement and a reduce-motion option that keeps gameplay readable.

Use FigCraft CLI for an editable design and exports. The timestamp and restrained signage establish the visual vocabulary. Prioritize the main menu, prompts, memory and subtitle layout, pause settings, and ending card. Implement the interface as live Unity controls and text. Preserve keyboard and mouse navigation, add a visible controller focus state and reliable return from subpanels, maintain safe margins, and check subtitle contrast against both night and dawn. Use small directional transitions for feedback with an accessible reduced-motion path.

## Baseline QA findings to address

- Unity currently serializes the exterior renderer with an empty material slot after re-authoring. Keep the asset returned by the material helper, validate the slot after a second authoring pass, and integrate the travel offset over time so speed changes preserve parallax continuity.
- Check the final camera path against aisle poles. Hide the interaction marker during memories, transitions, and the ending. Give the sunrise a visible effect on Yuna and the vestibule.
- Keep the photo, its caption, and the subtitles on separate readable areas. Test an explicit focus indicator and confirm that activating a focused menu button runs its own action.
- Capture the menu before boarding. In the baseline, both PNGs labeled Menu and Awakening show gameplay. The baseline reviewer inspected captures and code and simulated the player journey without a live controller session.

## Acceptance

- The new character resembles the supplied sheet in front, side, and gameplay views and can idle, walk, inspect, and replay without obvious clipping or lost materials.
- A fresh player in Unity can follow ticket, photograph, phone and final door without explanation. The last spoken line is readable with audio muted.
- Window cues clearly suggest forward travel at normal camera distance. The player can pause or use reduced motion without a state or readability regression.
- FigCraft design is editable and the Unity UI remains legible at 1280 × 720 and 1920 × 1080. Keyboard, mouse and controller focus reach essential controls.
- Run the complete Editor smoke test, then have Gemini 4 Neon medium simulate a fresh player and distinguish live input from automated checks and inspection. Record actual images, audio rights/usage and Unity results.
- Keep Web export outside this milestone.

## Approved production additions

Awakening is confusion and isolation with blue light and dominant rails. Familiarity is warmth and nostalgia through the photo. Denial is regret and loneliness with dark windows, sparse sound and Yuna's line. Acceptance is hope and resolution with the first daylight on her face. Preserve ambiguity about what happened to her mother.

At the last door, show Yuna holding the existing phone and wait on a single Reach out action. The 15-second cinematic reserve is divided into decision (0–4), voice and expression (4–9), and an open doorway and player-controlled departure (9–15). The hold and departure can extend for the player. Reveal “Not everything can wait until tomorrow.” on black and then the title. Use a reusable establishing shot, exploration camera, object insert, and one close-up in Acceptance.

Apply restrained idle breathing, automatic blinking, interaction look direction, bone-driven ponytail and earring motion, and reliable heel contact where the rig permits. Limit extra expressions to neutral, melancholic, and relieved. Use framing and body language when facial geometry cannot support a clean deformation. Use chapter-based mixing and voice ducking. The FigCraft menu uses Japanese cinematic minimalism, live Unity text and focus, and the existing train as its backdrop.
