# The Last Train

After another night of overtime, Yuna boards the last train home. The next carriage looks familiar. How sure are you that everything is where it should be?

## Play in Unity

Open the project with **Unity 6000.3.23f1**, open `Assets/_Game/Scenes/The Last Train.unity` and press Play.

| Input | Action |
|---|---|
| W / Up / left stick up | Walk toward the front |
| S / Down / left stick down | Turn and walk toward the rear |
| A / D or left stick sideways | Move across the aisle |
| E / gamepad South | Examine a nearby object, use the door, or submit a selection |
| R / gamepad West (Xbox X) | Reply to Ibu while examining the phone |
| Esc / Start | Close an inspection, pause or resume |
| Enter / mouse | Activate a menu button |

Learn the first carriage. If the details make sense, take the front door. If something is wrong, turn back and leave through the rear. Direction stays fixed to the train even when the camera turns. You can turn again to check a clue. A wrong choice brings the masked passenger into the next carriage. The third encounter ends the journey. Sound and reduced motion are available from the title and pause screens.

Check the seats for receipts, coffee cups, a coat and Yuna’s phone. Stop near an object and press **E** or **A** when its prompt appears. Inspecting the phone gives Yuna a chance to answer Ibu. The reply and encounters carry across cars until replay. Each correct exit reveals a different memory of Ibu. Press the same button to continue once the picture has settled, or let it play.

**The Last Train → Run Play Mode smoke test** runs the keyboard route. **Run muted controller test** uses a virtual gamepad with reduced motion. Captures under `Docs/EndingScreenshots` contain spoilers.

## Project files

- [Current design · spoilers](Docs/superpowers/specs/2026-12-13-anomaly-loop-design.md)
- [Original brief](Docs/DEVELOPMENT_BRIEF.md)
- [Asset manifest](Docs/ASSET_MANIFEST.md)
- [Development worklog](Docs/AGENT_WORKLOG.md)
- [QA report](Docs/QA_REPORT.md)
- [Editable sources](ArtSource)

The current handoff targets Unity Editor Play Mode. Web export is deferred until the Editor playtest is accepted. The active Yuna uses a 13,272-triangle Tripo mesh with a single atlas, a custom Blender rig and the previous Tripo walk. See [character source and checks](ArtSource/YunaLow/README.md), [4K turnaround](ArtSource/YunaLow/Review/Turnaround-4K.png) and [editable FigCraft UI](ArtSource/FigCraft/RailUI.figcraft).
