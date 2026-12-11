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
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(RunOnEnteringPlayMode, false)) return;
            SessionState.EraseBool(RunOnEnteringPlayMode);
            Start();
        }

        private static void Start()
        {
            priorFocusBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            priorBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("LastTrainPlaytestKeyboard");
            keyboard.MakeCurrent();
            sequence = Exercise();
            deadline = EditorApplication.timeSinceStartup + 180;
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
            Assert(game.outside.sharedMaterial && game.outside.sharedMaterial.shader.name == "Last Train/Moving Windows",
                "exterior uses the passing landscape shader after scene authoring");
            AnimationClip[] heroClips = game.heroAnimator ? game.heroAnimator.runtimeAnimatorController.animationClips : Array.Empty<AnimationClip>();
            Assert(heroClips.Length == 3 && heroClips.Any(clip => clip.name.Contains("Idle"))
                && heroClips.Any(clip => clip.name.Contains("Walk")) && heroClips.Any(clip => clip.name.Contains("Inspect")),
                "Tripo Yuna Idle, Walk, and Inspect clips connected");
            Assert(game.heroAnimator.avatar && game.heroAnimator.avatar.isValid,
                "Tripo Yuna imports a valid Generic Avatar");
            SkinnedMeshRenderer heroMesh = game.heroAnimator.GetComponentInChildren<SkinnedMeshRenderer>();
            Assert(heroMesh && heroMesh.sharedMesh && heroMesh.sharedMesh.vertexCount <= 25000
                && heroMesh.sharedMaterials.Length == 1 && heroMesh.sharedMaterial.mainTexture,
                "Tripo Yuna stays below 25k vertices and uses one textured material");
            Assert(heroMesh.bounds.size.y > 1.55f && heroMesh.bounds.size.y < 1.95f,
                $"Tripo Yuna fits the 1.68 m base model envelope (animated Unity bounds {heroMesh.bounds.size.y:F2} m)");
            Assert(game.trainAudio.clip && game.music.clip, "ambience and ending music connected");
            Button sound = Array.Find(game.menu.GetComponentsInChildren<Button>(), b => b.gameObject.name.StartsWith("Sound"));
            sound.onClick.Invoke();
            Assert(game.trainAudio.mute && game.cues.mute && game.music.mute, "menu mute controls all audio");
            sound.onClick.Invoke();
            Assert(!game.trainAudio.mute && !game.cues.mute && !game.music.mute, "menu unmutes all audio");
            yield return Wait(0.35f);
            yield return Capture("01-menu");
            yield return Wait(0.15f);

            yield return Press(Key.E, () => game.hud.activeSelf && game.trainAudio.isPlaying);
            Assert(game.motor.transform.position.z < -5 && game.chapterText.text.StartsWith("01"), "keyboard boards at entrance");
            yield return Wait(0.22f);
            yield return Capture("02-awakening");
            yield return Wait(0.15f);

            yield return Press(Key.Escape, () => game.pause.activeSelf);
            Assert(!game.trainAudio.isPlaying, "pause suspends train audio");
            yield return Press(Key.Escape, () => game.hud.activeSelf && game.trainAudio.isPlaying);

            yield return Walk(game, 5.88f);
            yield return Press(Key.E, () => game.promptText.text.StartsWith("Door locked"));
            Assert(game.hud.activeSelf && game.chapterText.text.StartsWith("01"), "locked door cannot skip the ticket");

            for (int phase = 0; phase < 3; phase++)
            {
                var data = game.phases[phase];
                yield return Walk(game, data.prop.transform.position.z);
                yield return Press(Key.E, () => game.memory.activeSelf);
                Assert(game.memoryLabel.text == data.item.ToUpperInvariant(), $"{data.item} opens the correct memory");
                Assert(game.memoryText.text == data.memory && game.reactionText.text == data.reaction, $"{data.item} text matches phase data");
                if (phase == 1)
                {
                    Assert(game.memoryPhoto.isActiveAndEnabled && game.memoryPhoto.texture, "photo illustration is visible in the overlay");
                    yield return Wait(0.6f);
                    yield return Capture("03-photograph");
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
                Assert(game.motor.transform.position.z < -5, "phase transition returns Yuna to the entrance");
                Assert(!data.prop.activeSelf, "prior memory prop hides after transition");
            }

            yield return Walk(game, 5.9f);
            yield return Press(Key.E, () => game.decision.activeSelf);
            yield return Wait(0.65f);
            Assert(game.decision.activeSelf && game.handPhone.activeSelf && game.finalBarrier.enabled && !game.music.isPlaying,
                "opening the last door waits on a separate Reach out input");
            Assert(game.reachButton.isActiveAndEnabled, "Reach out button is selectable");
            yield return Capture("04-reach-out");
            yield return Press(Key.E, () => game.ending.activeSelf);
            Assert(!game.decision.activeSelf && game.endingText.text == game.phases[3].reaction && !game.beacon.gameObject.activeSelf,
                "Reach out starts the correct subtitle and hides the interaction marker");
            yield return Wait(1.3f);
            yield return Capture("05-acceptance");
            yield return () => !game.finalBarrier.enabled && game.music.isPlaying;
            yield return Capture("06-sunrise");
            Hold(Key.W);
            yield return () => game.epilogue.activeSelf;
            Hold();
            Assert(game.motor.transform.position.z >= 7.15f, "player walks through the opened door to the epilogue");
            yield return Wait(1.2f);
            yield return Capture("07-epilogue");
            yield return () => game.finished.activeSelf;
            Assert(game.replayButton.isActiveAndEnabled, "ending reaches credits and replay");
            yield return Press(Key.E, () => game.hud.activeSelf && game.chapterText.text.StartsWith("01"));
            Assert(game.phases[0].prop.activeSelf && !game.phases[1].prop.activeSelf &&
                !game.music.isPlaying && !game.voice.isPlaying && game.trainAudio.isPlaying &&
                game.finalBarrier.enabled && !game.handPhone.activeSelf && game.motor.transform.position.z < -5,
                "replay resets entrance, active prop, chapter, and audio");
            Debug.Log("[Last Train Editor QA] PASS — complete keyboard-driven loop and replay.");
            game.OpenMenu();
        }

        private static Func<bool> Walk(LastTrain game, float destination)
        {
            float start = game.motor.transform.position.z;
            int direction = destination > start ? 1 : -1;
            Hold(direction > 0 ? Key.W : Key.S);
            return () =>
            {
                if ((destination - game.motor.transform.position.z) * direction > 0.035f) return false;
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
            const string folder = "Docs/CinematicScreenshots";
            Directory.CreateDirectory(folder);
            string path = Path.GetFullPath(Path.Combine(folder, $"{name}.png"));
            DateTime prior = File.GetLastWriteTimeUtc(path);
            ScreenCapture.CaptureScreenshot(path);
            return () => File.Exists(path) && File.GetLastWriteTimeUtc(path) != prior;
        }
    }
}
