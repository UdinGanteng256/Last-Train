using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace LastTrainGame.Editor
{
    internal static class TrainPlaytest
    {
        private const string RunOnEnteringPlayMode = "LastTrain.PlaytestPending";
        private static bool previousBackground;
        private static Keyboard keyboard;
        private static IEnumerator<Func<bool>> sequence;
        private static Func<bool> gate;
        private static double deadline;
        private static InputSettings.EditorInputBehaviorInPlayMode priorFocusBehavior;
        private static InputSettings.BackgroundBehavior priorBackgroundBehavior;

        [MenuItem("The Last Train/Run Play Mode smoke test", false, 200)]
        private static void Arm()
        {
            if (sequence != null) return;
            if (EditorApplication.isPlaying) Start();
            else
            {
                SessionState.SetBool(RunOnEnteringPlayMode, true);
                EditorApplication.isPlaying = true;
            }
        }

        [InitializeOnLoadMethod]
        private static void ListenForPlayMode() => EditorApplication.playModeStateChanged += OnState;

        private static void OnState(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode && sequence != null) Finish();
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(RunOnEnteringPlayMode, false)) return;
            SessionState.EraseBool(RunOnEnteringPlayMode);
            Start();
        }

        private static void Start()
        {
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            priorFocusBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            priorBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("LastTrainPlaytestKeyboard");
            keyboard.MakeCurrent();
            sequence = Exercise();
            deadline = EditorApplication.timeSinceStartup + 210;
            gate = () => UnityEngine.Object.FindAnyObjectByType<LastTrain>();
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            try
            {
                if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup > deadline)
                    throw new InvalidOperationException("Play Mode QA timed out or exited.");
                keyboard.MakeCurrent();
                if (gate != null && !gate()) return;
                if (sequence.MoveNext()) gate = sequence.Current;
                else Finish();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Finish();
            }
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            Application.runInBackground = previousBackground;
            if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = priorFocusBehavior;
            InputSystem.settings.backgroundBehavior = priorBackgroundBehavior;
            keyboard = null;
            sequence?.Dispose();
            sequence = null;
            gate = null;
        }

        private static IEnumerator<Func<bool>> Exercise()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<LastTrain>();
            yield return () => game.menu.activeSelf;
            Assert(game.phases.Length == 4 && game.phases[0].prop.activeSelf, "startup and phase data");
            Assert(game.promptPlate && game.promptButton && game.holdBar && game.holdFill
                && game.draftPanel && game.draftButtonA && game.draftButtonB && game.draftAckText,
                "interaction plate, hold meter, and draft replies are authored");
            Assert(game.outside.sharedMaterial && game.outside.sharedMaterial.shader.name == "Last Train/Moving Windows",
                "exterior uses the passing landscape shader after scene authoring");
            AnimationClip[] heroClips = game.heroAnimator ? game.heroAnimator.runtimeAnimatorController.animationClips : Array.Empty<AnimationClip>();
            Assert(heroClips.Length == 3 && heroClips.Any(clip => clip.name.Contains("Idle"))
                && heroClips.Any(clip => clip.name.Contains("Walk")) && heroClips.Any(clip => clip.name.Contains("Inspect")),
                "Low-poly Yuna Idle, Walk, and Inspect clips connected");
            Assert(game.heroAnimator.avatar && game.heroAnimator.avatar.isValid,
                "Low-poly Yuna imports a valid Generic Avatar");
            SkinnedMeshRenderer heroMesh = game.heroAnimator.GetComponentInChildren<SkinnedMeshRenderer>();
            Mesh heroGeometry = heroMesh ? heroMesh.sharedMesh : null;
            Assert(heroGeometry && heroGeometry.triangles.Length / 3 <= 14000
                && heroMesh.sharedMaterials.Length == 1 && heroMesh.sharedMaterial.mainTexture
                && heroMesh.sharedMaterial.mainTexture.name == "YunaAtlas",
                "low-poly Yuna stays below 14k rendered triangles with one atlas");
            Assert(heroGeometry.GetBlendShapeIndex("Blink") >= 0 && heroGeometry.GetBlendShapeIndex("Relief") >= 0,
                "low-poly Yuna imports Blink and Relief morphs");
            // Renderer bounds include the full animation envelope. Measure the posed mesh.
            var pose = new Mesh();
            heroMesh.BakeMesh(pose);
            var heights = pose.vertices.Select(v => heroMesh.transform.TransformPoint(v).y).ToArray();
            UnityEngine.Object.DestroyImmediate(pose);
            float height = heights.Max() - heights.Min();
            Assert(Mathf.Abs(height - 1.73f) < 0.03f, $"Yuna's posed height is {height:F3} m");
            Assert(game.trainAudio.clip && game.music.clip, "ambience and ending music connected");
            Button sound = Array.Find(game.menu.GetComponentsInChildren<Button>(), b => b.gameObject.name.StartsWith("Sound"));
            sound.onClick.Invoke();
            Assert(game.trainAudio.mute && game.cues.mute && game.music.mute, "menu mute controls all audio");
            sound.onClick.Invoke();
            Assert(!game.trainAudio.mute && !game.cues.mute && !game.music.mute, "menu unmutes all audio");
            yield return Wait(0.35f);
            Vector3 closedDoor = game.doorLeft.localPosition;
            yield return Capture("01-menu");
            yield return Wait(0.15f);

            yield return Press(Key.E, () => game.hud.activeSelf && game.trainAudio.isPlaying);
            Assert(game.motor.transform.position.z < -5 && game.chapterText.text.StartsWith("01"), "keyboard boards at entrance");
            yield return Wait(0.60f);
            yield return Capture("02-awakening");
            yield return Wait(0.15f);

            yield return Press(Key.Escape, () => game.pause.activeSelf);
            Assert(!game.trainAudio.isPlaying, "pause suspends train audio");
            yield return Capture("02b-pause");
            yield return Press(Key.Escape, () => game.hud.activeSelf && game.trainAudio.isPlaying);

            float travel = game.outside.sharedMaterial.GetFloat("_Travel");
            yield return Walk(game, -2.5f);
            Assert(game.outside.sharedMaterial.GetFloat("_Travel") > travel, "skyline scrolls during the ride");
            Assert(game.heroAnimator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), "Tripo Walk plays during movement");
            yield return Capture("02b-stride");
            yield return Walk(game, 5.88f);
            yield return Press(Key.E, () => game.promptText.text.StartsWith("Door locked"));
            Assert(game.hud.activeSelf && game.chapterText.text.StartsWith("01"), "locked door cannot skip the ticket");

            yield return Capture("02c-locked");
            for (int phase = 0; phase < 3; phase++)
            {
                var data = game.phases[phase];
                yield return Walk(game, data.prop.transform.position.z);

                if (phase == 0)
                {
                    Assert(game.promptText.text.Contains("Flip the ticket"), "the ticket asks for a flip before its memory");
                    yield return Press(Key.E, () => true);
                    yield return Wait(0.16f);
                    Assert(game.RevealPending && !game.memory.activeSelf && !game.voice.isPlaying,
                        "the ticket lifts before the memory and its voice");
                    yield return () => game.memory.activeSelf;
                    Assert(!game.voice.clip || game.voice.isPlaying, "the recorded voice starts with the revealed memory");
                }
                else if (phase == 1)
                {
                    Assert(game.promptText.text.StartsWith("Hold E"), "the photograph asks for a held steadying gesture");
                    Hold(Key.E);
                    yield return Wait(0.20f);
                    Assert(game.RevealPending && game.holdBar.activeSelf && game.holdFill.fillAmount > 0.02f,
                        "holding the photograph shows steadying progress");
                    Hold(Key.E, Key.Escape);
                    yield return Wait(0.10f);
                    Hold();
                    yield return Wait(0.10f);
                    Assert(!game.RevealPending && !game.ExitUnlocked && !game.memory.activeSelf && !game.holdBar.activeSelf,
                        "Esc before the reveal returns without unlocking the memory");
                    var area = game.promptPlate.GetComponent<TrainHoldArea>();
                    Assert(area && area.game == game, "photo press handler is serialized and bound");
                    var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
                    area.OnPointerDown(pointer);
                    yield return Wait(0.30f);
                    yield return Capture("03a-hold");
                    Assert(game.RevealPending && game.holdFill.fillAmount > 0.05f, "pointer hold fills the steadying meter");
                    yield return () => game.memory.activeSelf;
                    area.OnPointerUp(pointer);
                }
                else
                {
                    Assert(game.promptText.text.Contains("Wake the phone"), "the phone asks to be woken");
                    game.promptButton.onClick.Invoke();
                    yield return Wait(0.12f);
                    Assert(game.RevealPending, "clicking the prompt plate wakes the phone");
                    yield return () => game.memory.activeSelf;
                }

                string expectedLabel = string.IsNullOrEmpty(data.label) ? data.item.ToUpperInvariant() : data.label;
                Assert(game.memoryLabel.text == expectedLabel, $"{data.item} opens the correct memory");
                Assert(game.memoryText.text == data.memory, $"{data.item} text matches phase data");
                if (phase != 2)
                    Assert(game.reactionText.text == data.reaction, $"{data.item} reaction matches phase data");

                if (phase == 0)
                {
                    yield return Wait(0.6f);
                    Assert(Vector3.Distance(data.prop.transform.position, game.handPhone.transform.parent.position) < .05f,
                        "ticket follows Yuna's grip");
                    yield return Capture("02d-ticket");
                }
                if (phase == 1)
                {
                    Assert(game.memoryPhoto.isActiveAndEnabled && game.memoryPhoto.texture, "photo illustration is visible in the overlay");
                    yield return Wait(0.6f);
                    yield return Capture("03-photograph");
                }
                if (phase == 2)
                {
                    Assert(game.draftPanel.activeSelf && game.draftButtonA.isActiveAndEnabled
                        && game.draftButtonB.isActiveAndEnabled && !game.continueButton.gameObject.activeSelf
                        && game.DraftPicked < 0, "the phone waits on one of two unsent drafts");
                    yield return Press(Key.Escape, () => true);
                    yield return Wait(0.12f);
                    Assert(game.memory.activeSelf && game.draftPanel.activeSelf, "Esc cannot skip the draft choice");
                    yield return Capture("03b-phone");
                    yield return Press(Key.DownArrow,
                        () => UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == game.draftButtonB.gameObject);
                    yield return Press(Key.E, () => game.DraftPicked == 1);
                    yield return Capture("03c-draft");
                    Assert(game.draftAckText.gameObject.activeSelf && game.draftAckText.text.Contains(game.draftB)
                        && game.draftAckText.text.Contains(data.reaction), "the chosen draft resolves to the shared chapter ending");
                    Assert(game.continueButton.gameObject.activeSelf && !game.draftButtonA.gameObject.activeSelf,
                        "a draft choice unlocks the continue action");
                }

                float z = game.motor.transform.position.z;
                Hold(Key.W);
                yield return Wait(0.23f);
                Hold();
                Assert(Mathf.Abs(game.motor.transform.position.z - z) < 0.015f, "memory overlay blocks movement");

                yield return Press(phase == 0 ? Key.Escape : Key.E, () => game.hud.activeSelf);
                Assert(!game.pause.activeSelf, "dismissing memory does not also pause");
                yield return Press(Key.E, () => game.hud.activeSelf);
                Assert(!game.memory.activeSelf, "completed memory does not reopen");

                yield return Walk(game, 5.89f);
                int completed = phase;
                yield return Press(Key.E, () => !game.hud.activeSelf && game.fade.blocksRaycasts);
                yield return () => game.hud.activeSelf && game.chapterText.text.StartsWith($"{completed + 2:00}");
                Assert(!data.prop.activeSelf, "prior memory prop hides after transition");
                Assert(Vector3.Distance(closedDoor, game.doorLeft.localPosition) < .001f,
                    "door is closed after arriving in the next carriage");
                if (completed < 2)
                    Assert(game.motor.transform.position.z < -5, "phase transition returns Yuna to the entrance");
                else
                    Assert(game.motor.transform.position.z > 4f && game.motor.transform.position.z < 4.6f
                        && game.ExitUnlocked, "the last chapter begins beside the last door with the exit unlocked");
            }

            yield return Walk(game, 5.9f);
            Assert(game.promptText.text.Contains("The last door"), "the last door waits for a deliberate approach");
            yield return Press(Key.E, () => game.decision.activeSelf);
            yield return Wait(1.15f);
            Assert(game.decision.activeSelf && game.handPhone.activeSelf && game.finalBarrier.enabled && !game.music.isPlaying,
                "opening the last door waits on a separate Reach out input");
            Assert(game.draftEcho.text.Contains(game.draftB), "the phone carries the chosen draft into the final decision");
            Assert(game.reachButton.isActiveAndEnabled, "Reach out button is selectable");
            Assert(game.handPhone.transform.parent.name == "PhoneGrip" &&
                game.handPhone.transform.localPosition.sqrMagnitude < 0.000001f, "phone follows the right hand socket");
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
            yield return Capture("04-reach-out");
            yield return Press(Key.E, () => game.ending.activeSelf);
            Assert(!game.decision.activeSelf && game.endingText.text == game.phases[3].reaction && !game.beacon.gameObject.activeSelf,
                "Reach out starts the correct subtitle and hides the interaction marker");
            yield return Wait(1.3f);
            yield return Capture("05-acceptance");
            yield return () => !game.finalBarrier.enabled && game.music.isPlaying;
            Assert(game.clockText.text == "00:01", "the clock moves on when the door opens");
            Assert(game.view.transform.forward.z > .7f, "camera faces exit before player regains movement");
            Assert(game.endingText.text == "Walk toward the dawn", "the opened door invites a deliberate walk to the dawn");
            yield return Capture("06-sunrise");
            yield return HoldUntil(Key.W, () => game.epilogue.activeSelf);
            Assert(game.motor.transform.position.z >= 7.15f, "player walks through the opened door to the epilogue");
            yield return Wait(2.95f);
            yield return Capture("07-epilogue");
            yield return () => game.finished.activeSelf;
            yield return Capture("08-replay");
            Assert(game.replayButton.isActiveAndEnabled, "ending reaches credits and replay");
            yield return Press(Key.E, () => game.hud.activeSelf && game.chapterText.text.StartsWith("01"));
            Assert(game.phases[0].prop.activeSelf && !game.phases[1].prop.activeSelf &&
                !game.music.isPlaying && !game.voice.isPlaying && game.trainAudio.isPlaying &&
                game.finalBarrier.enabled && !game.handPhone.activeSelf && !game.ExitUnlocked &&
                !game.draftPanel.activeSelf && game.DraftPicked < 0 && game.motor.transform.position.z < -5,
                "replay resets entrance, active prop, chapter, draft, and audio");
            Debug.Log("[Last Train Editor QA] PASS — complete keyboard-driven loop and replay.");
            game.OpenMenu();
        }

        private static Func<bool> Walk(LastTrain game, float destination)
        {
            float start = game.motor.transform.position.z;
            int direction = destination > start ? 1 : -1;
            return HoldUntil(direction > 0 ? Key.W : Key.S,
                () => (destination - game.motor.transform.position.z) * direction <= 0.035f);
        }

        private static Func<bool> HoldUntil(Key key, Func<bool> done)
        {
            Hold(key);
            return () =>
            {
                if (!done())
                {
                    // Editor focus changes can reset a held key on the virtual device.
                    if (!keyboard[key].isPressed) Hold(key);
                    return false;
                }
                Hold();
                return true;
            };
        }

        private static Func<bool> Press(Key key, Func<bool> ready)
        {
            int pressedFrame = Time.frameCount;
            double pressedAt = EditorApplication.timeSinceStartup;
            bool released = false;
            Hold(key);
            return () =>
            {
                if (Time.frameCount < pressedFrame + 3 || EditorApplication.timeSinceStartup - pressedAt < 0.14) return false;
                if (!released)
                {
                    Hold();
                    released = true;
                }
                return ready();
            };
        }

        private static Func<bool> Wait(float seconds)
        {
            double until = EditorApplication.timeSinceStartup + seconds;
            return () => EditorApplication.timeSinceStartup >= until;
        }

        private static void Hold(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

        private static void Assert(bool result, string description)
        {
            if (!result) throw new InvalidOperationException($"[Last Train Editor QA] FAIL — {description}");
            Debug.Log($"[Last Train Editor QA] PASS — {description}");
        }

        private static Func<bool> Capture(string name)
        {
            const string folder = "Docs/TactileScreenshots";
            Directory.CreateDirectory(folder);
            string path = Path.GetFullPath(Path.Combine(folder, $"{name}.png"));
            DateTime prior = File.GetLastWriteTimeUtc(path);
            ScreenCapture.CaptureScreenshot(path);
            return () => File.Exists(path) && File.GetLastWriteTimeUtc(path) != prior;
        }
    }
}
