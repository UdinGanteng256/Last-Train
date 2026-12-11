# The Last Train · Unity Editor playtest

**Milestone:** Editor playtest, 0.1.0 development snapshot
**Environment:** Unity 6000.3.23f1, URP 17.3.0, Apple Silicon MacBook Air (MacBookAir10,1), macOS 26.5.1, Game View 1920 × 1080.

## Results

| Check | Result | Evidence |
|---|---|---|
| Main menu and sound toggle | Pass | Title appeared, sound toggled on and off for all three AudioSources, then E boarded |
| Movement and camera | Pass in the tested route | Virtual keyboard walked the aisle in both directions. Captures showed the in-car view, memory framing and ending profile after the import-axis correction. Continuous camera jitter review was not run |
| Required memories | Pass | Ticket, photograph and phone each opened the right text. Movement stayed locked in the overlay. Completed memories did not reopen |
| Locked doors and progression | Pass | Exit rejected E before the ticket was read. Phases advanced in sequence and reset Yuna to the entrance. Old memory props disabled |
| Pause and resume | Pass | Esc suspended train audio and resumed it. Esc on a memory returned to gameplay |
| Ending and replay | Pass | Fourth door started the ending and piano. Replay reset chapter, active prop, position, ambience and music state |
| Character and animation | Editor integration pass | Generic Avatar valid and three clip references connected. Editor screenshots show the recognizable silhouette and wardrobe. Final fidelity, Humanoid retargeting and a frame-by-frame deformation review remain open |
| UI at 16:9 | Pass on captured frames | Title, memory, and ending text legible at 1920 × 1080. Smaller sizes and physical mouse clicks were not tested |
| Editor errors and materials | Pass in rerun | Resolved import-axis and animation-controller setup errors. Captures showed no pink materials. Intermediate test-driver runs exposed input focus and timeout issues. The driver now retains focus during injected input. The corrected-scene driver reached the final cinematic and timed out before the credits assertion. Live pointer input then confirmed Credits and Replay. A longer driver timeout was added after this run.|
| Browser build, startup, performance, and ZIP | Deferred | User requested Editor playtest first. No Web export completed. Browser transfer, FPS, autoplay and hosting compatibility are unmeasured |

## Editor-only measurements

The gameplay profiler sampled ten four-second windows on the corrected Editor scene. Observed gameplay ranged from **135.2 to 148.4 FPS**, **75 to 81 draw calls**, and **37,228 to 37,358 submitted triangles** at 1920 × 1080. These are Editor measurements. A full Web release benchmark remains open.

The initial automated route took about one minute, including a deliberate locked-door detour. Real player pacing and the brief's five-to-eight-minute target still need manual validation. Audio source states were checked in play. A human listening and mix pass remains open.

## Captures from Unity Game View

- [Title](Screenshots/01-menu.png)
- [Awakening](Screenshots/02-awakening.png)
- [Photograph](Screenshots/03-photograph.png)
- [Sunrise](Screenshots/04-sunrise.png)

Reproduce via **The Last Train → Run Play Mode smoke test** with the Last Train scene active. The smoke test injects keyboard state through the same Input System used by the game and records the state assertions in the Editor console.
