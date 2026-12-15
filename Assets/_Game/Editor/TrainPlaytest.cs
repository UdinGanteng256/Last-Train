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
        private static Gamepad pad;
        private const string UsePad = "LastTrain.PlaytestPad";

        [MenuItem("The Last Train/Run muted controller test", false, 201)]
        private static void ArmPad()
        {
            if (sequence != null) return;
            SessionState.SetBool(UsePad, true);
            Arm();
        }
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
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            priorFocusBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            priorBackgroundBehavior = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("LastTrainPlaytestKeyboard");
            keyboard.MakeCurrent();
            if (SessionState.GetBool(UsePad, false))
            {
                SessionState.EraseBool(UsePad);
                pad = InputSystem.AddDevice<Gamepad>("TrainPlaytestController");
                pad.MakeCurrent();
            }
            sequence = Exercise();
            deadline = EditorApplication.timeSinceStartup + 360;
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
            if (pad != null && pad.added) InputSystem.RemoveDevice(pad);
            pad = null;
            sequence?.Dispose();
            sequence = null;
            gate = null;
        }

        [MenuItem("The Last Train/Run missing ending test", false, 202)]
        private static void ArmMissing()
        {
            if (sequence != null) return;
            SessionState.SetBool("LastTrain.MissingOnly", true);
            Arm();
        }

        private static IEnumerator<Func<bool>> Exercise()
        {
            var game = UnityEngine.Object.FindAnyObjectByType<LastTrain>();
            game.useDeterministicQAOrder = true;
            TrainCopy.IsIndonesian = false;
            yield return () => game.menu.activeSelf;
            if (SessionState.GetBool("LastTrain.MissingOnly", false))
            {
                SessionState.EraseBool("LastTrain.MissingOnly");
                yield return Wait(.3f);
                yield return Press(Key.E, () => game.hud.activeSelf);
                foreach (var wait in SecretLoopRoute(game)) yield return wait;
                game.OpenMenu();
                Debug.Log("[Last Train Editor QA] PASS — secret loop ending regression");
                yield break;
            }

            Assert(game.Beats.Length == 7 && !game.Beats[0].isAnomaly && game.Beats[1].isAnomaly
                && game.Beats[6].isAnomaly, "seven authored beats with the correct normal/anomaly flags");
            Assert(game.promptPlate && game.promptButton && game.whisperGroup && game.endingGroup
                && game.phoneNotice && game.phoneSender && game.phoneBody && game.rearExit
                && game.rearDoorLeft && game.rearDoorRight && game.frontSignText && game.clockText
                && game.endingTierLabel && game.endingTrackerLabel && game.menuTrackerLabel && game.watcherGaze
                && game.watcherGaze.animator && game.watcherGaze.animator.runtimeAnimatorController,
                "prompt, whisper, ending, difficulty tier, tracker, animated watcher gaze and rear-door references are authored");
            Assert(game.seatPhone && game.receiptDuplicate && game.cupRow && game.coatProp
                && game.staffSilhouette && game.seatPhoneScreen && game.phoneGlow,
                "anomaly props are authored and start hidden");
            Assert(game.dimmedLamps != null && game.dimmedLamps.Length == 3 && game.dimmedLamps.All(l => l.enabled && l.gameObject.activeInHierarchy), "right-mid lamp group is exposed");
            Assert(game.outside.sharedMaterial && game.outside.sharedMaterial.shader.name == "Last Train/Moving Windows",
                "exterior uses the passing landscape shader after scene authoring");
            Assert(game.trainAudio.clip && game.footstep && game.door && game.confirm && game.chime,
                "rail ambience and cues are connected");

            Assert(game.settings && game.settingsController && game.settingsController.musicSlider
                && game.settingsController.ambienceSlider && game.settingsController.sfxSlider,
                "settings overlay and audio sliders are authored");
            game.OpenSettings();
            yield return Wait(0.15f);
            Assert(game.settings.activeSelf, "settings screen opens from main menu");
            yield return Capture("01b-settings");
            game.settingsController.Back();
            yield return Wait(0.10f);
            Assert(game.menu.activeSelf && !game.settings.activeSelf, "settings back returns to main menu");

            game.ToggleAudio();
            Assert(game.trainAudio.mute && game.cues.mute && game.music.mute, "audio mute controls all sources");
            game.ToggleAudio();
            Assert(!game.trainAudio.mute && !game.cues.mute && !game.music.mute, "audio unmute restores all sources");
            if (pad != null)
            {
                game.ToggleAudio();
                game.ToggleMotion();
                Assert(game.trainAudio.mute && game.ReducedMotion, "controller run is muted with reduced motion");
            }
            yield return Wait(0.25f);
            Vector3 frontClosed = game.doorLeft.localPosition, rearClosed = game.rearDoorLeft.localPosition;
            yield return Capture("01-menu");

            yield return Press(Key.E, () => game.hud.activeSelf && game.trainAudio.isPlaying);
            Assert(game.BeatIndex == 0 && game.motor.transform.position.z < -5, "journey starts at the rear entrance");
            Assert(!game.promptPlate.activeSelf || !game.promptText.text.Contains("Step back"),
                "Beat 0 offers no rear-door prompt");
            yield return Wait(0.8f);
            Assert(game.frontSignText.text == "EXIT" && game.clockText.text == "23:42", "Beat 0 anchors are authored");
            yield return Capture("02-beat0-baseline");
            Assert(game.memories.Length == 7 && game.memories.All(t => t && t.width == 1280) && game.memories.Distinct().Count() == 7, "seven distinct homecoming illustrations");
            Assert(game.footstep.name == "HeelLeft" && game.otherHeel.name == "HeelRight", "both heel samples bound");

            // Test handheld inspection of receipt on Beat 0.
            foreach (var wait in Examine(game, -2.65f, "receipt")) yield return wait;

            yield return Press(Key.Escape, () => game.pause.activeSelf);
            Assert(!game.trainAudio.isPlaying, "pause suspends train audio");
            yield return Press(Key.Escape, () => game.hud.activeSelf && game.trainAudio.isPlaying);

            yield return Walk(game, 5.9f);
            Assert(game.promptText.text.Contains("Step forward"), "front door prompt appears within reach");
            foreach (var wait in Cross(game, 0)) yield return wait;
            Assert(game.frontSignText.text == "EXIT" && game.clockText.text == "25:60",
                "Beat 1 shows the impossible clock");
            Assert(game.doorLeft.localPosition == frontClosed, "front door stays closed after crossing");
            Assert(game.receiptDuplicate.activeSelf, "Beat 1 duplicates the receipt");
            yield return Wait(0.4f);
            yield return Capture("03-beat1-anomaly");

            if (pad != null)
            {
                // CONTROLLER ROUTE: Happy Ending (Medium) — listen to every suspicion, inspect items held in hand, and reply to Ibu.
                yield return Walk(game, -0.5f);
                yield return () => game.whisperGroup.alpha > 0.6f;
                Assert(game.whisperText.text.Contains("turn back"), "Beat 1 whispering guides the turn-back");

                yield return HoldUntil(Key.S, () => game.Settled && game.SettleBlend > 0.92f);
                Assert(game.BeatIndex == 1 && game.Beats[1].isAnomaly, "settling never clears the anomaly decision");
                Assert(!game.receiptDuplicate.activeSelf && game.clockText.text == "23:42", "turning back clears the visible contradiction");
                Assert(game.outside.sharedMaterial.GetFloat("_Fracture") < .05f, "window distortion settles when facing back");
                Assert(game.InRearView, "camera eases into the rear framing");
                yield return Wait(0.2f);
                yield return Capture("04-beat1-turnback");
                yield return Walk(game, -.15f);
                Assert(game.receiptDuplicate.activeSelf && game.clockText.text == "25:60", "facing forward restores the clue");

                yield return Walk(game, -5.9f);
                Assert(game.promptText.text.Contains("Step back"), "rear door prompt appears inside the aisle");
                foreach (var wait in Cross(game, 1)) yield return wait;
                Assert(game.rearDoorLeft.localPosition == rearClosed && game.view.transform.forward.z > .7f, "rear door closes and next view faces forward");

                // Beat 2 (Normal -> Front)
                yield return Walk(game, 5.9f);
                foreach (var wait in Cross(game, 2)) yield return wait;

                // Beat 3 (Anomaly -> inspect coffee cup in hand, then turn back Rear)
                yield return Capture("04b-office");
                foreach (var wait in Examine(game, 1.25f, "coffee cups")) yield return wait;
                Assert(game.cupRow.activeSelf && game.Beats[3].isAnomaly, "Beat 3 authors the overtime cups as an anomaly");
                yield return Walk(game, -5.9f);
                foreach (var wait in Cross(game, 3)) yield return wait;

                // Beat 4 (Anomaly -> verify OVERTIME, turn back Rear)
                yield return Walk(game, 3.25f);
                Assert(game.frontSignText.text == "OVERTIME" && game.clockText.text == "23:40", "overtime sign and backwards clock");
                yield return Capture("05b-overtime");
                yield return HoldUntil(Key.S, () => game.Settled && game.SettleBlend > 0.92f);
                Assert(game.frontSignText.text == "EXIT", "turning restores the exit sign");
                yield return Walk(game, -5.9f);
                foreach (var wait in Cross(game, 4)) yield return wait;

                // Beat 5 (Normal -> inspect phone in hand & reply to Ibu, then Front)
                foreach (var wait in Examine(game, 4.72f, "phone", true)) yield return wait;
                yield return Walk(game, 5.9f);
                Assert(game.seatPhone.activeSelf && !game.seatPhoneScreen.enabled, "Beat 5 rests a face-down phone on bay 4");
                foreach (var wait in Cross(game, 5)) yield return wait;

                // Beat 6 (Anomaly -> see Shinigami tracking gaze, inspect coat in hand, turn back Rear -> Happy Ending!)
                yield return Walk(game, 2.5f);
                Assert(game.outside.sharedMaterial.GetFloat("_Fracture") > .7f, "the final approach fractures the windows");
                Assert(game.watcher.gameObject.activeSelf && game.clockText.text == "*(#$%" && game.patina.activeSelf && game.Wear > .7f, "watcher, coded clock and decay are visible together");
                yield return Capture("05c-still");
                foreach (var wait in Examine(game, 3.94f, "coat")) yield return wait;
                Assert(game.coatProp.activeSelf && game.seatPhoneScreen.enabled, "Beat 6 places the lit phone and folded coat");

                yield return HoldUntil(Key.S, () => game.Settled && game.SettleBlend > 0.92f);
                yield return Walk(game, -5.9f);
                Assert(!game.watcher.gameObject.activeSelf && game.Wear < .05f && game.clockText.text == "23:42", "retreat restores the train before the ending");
                foreach (var wait in Cross(game, 6)) yield return wait;

                Assert(game.IgnoredAnomalies == 0 && game.Replied && game.Outcome == LastTrain.Finale.Home, "attentive route with reply reaches Happy Ending (Medium)");
                yield return () => game.memoryImage.texture == game.reunion && game.fade.alpha < .01f;
                Assert(game.reunion && game.music.clip == game.homeTheme && game.music.isPlaying && !game.trainAudio.isPlaying, "home illustration and music");
                yield return Capture("home");

                yield return () => game.finished.activeSelf;
                Assert(game.endingTierLabel.text.Contains("HAPPY ENDING") && game.endingTrackerLabel.text.Contains("[02 Happy ✓]"), "Happy Ending badge and tracker updated");
                yield return Wait(0.3f);
                yield return Capture("09-finished-happy");
            }
            else
            {
                // KEYBOARD ROUTE: Bad Ending (Easy) by ignoring suspicions forward -> Replay -> Secret Ending 03 (Rare) via long looping + 3x Shinigami!
                // Beat 1 (Anomaly -> IGNORE suspicion and walk forward!)
                yield return Walk(game, 5.9f);
                yield return Press(Key.E, () => game.hud.activeSelf && game.BeatIndex == 2);
                Assert(game.IgnoredAnomalies == 1 && !game.Recalling, "ignoring Beat 1 anomaly advances without flashback");
                yield return Wait(0.6f);
                yield return Capture("05-ignored-forward");

                // Beat 2 (Normal -> Front)
                yield return Walk(game, 5.9f);
                foreach (var wait in Cross(game, 2)) yield return wait;

                // Beat 3 (Anomaly -> inspect coffee cup in hand, then IGNORE suspicion and walk forward!)
                foreach (var wait in Examine(game, 1.25f, "coffee cups")) yield return wait;
                yield return Walk(game, 5.9f);
                yield return Press(Key.E, () => game.hud.activeSelf && game.BeatIndex == 4);
                Assert(game.IgnoredAnomalies == 2, "ignoring Beat 3 anomaly increments IgnoredAnomalies");

                // Beat 4 (Anomaly -> IGNORE suspicion and walk forward!)
                yield return Walk(game, 5.9f);
                yield return Press(Key.E, () => game.hud.activeSelf && game.BeatIndex == 5);
                Assert(game.IgnoredAnomalies == 3, "ignoring Beat 4 anomaly increments IgnoredAnomalies");

                // Beat 5 (Normal -> inspect phone in hand without replying, then Front)
                foreach (var wait in Examine(game, 4.72f, "phone")) yield return wait;
                yield return Walk(game, 5.9f);
                foreach (var wait in Cross(game, 5)) yield return wait;

                // Beat 6 (Anomaly -> see Shinigami, inspect coat in hand, IGNORE suspicion forward -> Bad Ending 01 Easy!)
                yield return Walk(game, 2.5f);
                Assert(game.watcher.gameObject.activeSelf && game.clockText.text == "*(#$%", "watcher appears on final approach");
                yield return Capture("05c-still");
                foreach (var wait in Examine(game, 3.94f, "coat")) yield return wait;
                yield return Walk(game, 5.9f);
                yield return Press(Key.E, () => game.Terminal);

                Assert(game.Outcome == LastTrain.Finale.Exhausted && game.IgnoredAnomalies >= 4, "ignoring suspicions leads easily to Bad Ending 01");
                Assert(!game.trainAudio.isPlaying && !game.music.isPlaying, "rail audio stops when the carriage halts");
                Assert(game.view.transform.position.z < 3.5f, "ending opens on the wide terminal framing");

                yield return () => game.endingGroup.alpha > .85f;
                Assert(game.endingText.text == "Excuse me... final stop.", "staff subtitle is restrained and exact");
                yield return Capture("06-ending-staff");

                yield return () => game.endingText.text.Contains("Dispatch") && game.endingGroup.alpha > .85f;
                Assert(game.view.transform.position.z > 3f, "second shot pushes toward bay 4");
                yield return Capture("07-ending-slumped");

                yield return () => game.phoneNotice.alpha > 0.9f;
                Assert(game.phoneSender.text == "Ibu" && game.phoneBody.text == "Yuna, kamu di mana? Kamu nggak pulang hari ini?",
                    "phone notification sender and body are verbatim");
                Assert(game.seatPhoneScreen.enabled && game.phoneGlow.intensity > 0.02f, "phone screen lights softly");
                yield return Wait(1.2f);
                Assert(!game.trainAudio.isPlaying && !game.voice.isPlaying && !game.cues.isPlaying && !game.music.isPlaying, "all game sources silent during notification");
                var card = (RectTransform)game.phoneNotice.transform;
                Assert(card.rect.Contains(card.InverseTransformPoint(game.phoneBody.rectTransform.TransformPoint(game.phoneBody.rectTransform.rect.center))) &&
                    card.rect.Contains(card.InverseTransformPoint(game.phoneSender.rectTransform.TransformPoint(game.phoneSender.rectTransform.rect.center))),
                    "sender and notification body are inside the plate");
                yield return Capture("08-ending-phone");

                yield return () => game.finished.activeSelf;
                Assert(game.endingTierLabel.text.Contains("BAD ENDING") && game.endingTrackerLabel.text.Contains("[01 Bad ✓]"), "Bad Ending badge and tracker updated");
                yield return Wait(0.3f);
                yield return Capture("09-finished-bad");
            }

            // Replay reset check
            yield return Press(Key.E, () => game.hud.activeSelf && game.BeatIndex == 0);
            Assert(game.motor.transform.position.z < -5 && game.ConfusionLevel == 0
                && game.trainAudio.isPlaying && !game.seatPhone.activeSelf && !game.coatProp.activeSelf
                && !game.staffSilhouette.activeSelf && game.promptPlate && !game.promptPlate.activeSelf,
                "replay resets the journey, props and audio");
            Assert(game.doorLeft.localPosition == frontClosed && game.rearDoorLeft.localPosition == rearClosed,
                "replay closes the depot and rear doors");
            Assert(!game.Replied && game.Meetings == 0 && game.LoopCount == 0 && game.IgnoredAnomalies == 0 && game.Outcome == LastTrain.Finale.None,
                "fresh ending and loop state after replay");

            if (pad == null)
            {
                foreach (var wait in SecretLoopRoute(game)) yield return wait;
            }
            if (pad != null)
            {
                Assert(game.trainAudio.mute && game.ReducedMotion, "replay keeps comfort settings");
                game.ToggleAudio();
                game.ToggleMotion();
            }
            Debug.Log("[Last Train Editor QA] PASS — 3-tier endings, handheld prop inspection, Shinigami gaze, and replay verified.");
            game.OpenMenu();
        }

        private static IEnumerable<Func<bool>> SecretLoopRoute(LastTrain game)
        {
            // Advance cleanly to Beat 2 (Normal carriage), then deliberately loop 6 times via Rear Door to unlock Rare Secret Ending 03!
            yield return Walk(game, 5.9f);
            foreach (var wait in Cross(game, 0)) yield return wait;
            yield return Walk(game, -5.9f);
            foreach (var wait in Cross(game, 1)) yield return wait;
            Assert(game.BeatIndex == 2 && !game.Beats[2].isAnomaly, "arrived at Beat 2 normal car for deep secret looping");

            for (int loop = 1; loop <= 6; loop++)
            {
                yield return Walk(game, -5.9f);
                int targetLoop = loop;
                yield return Press(Key.E, () => game.LoopCount == targetLoop);
                if (loop % 2 == 0)
                {
                    int expectedMeetings = loop / 2;
                    yield return () => game.Meetings == expectedMeetings;
                    yield return Wait(.55f);
                    Assert(game.watcher.gameObject.activeSelf && !game.Recalling, "Shinigami sighting in loop " + loop + " (meeting " + expectedMeetings + "/3)");
                    yield return Capture("encounter-" + expectedMeetings);
                }
                if (loop < 6)
                {
                    yield return () => game.hud.activeSelf;
                    if (loop == 3) Assert(game.clockText.text == "00:00" && game.patina.activeSelf, "loop 3 glitches clock to 00:00 and decays normal car");
                    if (loop == 5) Assert(game.clockText.text == "*(#$%", "loop 5 glitches clock to coded symbols");
                }
            }
            yield return () => game.endingGroup.alpha > .85f;
            Assert(game.Outcome == LastTrain.Finale.Missing && !game.character.gameObject.activeSelf && game.clockText.text == "00:00",
                "6th loop / 3rd Shinigami sighting unlocks Secret Ending 03");
            yield return Capture("empty-car");
            yield return () => game.finished.activeSelf;
            Assert(game.endingTierLabel.text.Contains("SECRET ENDING UNLOCKED") && game.endingTrackerLabel.text.Contains("[03 Secret ★]"),
                "Secret Ending 03 celebratory gold badge and tracker displayed");
            yield return Capture("secret-ending-03");
            yield return Press(Key.E, () => game.hud.activeSelf);
            Assert(game.character.gameObject.activeSelf && game.Meetings == 0 && game.LoopCount == 0, "replay restores Yuna and resets loop counter");
        }

        private static IEnumerable<Func<bool>> Examine(LastTrain game, float z, string item, bool sendReply = false)
        {
            yield return Walk(game, z);
            Assert(game.promptText.text.Contains("Examine " + item), "available interaction: " + item);
            float before = game.motor.transform.position.z;
            yield return Press(Key.E, () => game.Inspecting);
            yield return Wait(.75f);
            Assert(game.detailLine.text.Length > 12 && game.inspection.activeSelf && Mathf.Abs(game.motor.transform.position.z - before) < .05f,
                "inspection holds position: " + item);
            Assert(game.HandHoldingProp && game.HeldPropTransform != null && game.heroAnimator.GetBool("Inspect"),
                "Yuna plays Inspect pose and physically holds item: " + item);
            if (game.HandSocket && game.HeldPropTransform)
            {
                float handDist = Vector3.Distance(game.HandSocket.position, game.HeldPropTransform.position);
                Assert(handDist < 0.30f, $"held {item} stays anchored near Yuna's hand ({handDist:F3} m)");
            }
            yield return Capture("item-" + item.Replace(' ', '-'));
            if (sendReply && item == "phone")
            {
                yield return Press(Key.R, () => game.Replied);
                Assert(!game.replyButton.gameObject.activeSelf && (game.detailLine.text.Contains("Sent") || game.detailLine.text.Contains("Terkirim")), "reply confirmed");
                yield return Capture("reply");
            }
            yield return Press(item == "receipt" ? Key.Escape : Key.E, () => game.hud.activeSelf);
            Assert(!game.HandHoldingProp && !game.heroAnimator.GetBool("Inspect"), "closing inspection returns item to seat: " + item);
        }

        private static IEnumerable<Func<bool>> Cross(LastTrain game, int from)
        {
            yield return Press(Key.E, () => game.gangway.gameObject.activeSelf);
            yield return Wait(1.38f);
            Assert(game.fade.alpha < .01f && game.gangway.Find("Adjacent carriage").gameObject.activeInHierarchy, "visible passage at crossing " + from);
            if (from < 2) yield return Capture("passage-" + from);
            yield return () => game.Recalling;
            Assert(game.memoryImage.texture == game.memories[from] && game.memoryLine.text.Length > 10, "memory after correct choice " + from);
            if (from == 0 || from == 6) yield return Capture("memory-" + (from + 1));
            if (from != 6)
            {
                yield return Wait(1.12f);
                yield return Press(Key.E, () => game.hud.activeSelf && game.BeatIndex == from + 1);
            }
            else yield return () => game.Terminal;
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
                    if (pad != null)
                    {
                        pad.MakeCurrent();
                        if (pad.leftStick.ReadValue().sqrMagnitude < .5f) Hold(key);
                    }
                    else if (!keyboard[key].isPressed) Hold(key);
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

        private static void Hold(params Key[] keys)
        {
            if (pad == null)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                return;
            }
            var input = new GamepadState();
            if (keys.Contains(Key.W)) input.leftStick = Vector2.up;
            if (keys.Contains(Key.S)) input.leftStick = Vector2.down;
            if (keys.Contains(Key.E)) input = input.WithButton(GamepadButton.South);
            if (keys.Contains(Key.R)) input = input.WithButton(GamepadButton.West);
            if (keys.Contains(Key.Escape)) input = input.WithButton(GamepadButton.Start);
            InputSystem.QueueStateEvent(pad, input);
        }

        private static void Assert(bool result, string description)
        {
            if (!result) throw new InvalidOperationException($"[Last Train Editor QA] FAIL — {description}");
            Debug.Log($"[Last Train Editor QA] PASS — {description}");
        }

        private static Func<bool> Capture(string name)
        {
            string folder = pad == null ? "Docs/EndingScreenshots" : "Docs/EndingScreenshots/Controller";
            Directory.CreateDirectory(folder);
            string path = Path.GetFullPath(Path.Combine(folder, $"{name}.png"));
            DateTime prior = File.GetLastWriteTimeUtc(path);
            ScreenCapture.CaptureScreenshot(path);
            double requested = EditorApplication.timeSinceStartup;
            return () =>
            {
                if (File.Exists(path) && File.GetLastWriteTimeUtc(path) != prior) return true;
                if (EditorApplication.timeSinceStartup - requested > 3)
                    throw new TimeoutException("No Game View frame saved for " + name);
                return false;
            };
        }
    }
}
