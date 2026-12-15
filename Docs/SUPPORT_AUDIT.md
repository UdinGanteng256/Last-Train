# Support audit: hygiene and quick wins

Status: cleanup of verified-empty folders completed. Everything else in this document is
read-only findings. No `.cs`, `.shader`, `.unity`, or `Assets/Settings/` file was touched.
Date: 2026-12-15.

## 1. Cleanup performed

### Duplicate empty `Materials <N>` folders

`Assets/_Game/Art/` contained 29 numbered duplicate folders, `Materials 1` through
`Materials 29`. All 29 were removed, together with their 29 `.meta` files.

Evidence gathered before deletion:

| Check | Result |
|---|---|
| Entries inside each of the 29 folders (`find <dir> -mindepth 1`) | 0 for every folder |
| Other numbered `Materials *` folders anywhere under `Assets/` | none beyond the 29 |
| GUID of each folder `.meta` searched across `Assets/` (excluding the `.meta` itself) | 0 external hits for all 29 |
| Matching asset name (`Materials N`) searched in scenes, prefabs, materials, assets, scripts | 0 hits |
| Real `Assets/_Game/Art/Materials` folder | left untouched, 85 `.mat` files remain |

The 29 `.meta` files were removed with `git rm --cached` and the empty directories with
`rmdir`. Nothing else in `Assets/_Game/Art/` was renamed or moved.

## 2. Orphan and unused assets

Reference test: collect every 32-character GUID found in
`Assets/_Game/Scenes/The Last Train.unity` and in every non-`.meta` text asset under
`Assets/`, then check each `.meta` GUID against that set. Textures and audio below were
also checked against the scene and against runtime `LoadAssetAtPath` paths used in
`Assets/_Game/Editor/TrainUI.cs`.

### 2.1 Confirmed unreferenced, safe candidates to archive outside `Assets/`

These are real assets that no scene, prefab, material, or loader path references. Moving
them out of `Assets/` shrinks the project and removes dead import work without deleting
the source.

| Asset | Size | Status and note |
|---|---:|---|
| `Assets/_Game/Art/YunaCinematic/` (`YunaTripo.fbx` 8.4 MB, `AcceptedAtlas.png` 4.2 MB) | 12 MB | Superseded hero, kept as fallback and donor skeleton per `ASSET_MANIFEST.md` CHR_004. Not referenced by the scene. |
| `Assets/_Game/Art/YunaModular/` (`YunaModular.fbx` 1.17 MB, `Wardrobe.png` 3.8 MB, `Portrait.png` 2.8 MB) | 7.9 MB | Previous modular hero per CHR_006. Not referenced by the scene. |
| `Assets/_Game/Art/Hero/` (`Yuna.fbx` 1.7 MB plus textures) | 2.1 MB | Original procedural hero per CHR_001. Not referenced by the scene. |
| `Assets/_Game/Art/Memory/Photo.png` | 190 KB | Older platform photo fallback per PROP_001b. Superseded by `PlatformPhoto.png`. |
| `Assets/_Game/Audio/Train.wav` | 345 KB | Early generated loop. The current scene uses the clips in `Assets/_Game/Audio/Cinematic/`. |
| `Assets/_Game/Audio/Sunrise.wav` | 345 KB | Early fallback cue per MUS_001. Not referenced. |
| `Assets/_Game/Audio/Door.wav` | 55 KB | Early generated cue. Not referenced. |
| 17 `.mat` files listed in 2.2 | about 50 KB total | Orphan materials from the retired character sets and the old glitch pass. |

Total recoverable inside `Assets/`: about 22 MB of art, 745 KB of audio, and 17 dead
materials. The active hero is `Assets/_Game/Art/YunaLow/YunaLow.fbx` and the active
Shinigami is `Assets/_Game/Art/ShinigamiLow/ShinigamiLow.fbx`; both are referenced.

Decision needed from the owner: the manifest explicitly says the retired character sets
are retained as fallback. Recommendation is to move them to `ArtSource/Retired/` rather
than delete, which keeps the fallback and drops the import cost. Do not delete them
without that call.

### 2.2 Orphan `.mat` files in `Assets/_Game/Art/Materials/`

```
Eye hollows.mat
Gangway glass.mat
Glitch cyan.mat
Glitch magenta.mat
Glitch seat slice.mat
Glitch shard dark.mat
Mask porcelain.mat
Mourning ink.mat
Pinprick.mat
Sunrise portal.mat
Yuna M_Yuna_Body.mat
Yuna M_Yuna_Hair.mat
Yuna M_Yuna_Outfit.mat
Yuna Modular Hosiery.mat
Yuna Modular Portrait.mat
Yuna Modular Wardrobe.mat
Yuna tripo_mat_01a2665b-dc64-7082-83f7-b6a8fc7aa3ba.mat
```

Seven of these belong to the retired character sets in 2.1. The other ten are leftovers
from earlier art passes (glitch, Sunrise portal, mask, and gangway glass). The real
`Materials` folder has 85 `.mat` files and 68 are referenced.

### 2.3 Unity template leftovers

| Path | Size | Note |
|---|---:|---|
| `Assets/_Recovery/` (`0.unity`, `0 (1).unity`) | 1.2 MB | Unity crash-recovery scenes. Untracked by git. Safe to delete. |
| `Assets/TutorialInfo/` | 104 KB | Unity URP template tutorial assets. Tracked by git. Safe to remove with `Assets/Readme.asset`. |
| `Assets/Scenes/SampleScene.unity` | 16 KB | Template scene, already disabled in `EditorBuildSettings.asset`. |
| `Assets/Readme.asset` | 1.4 KB | Template readme pointing at `TutorialInfo`. |
| `Assets/_Game/Art/.DS_Store` | 8 KB | Finder metadata. Ignored by git but worth clearing. |

### 2.4 In-flight files, do not touch

`Assets/_Game/Art/RailUI/` gained nine new PNGs at Dec 15 01:02 with no `.meta` files yet:
`arrow-left.png`, `arrow-right.png`, `dark-panel.png`, `menu-banner-strip.png`,
`menu-pointer.png`, `row-highlight.png`, `slider-knob.png`, `slider-track.png`,
`title-logo.png`. They are untracked and are clearly part of the UI work another agent is
doing in parallel. Unity generates their `.meta` files on next import. Do not delete them
and do not treat their missing `.meta` as a defect.

Related: `Assets/_Game/Editor/TrainCarriage.cs`, `Assets/_Game/Scripts/TrainAtmosphere.cs`,
and the three `Assets/Settings/*RPAsset*.asset` / `PC_Renderer.asset` files were already
modified in the working tree by parallel agents when this audit ran. Everything below
that touches settings is a recommendation, not an applied change.

## 3. Texture audit

All large textures in `Assets/` are power-of-two atlases capped at 2048, compressed,
not readable, and not crunched. Import settings are already sane; the only real win is
not importing the unused atlases at all.

| Texture | Pixels | File size | Max size | Compression | Mipmaps | Used | Verdict |
|---|---:|---:|---:|---|---|---|---|
| `YunaCinematic/AcceptedAtlas.png` | 2048x2048 | 4.2 MB | 2048 | Normal | off | no | Correct settings, unused. Archive with 2.1. |
| `YunaModular/Wardrobe.png` | 2048x2048 | 3.8 MB | 2048 | Normal | off | no | Correct settings, unused. |
| `YunaModular/Portrait.png` | 2048x2048 | 2.8 MB | 2048 | Normal | off | no | Correct settings, unused. |
| `ShinigamiLow/ShinigamiAtlas.png` | 2048x2048 | 3.8 MB | 2048 | Normal (quality 70) | off | yes | Keep. Atlas shared by mesh and eyes. |
| `YunaLow/YunaAtlas.png` | 2048x2048 | 3.0 MB | 2048 | Normal (quality 70) | on | yes | Keep. Mipmaps justified for a moving character. |
| `Homecoming/Reunion.png` | 1672x941 | 2.4 MB | 2048 | Normal | off | yes | Correct. NPOT preserved intentionally, no mipmaps. |
| `Homecoming/Memory01.png` to `Memory07.png` | 1280x720 | 0.64 to 0.95 MB each, 5.0 MB total | 2048 | Normal | off | yes | Correct. `TrainUI.cs:187-192` already strips mipmaps and NPOT scaling at author time. |
| `Memory/Photo.png` | 512x512 | 190 KB | 2048 | Normal | unknown | no | Orphan. Safe to archive. |

No texture in `Assets/` is larger than 2048, none is read/write enabled, and none exceeds
8 MB on disk. There is no compression quick win left here.

## 4. ProjectSettings findings

| Setting | Current value | Problem | Safe quick win |
|---|---|---|---|
| `productName` (`ProjectSettings.asset`) | `Sunset Kota` | The game, scene, README, and UI all call it The Last Train. This value becomes the window title and the build name. | Set to `The Last Train`. |
| `companyName` (`ProjectSettings.asset`) | `DefaultCompany` | Template default, ends up in save paths and crash metadata. | Set to the project owner name. |
| `defaultScreenWidth` x `defaultScreenHeight` | `1024 x 768` | 4:3. The UI is authored for 1280x720 and scaled with `Expand` (`TrainUI.cs:24-25`), so the menu and result plates are tightest here. | Set to `1280 x 720`. |
| `defaultScreenWidthWeb` x `defaultScreenHeightWeb` | `960 x 600` | 16:10, not the 16:9 the layout targets. | Set to `1280 x 720`. |
| `vSyncCount` (both Mobile and PC quality tiers) | `0` | No sync. Visible tearing on the slow scrolling exterior and camera pans. | Set to `1`. |
| `m_MSAA` in `PC_RPAsset.asset` and `Mobile_RPAsset.asset` | `1` (2x) | Edge aliasing on the thin door frames and clock digits. | Try `2` (4x) on PC only, measure, keep Mobile at 1. These files are owned by another agent right now. |
| `webGLTemplate` (`ProjectSettings.asset`) | `APPLICATION:Default` | A custom template exists at `Assets/WebGLTemplates/LastTrain/index.html` and is unused. Either the project builds with the stock template and the custom one is dead, or the setting was never switched. | Decide: select `PROJECT:LastTrain` or archive the template folder. |
| `activeInputHandler` | `1` | Input System only. Correct for this project. | No action. |
| `m_ActiveColorSpace` | `1` (Linear) | Correct for URP. | No action. |
| `EditorBuildSettings` | only `The Last Train.unity` enabled | `SampleScene` is disabled. Correct. | No action beyond removing the template scene. |
| `m_CurrentQuality` | `1` (PC) | Correct for desktop. | No action. |
| `webGL` template setting aside, `Assets/Builds/` | empty | No build artifact exists. | Note only. |

## 5. Safe quick wins, ranked

1. **Delete `Assets/_Recovery/`** (1.2 MB, untracked, crash leftovers). Zero risk.
2. **Delete `Assets/TutorialInfo/`, `Assets/Readme.asset`, `Assets/Scenes/SampleScene.unity`
   and its `.meta`** (about 120 KB, tracked). Confirm nothing in `ProjectSettings` or
   `GraphicsSettings` points at `SampleSceneProfile.asset` first; that profile lives in
   `Assets/Settings/` and should be checked before the scene goes.
3. **Fix `productName`, `companyName`, and the default screen sizes** in
   `ProjectSettings.asset`. One file, no code change, visible at every launch.
4. **Set `vSyncCount` to 1** on both quality tiers in `QualitySettings.asset`.
5. **Archive the three retired character folders, three unused WAVs, `Photo.png`, and the
   17 orphan `.mat` files** out of `Assets/` into `ArtSource/Retired/`. About 22.8 MB and a
   measurable import-time drop. Needs the owner's call because the manifest lists them
   as retained fallbacks.
6. **Resolve the WebGL template mismatch**: switch `webGLTemplate` to
   `PROJECT:LastTrain` or move `Assets/WebGLTemplates/LastTrain` to `ArtSource/`.
7. **Clear `Assets/_Game/Art/.DS_Store`**.

## 6. Ownership boundaries respected

Not modified by this task: any `.cs`, any `.shader`, any `.unity`, `ProjectSettings/*`,
`Assets/Settings/*`, `Assets/_Game/Art/RailUI/*`, `Assets/_Game/Art/Materials/*` (the
real folder), `Docs/ASSET_MANIFEST.md`, and `Docs/LOCALIZATION_AUDIT.md` (new file).

Only these changes are mine in the working tree:

- deleted `Assets/_Game/Art/Materials 1` to `Materials 29` and their 29 `.meta` files;
- added `Docs/LOCALIZATION_AUDIT.md`;
- added `Docs/SUPPORT_AUDIT.md`.

## 7. Method notes and limits

- GUID scanning reads text assets up to 8 MB. No active binary FBX or audio file carries
  internal GUID references to Unity assets, so the size cap does not hide references.
- `_Recovery` and the `RailUI` new PNGs were classified from timestamps and `git status`,
  not from a Unity import.
- No Unity editor or build was run for this audit. Findings are static. The quick wins in
  section 5 should be re-verified with the project's existing headless playtest after
  they are applied.
