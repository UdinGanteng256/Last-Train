# The Last Train

A short third-person narrative game. Yuna wakes on an empty train at midnight. Each passage through the carriage brings back a memory of the trip home she kept putting off.

## Play in Unity

Open this project with **Unity 6000.3.23f1**. Open `Assets/_Game/Scenes/The Last Train.unity` and press Play.

| Input | Action |
|---|---|
| WASD or arrow keys | Walk |
| E | Inspect, continue a memory, or open the nearby door |
| Esc | Pause or dismiss the open overlay |
| Enter / mouse | Activate a menu button |

Read each memory to unlock the door. At the last door, press E again to reach out, then walk into the light. Replay and Main Menu are available after the ending. The sound toggle is available on the title and pause screens.

The Unity menu **The Last Train → Run Play Mode smoke test** runs a keyboard-driven pass through the scene and captures screenshots under `Docs/ModularScreenshots`.

## Project files

- [Brief](Docs/DEVELOPMENT_BRIEF.md)
- [Asset manifest](Docs/ASSET_MANIFEST.md)
- [Development worklog](Docs/AGENT_WORKLOG.md)
- [QA report](Docs/QA_REPORT.md)
- [Editable sources](ArtSource)

The current handoff targets Unity Editor Play Mode. Web export is deferred until the Editor playtest is accepted. The active Yuna uses the supplied modular GLB, a custom stocking texture and a Tripo walk adapted to her rig. See [character source and checks](ArtSource/YunaModular/README.md).
