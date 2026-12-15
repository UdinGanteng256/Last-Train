using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Unity.Profiling;

namespace LastTrainGame
{
    public sealed partial class LastTrain : MonoBehaviour
    {
        private enum ScreenState { Menu, Ride, Inspect, Transition, Pause, Credits, Settings, TerminalEnding, Finished }

        [Serializable]
        public sealed class Beat
        {
            public string carLabel = "01";
            public string clockStart = "23:42";
            public bool isAnomaly;
            public string anomalyKind;
            public string frontSign = "EXIT";
            [TextArea] public string whisper;
            public Color wash = Color.white;
            public Color outside = Color.white;
            public float travelSpeed = 0.95f;
            [Range(0, 1)] public float trainVolume = 0.30f;
            public bool clockCountsBack;
            public bool echoFootsteps;
            public int dimmedLamps;
            // P0.1/P0.3: Per-anomaly tell gates so normal anomalies never leak global tells on frame 1.
            public bool enablePatina;
            public bool enableWindowFracture;
            public bool enableStrapAnomaly;
            public bool deadStrapsMode;
            public bool backwardDust;
            public bool hideCatenaryPoles;
            public bool windowWatcher;
            public bool hasPhone;
        }

        public bool useDeterministicQAOrder;

        public Beat[] beats;
        public CharacterController motor;
        public Transform character;
        public Transform leftLeg, rightLeg, leftArm, rightArm, ponytail;
        public Animator heroAnimator;
        public Camera view;
        public Transform exit, rearExit, doorLeft, doorRight, rearDoorLeft, rearDoorRight;
        public Renderer outside;
        public Light carriageLight, endingLight;
        public GameObject receipt, receiptDuplicate, cupRow, seatPhone, coatProp, staffSilhouette;
        public Renderer seatPhoneScreen;
        public Light phoneGlow;
        public Renderer[] dimmedLamps;
        public Text frontSignText, clockText, carNumberText;
        public TrainAtmosphere atmosphere;
        public TrainUIPolish uiPolish;
        public CanvasGroup fade;
        public GameObject menu, hud, pause, credits, settings, finished, ending;
        public TrainSettingsController settingsController;
        public GameObject promptPlate;
        public Button promptButton;
        public Text promptText, endingText;
        public CanvasGroup endingGroup, whisperGroup, phoneNotice;
        public Text whisperText, phoneSender, phoneBody;
        public Text menuAudioText, menuMotionText, pauseAudioText, pauseMotionText;
        public Button playButton, resumeButton, backButton, replayButton, settingsDefaultButton;
        public AudioSource trainAudio, cues, music, voice;
        public AudioClip footstep, door, confirm, chime;
        public AudioMixerSnapshot[] chapterMix;

        public Beat[] Beats => beats;
        public int BeatIndex => beatIndex;
        public int ConfusionLevel => confusionLevel;
        public bool Settled => settled;
        public bool Terminal => state == ScreenState.TerminalEnding;
        public bool InRearView => cameraRearBlend > 0.5f;
        public float SettleBlend => settle;
        public bool ReducedMotion => reducedMotion;
        public float TravelSpeed => travelSpeed;
        public bool IsRiding => state == ScreenState.Ride;
        public bool IsPaused => state == ScreenState.Pause;
        public bool IsAnomalyActive => state == ScreenState.Ride && Current != null && Current.isAnomaly;
        public Beat CurrentBeat => beats != null && beats.Length > 0 ? Current : null;
        public float WalkBlend => walkBlend;
        public GameObject CurrentNearestObject => state == ScreenState.Ride ? NearestObject() : null;
        public float MusicVolumeScale { get; set; } = 1f;
        public float AmbienceVolumeScale { get; set; } = 1f;
        public float SfxVolumeScale { get; set; } = 1f;
        public int LanguageIndex => settingsController ? settingsController.LanguageIndex : 0;

        private const float Beginning = -5.25f;
        private const float WalkSpeed = 1.88f;
        private const float BriskWalkSpeed = 2.35f;
        private const float ConfusedWalkSpeed = 1.58f;
        private const float InspectRange = 1.17f;
        private const float FaceBackDot = 0.55f;
        private const float FaceBackHold = 0.28f;
        private const string PrefRunsCompleted = "LastTrain.RunsCompleted";
        private const string PrefSeenAnomalies = "LastTrain.SeenAnomalies";

        private ScreenState state;
        private ScreenState creditReturn, pauseReturn, settingsReturn;
        private int beatIndex, confusionLevel, clockStep;
        private bool muted, reducedMotion, usingPad;
        private bool settled, whisperPending;
        private float facingBackTime, settle, whisperCountdown, whisperTimer;
        private float landscapeTravel, travelSpeed, elapsed, footsteps, animationTime, walkBlend;
        private float clockTimer, chimeTimer, echoTimer;
        private float cameraRearBlend, cameraTransition = 0.38f;
        private readonly HashSet<string> usedAnomaliesThisRun = new();
        private bool transitionMissedRetry;
        private float endingElapsed;
        private int endingShot = -1;
        private int approachSteps;
        private Vector3 phoneRest;
        private bool calmClues;
        private Vector3 cameraVelocity;
        private Vector3 leftClosed, rightClosed, rearLeftClosed, rearRightClosed;
        private Material backdrop;
        private Color currentWash, currentSky;
        private Color defaultAmbient;
        private AudioClip humClip;
        private MaterialPropertyBlock lampBlock, screenBlock;
        private int clockBaseSize = 107;
        private int signBaseSize = 41;
        private bool showStats;
        private float statsTime;
        private int statsFrames;
        private ProfilerRecorder drawCalls, triangles;

        private bool transitionFront, transitionAdvance, transitionToEnding, transitionPayload, transitionIgnored;


        private readonly Dictionary<string, Quaternion> endingRest = new();
        private Transform endingHand;

        private Beat Current => beats[Mathf.Clamp(beatIndex, 0, beats.Length - 1)];
        private static readonly Color ScreenLit = new(0.788f, 0.839f, 0.949f, 1);
        private static readonly Color LampBase = new(0.949f, 0.878f, 0.863f, 1);
        private static readonly Color LampDim = new(0.490f, 0.541f, 0.518f, 1);

        private void Start()
        {
            EnsureBeats();
            patinaInstance = new Material(patinaMaterial);
            foreach (var layer in patina.GetComponentsInChildren<Renderer>(true))
            {
                Material[] slots = layer.sharedMaterials;
                for (int i=0; i<slots.Length; i++) slots[i]=patinaInstance;
                layer.sharedMaterials=slots;
            }
            leftClosed = doorLeft ? doorLeft.localPosition : Vector3.zero;
            rightClosed = doorRight ? doorRight.localPosition : Vector3.zero;
            rearLeftClosed = rearDoorLeft ? rearDoorLeft.localPosition : Vector3.zero;
            rearRightClosed = rearDoorRight ? rearDoorRight.localPosition : Vector3.zero;
            backdrop = outside ? outside.material : null;
            if (seatPhone) phoneRest = seatPhone.transform.position;
            defaultAmbient = RenderSettings.ambientLight;
            lampBlock = new MaterialPropertyBlock();
            if (clockText) clockBaseSize = clockText.fontSize;
            if (frontSignText) signBaseSize = frontSignText.fontSize;
            showStats = Debug.isDebugBuild || Application.absoluteURL.Contains("qa=1");
            if (showStats)
            {
                drawCalls = ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
                triangles = ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            }
            if (settingsController) settingsController.LoadSavedSettings();
            OpenMenu();
        }

        private void OnDestroy()
        {
            if (drawCalls.Valid) drawCalls.Dispose();
            if (triangles.Valid) triangles.Dispose();
            if (patinaInstance) Destroy(patinaInstance);
            if (backdrop) Destroy(backdrop);
            if (humClip) Destroy(humClip);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.12f);
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool pressedE = keyboard != null && keyboard.eKey.wasPressedThisFrame;
            bool gamepadInteract = pad != null && pad.buttonSouth.wasPressedThisFrame;
            bool interact = pressedE || gamepadInteract;
            if (pad != null && (gamepadInteract || pad.leftStick.ReadValue().sqrMagnitude > .1f || pad.startButton.wasPressedThisFrame)) usingPad = true;
            if (keyboard != null && keyboard.anyKey.isPressed) usingPad = false;
            bool escapeKey = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool padStart = pad != null && pad.startButton.wasPressedThisFrame;
            bool escape = escapeKey || padStart;

            // The UI input module already submits the focused button on gamepad South.
            KeepSelection();

            switch (state)
            {
                case ScreenState.Ride:
                    if (escape) OpenPause();
                    else
                    {
                        Move(keyboard, dt);
                        UpdateRide(dt);
                        CheckDoors(interact && consumedSubmitFrame != Time.frameCount);
                        MeasureRide();
                    }
                    break;
                case ScreenState.Transition:
                    if (transitionAdvance && !transitionIgnored && !transitionPayload) Cross(dt, interact);
                    else UpdateTransition(dt);
                    break;
                case ScreenState.Inspect:
                    if (escape) CloseInspection();
                    else if (keyboard?.rKey.wasPressedThisFrame==true || pad?.buttonWest.wasPressedThisFrame==true) SendReply();
                    else if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Menu:
                    if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Pause:
                    if (escape) Resume();
                    else if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Credits:
                    if (escape) CloseCredits();
                    else if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Settings:
                    if (escape)
                    {
                        if (settingsController) settingsController.Back();
                        else CloseSettings();
                    }
                    else if (pressedE) SubmitSelected();
                    break;
                case ScreenState.TerminalEnding:
                    UpdateEnding(dt);
                    break;
                case ScreenState.Finished:
                    if (escape) OpenMenu();
                    else if (pressedE) SubmitSelected();
                    break;
            }

            if (state != ScreenState.Ride) walkBlend = Mathf.MoveTowards(walkBlend, 0, dt * 7);
            if (state == ScreenState.Pause) return;
            Animate(dt);
            UpdateHaunting();
            UpdateMood(dt);
            UpdateCamera(dt);
        }

        public void Begin()
        {
            ResetJourney();
            SetScreen(ScreenState.Ride);
            if (trainAudio.clip) trainAudio.Play();
            PlayCue(confirm, 0.42f);
        }

        public void OpenMenu()
        {
            ResetJourney();
            SetScreen(ScreenState.Menu);
        }

        public void OpenPause()
        {
            if (state != ScreenState.Ride) return;
            pauseReturn = state;
            trainAudio.Pause();
            music.Pause();
            cues.Pause();
            voice.Pause();
            SetScreen(ScreenState.Pause);
        }

        public void Resume()
        {
            if (state != ScreenState.Pause) return;
            trainAudio.UnPause();
            music.UnPause();
            cues.UnPause();
            voice.UnPause();
            SetScreen(pauseReturn);
        }

        public void OpenCredits()
        {
            if (state != ScreenState.Menu && state != ScreenState.Finished) return;
            creditReturn = state;
            SetScreen(ScreenState.Credits);
        }

        public void CloseCredits()
        {
            if (state == ScreenState.Credits) SetScreen(creditReturn);
        }

        public void OpenSettings()
        {
            if (state != ScreenState.Menu && state != ScreenState.Pause) return;
            settingsReturn = state;
            SetScreen(ScreenState.Settings);
            if (settingsController) settingsController.OnSettingsOpened();
        }

        public void CloseSettings()
        {
            if (state == ScreenState.Settings) SetScreen(settingsReturn);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void ToggleAudio()
        {
            muted = !muted;
            trainAudio.mute = cues.mute = music.mute = voice.mute = muted;
            string label = muted ? "Sound  /  Off" : "Sound  /  On";
            if (menuAudioText) menuAudioText.text = label;
            if (pauseAudioText) pauseAudioText.text = label;
        }

        public void ToggleMotion() => SetReducedMotion(!reducedMotion);

        public void SetReducedMotion(bool enabled)
        {
            reducedMotion = enabled;
            string label = reducedMotion ? "Motion  /  Reduced" : "Motion  /  Full";
            if (menuMotionText) menuMotionText.text = label;
            if (pauseMotionText) pauseMotionText.text = label;
        }

        public void ActivatePrompt()
        {
            if (state != ScreenState.Ride || consumedSubmitFrame == Time.frameCount) return;
            CheckDoors(true);
        }

        // Kept for the authored pointer component. The observation loop has no hold gesture.
        public void HoldPressed() { }
        public void HoldReleased() { }

        private void SubmitSelected()
        {
            var events = EventSystem.current;
            if (!events) return;
            GameObject selected = events.currentSelectedGameObject;
            if (!selected || !selected.activeInHierarchy)
            {
                Button fallback = DefaultButton();
                if (!fallback || !fallback.isActiveAndEnabled) return;
                fallback.Select();
                selected = fallback.gameObject;
            }
            ExecuteEvents.Execute(selected, new BaseEventData(events), ExecuteEvents.submitHandler);
        }

        private Button DefaultButton()
        {
            switch (state)
            {
                case ScreenState.Inspect: return closeDetail;
                case ScreenState.Menu: return playButton;
                case ScreenState.Pause: return resumeButton;
                case ScreenState.Credits: return backButton;
                case ScreenState.Settings: return settingsDefaultButton;
                case ScreenState.Finished: return replayButton;
                default: return null;
            }
        }

        private void KeepSelection()
        {
            var events = EventSystem.current;
            if (!events) return;
            GameObject selected = events.currentSelectedGameObject;
            if (selected && selected.activeInHierarchy) return;
            Button fallback = DefaultButton();
            if (fallback && fallback.isActiveAndEnabled) fallback.Select();
        }

        private void ResetJourney()
        {
            trainAudio.Stop();
            music.Stop();
            cues.Stop();
            voice.Stop();
            Meetings=0;
            Replied=false;
            Outcome=Finale.None;
            character.gameObject.SetActive(true);
            ResetMemories();
            landscapeTravel = 0;
            travelSpeed = 0.95f;
            elapsed = footsteps = animationTime = walkBlend = 0;
            clockTimer = chimeTimer = echoTimer = 0;
            beatIndex = 0;
            confusionLevel = 0;
            clockStep = 0;
            settled = whisperPending = false;
            facingBackTime = settle = whisperCountdown = whisperTimer = 0;
            cameraRearBlend = 0;
            endingElapsed = 0;
            endingShot = -1;
            approachSteps = 0;
            endingRest.Clear();
            endingHand = null;
            transitionPayload = false;
            transitionIgnored = false;
            SetDoorOpen(true, 0);
            SetDoorOpen(false, 0);
            if (receipt) receipt.SetActive(true);
            beats = useDeterministicQAOrder ? CreateBeats() : BuildRunBeats();
            ApplyBeat();
            motor.enabled = false;
            motor.transform.position = new Vector3(0, 0.025f, Beginning);
            motor.transform.rotation = Quaternion.identity;
            motor.enabled = true;
            character.localPosition = Vector3.zero;
            character.localRotation = Quaternion.identity;
            character.localScale = Vector3.one;
            if (heroAnimator)
            {
                heroAnimator.enabled = true;
                heroAnimator.Rebind();
            }
            RenderSettings.ambientLight = defaultAmbient;
            if (carriageLight) carriageLight.intensity = 1.55f;
            if (endingLight) endingLight.intensity = 0;
            if (endingGroup) endingGroup.alpha = 0;
            if (whisperGroup) whisperGroup.alpha = 0;
            if (phoneNotice) phoneNotice.alpha = 0;
            if (staffSilhouette) staffSilhouette.SetActive(false);
            if (phoneGlow) phoneGlow.intensity = 0;
            if (receiptDuplicate) receiptDuplicate.SetActive(false);
            if (cupRow) cupRow.SetActive(false);
            if (coatProp) coatProp.SetActive(false);
            if (seatPhoneScreen)
            {
                seatPhoneScreen.enabled = false;
                seatPhoneScreen.SetPropertyBlock(null);
            }
            if (seatPhone) seatPhone.SetActive(false);
            if (fade)
            {
                fade.alpha = 0;
                fade.blocksRaycasts = false;
            }
            SetPrompt("");
            if (view)
            {
                view.fieldOfView = 57;
                view.transform.position = RideCameraPosition();
                cameraVelocity = Vector3.zero;
            }
            currentWash = Current.wash;
            currentSky = Current.outside;
            trainAudio.volume = Current.trainVolume * AmbienceVolumeScale;
        }

        private void EnsureBeats()
        {
            if (beats != null && beats.Length == 7) return;
            beats = CreateBeats();
        }

        public static Beat[] CreateBeats() => new[]
        {
            MakeBeat("01", "23:42", false, "", "EXIT", "whisper.beat1", "#a8b9ea", "#304a7c", 0.95f, 0.30f),
            MakeBeat("02", "25:60", true, "receipts", "EXIT", "whisper.beat2", "#a5b6e4", "#2e4777", -0.35f, 0.22f, fracture: true),
            MakeBeat("03", "23:47", false, "", "EXIT", "whisper.beat3", "#a8b9ea", "#304a7c", 0.95f, 0.28f),
            MakeBeat("04", "23:51", true, "office", "EXIT", "", "#8f958f", "#20252f", 0.66f, 0.16f, lamps: 3),
            MakeBeat("05", "23:42", true, "overtime", "OVERTIME", "", "#8b93a1", "#05070e", 0.08f, 0.18f, clocksBack: true, echo: true),
            MakeBeat("06", "23:54", false, "phone", "EXIT", "whisper.beat6", "#b4bfd8", "#304a7c", 0.95f, 0.27f, hasPhone: true),
            MakeBeat("07", "--:--", true, "self", "EXIT", "", "#a4aec4", "#05070e", 0f, 0.04f, patina: true, fracture: true, hasPhone: true)
        };

        private static readonly string[] SubtleDeck = { "receipts_only", "dead_straps", "wrong_car", "delayed_heel" };
        private static readonly string[] MediumDeck = { "receipts", "office", "overtime", "impossible_station", "early_coat" };
        private static readonly string[] ClimaxDeck = { "self", "window_watcher", "corrosion" };

        private Beat[] BuildRunBeats()
        {
            usedAnomaliesThisRun.Clear();
            bool firstRun = PlayerPrefs.GetInt(PrefRunsCompleted, 0) == 0;
            var seen = LoadSeenAnomalies();
            var rng = new System.Random(Environment.TickCount ^ UnityEngine.Random.Range(1, 99999));

            var result = new Beat[7];
            // Car 01: Guaranteed clean baseline anchor
            result[0] = MakeNormalBeat("01", "23:42", firstRun ? "whisper.beat1" : "", false);

            // Car 02: Curated Run-1 anomaly teaches turn-back; randomized on repeat runs
            if (firstRun)
            {
                result[1] = CreateAnomalyBeat("02", "23:45", "receipts", "whisper.beat2", false);
                usedAnomaliesThisRun.Add("receipts");
            }
            else if (rng.NextDouble() < 0.60)
            {
                string pick = PickFromPool(rng, seen, SubtleDeck, MediumDeck);
                result[1] = CreateAnomalyBeat("02", "23:45", pick, "", false);
            }
            else
            {
                result[1] = MakeNormalBeat("02", "23:45", "", false);
            }

            // Cars 03-05: Curated randomized spine guaranteeing variety & breathing room
            string[] normalClocks = { "23:47", "23:50", "23:52" };
            int anomalyCount = result[1].isAnomaly ? 1 : 0;
            int normalCount = result[1].isAnomaly ? 0 : 1;

            for (int slot = 2; slot <= 4; slot++)
            {
                string car = $"{slot + 1:00}";
                string clk = normalClocks[slot - 2];
                bool forceAnomaly = (slot == 4 && anomalyCount < 2);
                bool forceNormal = (slot == 4 && normalCount < 1) || (slot == 3 && result[1].isAnomaly && result[2].isAnomaly);
                bool makeAnomaly = forceAnomaly || (!forceNormal && rng.NextDouble() < 0.58);

                if (makeAnomaly)
                {
                    string pick = slot == 2
                        ? PickFromPool(rng, seen, SubtleDeck, MediumDeck)
                        : PickFromPool(rng, seen, MediumDeck, SubtleDeck);
                    result[slot] = CreateAnomalyBeat(car, clk, pick, "", false);
                    anomalyCount++;
                }
                else
                {
                    result[slot] = MakeNormalBeat(car, clk, slot == 2 ? "whisper.beat3" : "", false);
                    normalCount++;
                }
            }

            // Car 06: Story Anchor (Ibu's phone ALWAYS present on bay 4!) — 60% Normal / 40% Subtle Anomaly
            if (rng.NextDouble() < 0.40 && normalCount >= 2)
            {
                string pick = PickFromPool(rng, seen, SubtleDeck, null);
                result[5] = CreateAnomalyBeat("06", "23:54", pick, "whisper.beat6", true);
                anomalyCount++;
            }
            else
            {
                result[5] = MakeNormalBeat("06", "23:54", "whisper.beat6", true);
                normalCount++;
            }

            // Car 07: Climax Car (Tier 3 pool, or rare 20% nerve-wracking clean Normal on repeat runs!)
            bool cleanFinal = !firstRun && anomalyCount >= 3 && rng.NextDouble() < 0.20;
            if (cleanFinal)
            {
                result[6] = MakeNormalBeat("07", "23:58", "", false);
            }
            else
            {
                string pick = firstRun ? "self" : PickFromPool(rng, seen, ClimaxDeck, null);
                result[6] = CreateAnomalyBeat("07", "23:58", pick, "", pick == "self");
            }

            return result;
        }

        private Beat RerollCurrentBeat()
        {
            var seen = LoadSeenAnomalies();
            var rng = new System.Random(Environment.TickCount ^ (beatIndex * 7919 + IgnoredAnomalies * 313));
            string car = $"{beatIndex + 1:00}";
            string clk = beatIndex switch { 1 => "23:45", 2 => "23:47", 3 => "23:50", 4 => "23:52", 5 => "23:54", _ => "23:58" };
            bool keepPhone = beatIndex == 5;

            // Roll a fresh normal or unseen anomaly so failing an anomaly forces genuine re-observation!
            if (beatIndex < 6 && rng.NextDouble() < 0.38)
                return MakeNormalBeat(car, clk, "", keepPhone);

            string pick = beatIndex == 6
                ? PickFromPool(rng, seen, ClimaxDeck, MediumDeck)
                : beatIndex == 5
                ? PickFromPool(rng, seen, SubtleDeck, null)
                : PickFromPool(rng, seen, SubtleDeck, MediumDeck);
            return CreateAnomalyBeat(car, clk, pick, "", keepPhone || pick == "self");
        }

        private string PickFromPool(System.Random rng, HashSet<string> seen, string[] primary, string[] secondary)
        {
            var candidates = new List<string>();
            void Collect(string[] pool, bool unseenOnly)
            {
                if (pool == null) return;
                foreach (string id in pool)
                {
                    if (usedAnomaliesThisRun.Contains(id)) continue;
                    if (unseenOnly && seen.Contains(id)) continue;
                    if (!candidates.Contains(id)) candidates.Add(id);
                }
            }
            Collect(primary, true);
            if (candidates.Count == 0) Collect(secondary, true);
            if (candidates.Count == 0) Collect(primary, false);
            if (candidates.Count == 0) Collect(secondary, false);
            if (candidates.Count == 0) return "office";

            string chosen = candidates[rng.Next(candidates.Count)];
            usedAnomaliesThisRun.Add(chosen);
            return chosen;
        }

        private static HashSet<string> LoadSeenAnomalies()
        {
            var set = new HashSet<string>();
            string raw = PlayerPrefs.GetString(PrefSeenAnomalies, "");
            if (string.IsNullOrEmpty(raw)) return set;
            foreach (string entry in raw.Split(','))
                if (!string.IsNullOrWhiteSpace(entry)) set.Add(entry.Trim());
            return set;
        }

        private static void MarkAnomalySeen(string kind)
        {
            if (string.IsNullOrEmpty(kind) || kind == "phone") return;
            var set = LoadSeenAnomalies();
            if (!set.Add(kind)) return;
            PlayerPrefs.SetString(PrefSeenAnomalies, string.Join(",", set));
        }

        private static Beat MakeNormalBeat(string car, string clock, string whisperKey, bool hasPhone)
            => MakeBeat(car, clock, false, hasPhone ? "phone" : "", "EXIT", whisperKey, "#a8b9ea", "#304a7c", 0.95f, 0.28f, hasPhone: hasPhone);

        private static Beat CreateAnomalyBeat(string car, string normalClock, string kind, string whisperKey, bool hasPhone)
        {
            return kind switch
            {
                "receipts" => MakeBeat(car, "25:60", true, "receipts", "EXIT", whisperKey, "#a5b6e4", "#2e4777", -0.35f, 0.22f, fracture: true, hasPhone: hasPhone),
                "receipts_only" => MakeBeat(car, normalClock, true, "receipts_only", "EXIT", whisperKey, "#a8b9ea", "#304a7c", 0.95f, 0.28f, hasPhone: hasPhone),
                "dead_straps" => MakeBeat(car, normalClock, true, "dead_straps", "EXIT", whisperKey, "#a8b9ea", "#304a7c", 0.95f, 0.27f, strapAnomaly: true, deadStraps: true, hasPhone: hasPhone),
                "wrong_car" => MakeBeat(car == "02" ? "09" : "01", StepClock(normalClock, 3), true, "wrong_car", "EXIT", whisperKey, "#a8b9ea", "#304a7c", 0.95f, 0.27f, hasPhone: hasPhone),
                "delayed_heel" => MakeBeat(car, normalClock, true, "delayed_heel", "EXIT", whisperKey, "#a6b5e2", "#2c4472", 0.95f, 0.24f, echo: true, backwardDust: true, hasPhone: hasPhone),
                "office" => MakeBeat(car, normalClock, true, "office", "EXIT", whisperKey, "#8f958f", "#20252f", 0.66f, 0.16f, lamps: 3, hasPhone: hasPhone),
                "overtime" => MakeBeat(car, "23:42", true, "overtime", "OVERTIME", whisperKey, "#8b93a1", "#05070e", 0.08f, 0.18f, clocksBack: true, echo: true, hasPhone: hasPhone),
                "impossible_station" => MakeBeat(car, "00:00", true, "impossible_station", "00:00", whisperKey, "#8c96ae", "#070a14", 0.55f, 0.14f, fracture: true, hidePoles: true, hasPhone: hasPhone),
                "early_coat" => MakeBeat(car, normalClock, true, "early_coat", "EXIT", whisperKey, "#a0acc9", "#253960", 0.85f, 0.23f, hasPhone: hasPhone),
                "window_watcher" => MakeBeat(car, "23:59", true, "window_watcher", "EXIT", whisperKey, "#929db8", "#0a0e1a", 0.02f, 0.07f, windowWatcher: true, hasPhone: hasPhone),
                "corrosion" => MakeBeat(car, normalClock, true, "corrosion", "EXIT", whisperKey, "#969eb0", "#172034", 0.72f, 0.16f, patina: true, fracture: true, strapAnomaly: true, hasPhone: hasPhone),
                _ => MakeBeat(car, "--:--", true, "self", "EXIT", whisperKey, "#a4aec4", "#05070e", 0f, 0.04f, patina: true, fracture: true, hasPhone: true)
            };
        }

        private static Beat MakeBeat(string car, string clock, bool anomaly, string kind, string sign, string whisper,
            string wash, string sky, float travel, float volume, int lamps = 0, bool clocksBack = false, bool echo = false,
            bool patina = false, bool fracture = false, bool strapAnomaly = false, bool deadStraps = false,
            bool backwardDust = false, bool hidePoles = false, bool windowWatcher = false, bool hasPhone = false)
            => new()
            {
                carLabel = car, clockStart = clock, isAnomaly = anomaly, anomalyKind = kind, frontSign = sign,
                whisper = whisper, wash = ColorOf(wash), outside = ColorOf(sky), travelSpeed = travel,
                trainVolume = volume, dimmedLamps = lamps, clockCountsBack = clocksBack, echoFootsteps = echo,
                enablePatina = patina, enableWindowFracture = fracture, enableStrapAnomaly = strapAnomaly,
                deadStrapsMode = deadStraps, backwardDust = backwardDust, hideCatenaryPoles = hidePoles,
                windowWatcher = windowWatcher, hasPhone = hasPhone
            };

        private static Color ColorOf(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color result);
            return result;
        }

        private void ApplyBeat()
        {
            seenThisVisit=false;
            cameraRearBlend = 0;
            travelSpeed = Current.travelSpeed;
            if (view) view.transform.rotation = Quaternion.LookRotation(new Vector3(.12f, 1.04f, Beginning + 1.52f) - RideCameraPosition());
            calmClues = false;
            settled = false;
            settle = 0;
            facingBackTime = 0;
            clockStep = 0;
            clockTimer = 0;
            chimeTimer = 0;
            echoTimer = 0;
            whisperPending = !string.IsNullOrEmpty(Current.whisper);
            whisperCountdown = beatIndex == 0 ? 0.7f : 0.5f;
            whisperTimer = 0;
            if (whisperGroup) whisperGroup.alpha = 0;
            if (clockText) clockText.text = Current.clockStart;
            string resolvedSign = Current.frontSign == "OVERTIME" ? TrainCopy.Get("sign.overtime") : Current.frontSign;
            if (frontSignText) frontSignText.text = resolvedSign;
            if (carNumberText) carNumberText.text = LoopCount >= 3 ? "CAR 00" : $"CAR {Current.carLabel}";
            ApplyClueEmphasis();
            bool dupReceipt = Current.anomalyKind == "receipts" || Current.anomalyKind == "receipts_only";
            if (receiptDuplicate) receiptDuplicate.SetActive(dupReceipt);
            if (cupRow) cupRow.SetActive(Current.anomalyKind == "office");
            if (coatProp) coatProp.SetActive(Current.anomalyKind == "self" || Current.anomalyKind == "early_coat");
            bool phoneSeat = Current.hasPhone || Current.anomalyKind == "phone" || Current.anomalyKind == "self";
            if (seatPhone)
            {
                seatPhone.transform.position = phoneRest;
                seatPhone.SetActive(phoneSeat);
                seatPhone.transform.localRotation = Current.anomalyKind == "self" ? Quaternion.identity : Quaternion.Euler(180, 0, 0);
            }
            if (seatPhoneScreen)
            {
                seatPhoneScreen.SetPropertyBlock(null);
                seatPhoneScreen.enabled = Current.anomalyKind == "self";
            }
            if (phoneGlow) { phoneGlow.transform.position = phoneRest + Vector3.up * .13f; phoneGlow.intensity = Current.anomalyKind == "self" ? .075f : 0; }
            if (staffSilhouette) staffSilhouette.SetActive(false);
            if (music && Current.anomalyKind != "office" && music.isPlaying) music.Stop();
            if (Current.isAnomaly) MarkAnomalySeen(Current.anomalyKind);
            SetPrompt("");
            trainAudio.pitch = ConfusionPitch;
        }

        private float ConfusionPitch => confusionLevel >= 2 ? 0.94f : confusionLevel == 1 ? 0.97f : 1f;

        private void ApplyClueEmphasis()
        {
            int boost = confusionLevel >= 2 ? 1 : 0;
            if (clockText) clockText.fontSize = clockBaseSize + boost * 4;
            if (frontSignText) frontSignText.fontSize = signBaseSize + boost * 2;
        }

        private void Move(Keyboard keyboard, float dt)
        {
            Vector3 direction = Vector3.zero;
            if (keyboard != null)
            {
                direction.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0)
                    - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                direction.z = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                    - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
            }

            if (Gamepad.current != null)
            {
                Vector2 stick = Gamepad.current.leftStick.ReadValue();
                direction += new Vector3(stick.x, 0, stick.y);
            }
            direction = Vector3.ClampMagnitude(direction, 1);

            bool brisk = confusionLevel < 2 && ((keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed))
                || (Gamepad.current != null && (Gamepad.current.buttonEast.isPressed || Gamepad.current.leftTrigger.ReadValue() > 0.35f)));
            float speed = confusionLevel >= 2 ? ConfusedWalkSpeed : (brisk ? BriskWalkSpeed : WalkSpeed);
            Vector3 before = motor.transform.position;
            motor.Move((direction.normalized * speed + Vector3.down * 3) * dt);
            Vector3 displacement = motor.transform.position - before;
            displacement.y = 0;
            bool walking = direction.sqrMagnitude > 0.1f && displacement.sqrMagnitude > 0.000001f;
            if (walking)
            {
                Quaternion face = Quaternion.LookRotation(direction);
                character.rotation = Quaternion.RotateTowards(character.rotation, face, dt * 530);
                footsteps += displacement.magnitude;
                if (footsteps >= 0.62f)
                {
                    footsteps = 0;
                    Step(.34f);
                    if (Current.echoFootsteps && settle < 0.85f) echoTimer = 0.22f;
                }
            }

            if (echoTimer > 0)
            {
                echoTimer -= dt;
                if (echoTimer <= 0)
                {
                    echoTimer = 0;
                    PlayCue(footstep, 0.09f * (1 - settle));
                }
            }

            walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1 : 0, dt * 7);
        }

        private void UpdateRide(float dt)
        {
            Vector3 flat = character.forward;
            flat.y = 0;
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
            bool facingBack = Vector3.Dot(flat.normalized, Vector3.back) >= FaceBackDot;
            facingBackTime = facingBack ? facingBackTime + dt : 0;
            bool shouldSettle = facingBackTime >= FaceBackHold;
            if (shouldSettle != settled)
            {
                settled = shouldSettle;
                if (settled && Current.isAnomaly && cues)
                {
                    float prior = cues.pitch;
                    cues.pitch = 0.85f;
                    PlayCue(confirm, 0.08f);
                    cues.pitch = prior;
                }
            }
            float settleSeconds = reducedMotion ? 0.35f : 0.8f;
            settle = Mathf.MoveTowards(settle, settled ? 1f : 0f, dt / settleSeconds);

            float back = Mathf.Clamp01(Vector3.Dot(flat.normalized, Vector3.back));
            float targetRear = back > 0.35f ? 1f : 0f;
            cameraTransition = reducedMotion ? 0.20f : 0.38f;
            cameraRearBlend = Mathf.MoveTowards(cameraRearBlend, targetRear, dt / cameraTransition);

            if (Current.clockCountsBack && !calmClues)
            {
                clockTimer += dt;
                if (clockTimer >= 2.5f)
                {
                    clockTimer -= 2.5f;
                    clockStep = Mathf.Min(2, clockStep + 1);
                    if (clockText) clockText.text = StepClock(Current.clockStart, clockStep);
                }
            }

            // P0.5: Keep physical clues visible during turn-back composure in normal gameplay so players
            // never feel props popped away confusingly (QA deterministic mode preserves mirage check).
            bool allowCalmHide = useDeterministicQAOrder || Current.anomalyKind == "self";
            bool calm = allowCalmHide && Current.isAnomaly && settle > .65f;
            if (calmClues != calm)
            {
                calmClues = calm;
                if (clockText) clockText.text = calm ? "23:42" : Current.clockCountsBack
                    ? StepClock(Current.clockStart, clockStep) : Current.clockStart;
                string resolvedSign = Current.frontSign == "OVERTIME" ? TrainCopy.Get("sign.overtime") : Current.frontSign;
                if (frontSignText) frontSignText.text = calm ? "EXIT" : resolvedSign;
                if (receiptDuplicate) receiptDuplicate.SetActive(!calm && (Current.anomalyKind == "receipts" || Current.anomalyKind == "receipts_only"));
                if (cupRow) cupRow.SetActive(!calm && Current.anomalyKind == "office");
                if (coatProp) coatProp.SetActive(!calm && (Current.anomalyKind == "self" || Current.anomalyKind == "early_coat"));
                if (seatPhoneScreen) seatPhoneScreen.enabled = !calm && Current.anomalyKind == "self";
            }
            if (phoneGlow) phoneGlow.intensity = Current.anomalyKind == "self" ? .075f * (1 - settle) : 0;

            if (Current.anomalyKind == "self")
            {
                chimeTimer += dt;
                if (chimeTimer >= 5f)
                {
                    chimeTimer = 0;
                    PlayCue(chime, Mathf.Max(0f, 0.13f * (1f - settle)));
                }
            }

            if (whisperPending)
            {
                if (beatIndex == 1)
                {
                    if (motor.transform.position.z > -1f) ShowWhisper(TrainCopy.Get(Current.whisper));
                }
                else
                {
                    whisperCountdown -= dt;
                    if (whisperCountdown <= 0) ShowWhisper(beatIndex == 5 && !Replied
                        ? TrainCopy.Get("whisper.phoneReminder")
                        : TrainCopy.Get(Current.whisper));
                }
            }

            if (whisperGroup && whisperGroup.alpha > 0)
            {
                whisperTimer += dt;
                float alpha = whisperTimer < 0.35f ? whisperTimer / 0.35f
                    : whisperTimer > 3.1f ? Mathf.Clamp01(1 - (whisperTimer - 3.1f) / 0.7f) : 1f;
                whisperGroup.alpha = alpha;
                if (whisperTimer >= 3.8f) whisperGroup.alpha = 0;
            }
        }

        private void ShowWhisper(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            whisperPending = false;
            whisperTimer = 0;
            if (whisperText) whisperText.text = text;
            if (whisperGroup) whisperGroup.alpha = 0.001f;
            PlayCue(confirm, 0.06f);
        }

        private static string StepClock(string start, int minutesBack)
        {
            string[] parts = start.Split(':');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int hour) || !int.TryParse(parts[1], out int minute))
                return start;
            int total = (hour * 60 + minute - minutesBack) % (24 * 60);
            if (total < 0) total += 24 * 60;
            return $"{total / 60:00}:{total % 60:00}";
        }

        private bool InReach(Vector3 point)
        {
            Vector3 delta = point - motor.transform.position;
            delta.y = 0;
            return delta.sqrMagnitude <= InspectRange * InspectRange;
        }

        private void CheckDoors(bool use)
        {
            bool front = exit && InReach(exit.position);
            bool rear = rearExit && InReach(rearExit.position);
            string glyph = usingPad ? "A" : "E";
            if (front)
            {
                SetPrompt($"{glyph}   /   {TrainCopy.Get("prompt.forward")}");
                if (use) ChooseDoor(true);
                return;
            }
            if (rear && beatIndex > 0)
            {
                SetPrompt($"{glyph}   /   {TrainCopy.Get("prompt.back")}");
                if (use) ChooseDoor(false);
                return;
            }
            var item = NearestObject();
            SetPrompt(item ? $"{glyph}   /   {TrainCopy.Get("prompt.examine")} {ObjectName(item)}" : "");
            if (use && item) Examine(item);
        }

        private void SetPrompt(string text)
        {
            if (promptText) promptText.text = text;
            if (promptPlate) promptPlate.SetActive(!string.IsNullOrEmpty(text));
        }

        private void ChooseDoor(bool isFront)
        {
            if (state != ScreenState.Ride) return;
            bool last = beatIndex == beats.Length - 1;
            if (!Current.isAnomaly && isFront)
            {
                // Coherent carriage -> stepping forward is correct.
                confusionLevel = 0;
                BeginTransition(true, true, last, false, false);
            }
            else if (Current.isAnomaly && !isFront)
            {
                // Fractured carriage -> listening to suspicion and turning back is correct.
                confusionLevel = 0;
                BeginTransition(false, true, last, false, false);
            }
            else if (Current.isAnomaly && isFront)
            {
                // P0.2: Honest Exit-8 wrong-door contract! Walking forward into an anomaly reveals
                // the Shinigami in the dark gangway, increments Meetings, and re-rolls the stop.
                // (Deterministic QA mode preserves legacy forward-denial smoke test path.)
                if (last && LoopCount >= 4 && Meetings >= 2)
                {
                    confusionLevel = 2;
                    transitionMissedRetry = false;
                    BeginTransition(true, false, false, true, false);
                    return;
                }
                IgnoredAnomalies++;
                confusionLevel = Mathf.Min(2, confusionLevel + 1);
                if (!useDeterministicQAOrder)
                {
                    transitionMissedRetry = true;
                    BeginTransition(true, false, false, true, false);
                    return;
                }
                transitionMissedRetry = false;
                BeginTransition(true, true, last, true, true);
            }
            else
            {
                // Stepping back in a normal carriage pulls Yuna deeper into the midnight loop (Secret Ending 03 path).
                LoopCount++;
                confusionLevel = Mathf.Min(2, confusionLevel + 1);
                transitionMissedRetry = false;
                BeginTransition(false, false, false, true, false);
            }
        }

        private void BeginTransition(bool front, bool advance, bool toEnding, bool wrong, bool ignored)
        {
            transitionFront = front;
            transitionAdvance = advance;
            transitionToEnding = toEnding;
            transitionPayload = false;
            transitionIgnored = ignored;
            elapsed = 0;

            SetPrompt("");
            SetDoorOpen(front, 0);
            OpenPassage(front);
            SetScreen(ScreenState.Transition);
            fade.alpha = 0;
            fade.blocksRaycasts = true;
            if (wrong)
            {
                float priorPitch = cues.pitch;
                cues.pitch = 0.78f;
                PlayCue(door, 0.34f);
                cues.pitch = priorPitch;
                ApplyClueEmphasis();
            }
            else
            {
                PlayCue(door, toEnding ? 0.32f : 0.46f);
            }
            trainAudio.pitch = ConfusionPitch;
        }

        private void SetDoorOpen(bool front, float amount)
        {
            if (front)
            {
                if (doorLeft) doorLeft.localPosition = leftClosed + Vector3.left * (amount * 0.56f);
                if (doorRight) doorRight.localPosition = rightClosed + Vector3.right * (amount * 0.56f);
            }
            else
            {
                if (rearDoorLeft) rearDoorLeft.localPosition = rearLeftClosed + Vector3.left * (amount * 0.56f);
                if (rearDoorRight) rearDoorRight.localPosition = rearRightClosed + Vector3.right * (amount * 0.56f);
            }
        }

        private void UpdateTransition(float dt)
        {
            elapsed += dt;
            if (transitionIgnored && !transitionPayload)
            {
                // Ignored suspicion: cold forward passage with no warm memory flashback, pushing Yuna closer to exhaustion.
                TravelCamera();
                fade.alpha = Mathf.SmoothStep(0, 1, (elapsed - 1.55f) / .5f);
                if (elapsed < 2.05f) return;
                ClosePassage();
                watcher.gameObject.SetActive(false);
                SetDoorOpen(transitionFront, 0);
                transitionPayload = true;
                beatIndex++;
                motor.enabled = false;
                motor.transform.SetPositionAndRotation(new Vector3(0, .025f, Beginning), Quaternion.identity);
                motor.enabled = true;
                character.localRotation = Quaternion.identity;
                cameraVelocity = Vector3.zero;
                if (transitionToEnding)
                {
                    Outcome = Finale.Exhausted;
                    BeginTerminal();
                    fade.alpha = 0;
                    elapsed = 0;
                    return;
                }
                ApplyBeat();
                view.transform.position = RideCameraPosition();
                currentWash = Current.wash;
                currentSky = Current.outside;
                ShowWhisper(TrainCopy.Get($"whisper.denial{((IgnoredAnomalies - 1) % 3) + 1}"));
                elapsed = 0;
            }
            else if (!transitionAdvance && !transitionPayload)
            {
                // Shinigami appears immediately on missed anomalies (P0.2) AND on deep loops (loops 2, 4, 6).
                TravelCamera();
                bool revealWatcher = transitionMissedRetry
                    || (LoopCount >= 2 && LoopCount % 2 == 0)
                    || (beatIndex == beats.Length - 1 && LoopCount >= 4 && Meetings >= 2);
                if (revealWatcher && elapsed >= .82f)
                {
                    ShowWatcherInDoor();
                    if (Meetings >= 3 && (transitionMissedRetry || LoopCount >= 4)) { BeginLost(); return; }
                }
                float holdDuration = revealWatcher ? 2.45f : 1.95f;
                fade.alpha = Mathf.SmoothStep(0, 1, (elapsed - (holdDuration - 0.5f)) / .5f);
                if (elapsed < holdDuration) return;
                ClosePassage();
                watcher.gameObject.SetActive(false);
                SetDoorOpen(transitionFront, 0);
                transitionPayload = true;
                motor.enabled = false;
                motor.transform.SetPositionAndRotation(new Vector3(0, .025f, Beginning), Quaternion.identity);
                motor.enabled = true;
                character.localRotation = Quaternion.identity;
                if (transitionMissedRetry && !useDeterministicQAOrder)
                    beats[beatIndex] = RerollCurrentBeat();
                ApplyBeat();
                view.transform.position = RideCameraPosition();
                cameraVelocity = Vector3.zero;
                currentWash = Current.wash;
                currentSky = Current.outside;
                string lineKey = transitionMissedRetry
                    ? "whisper.missed"
                    : LoopCount switch
                    {
                        1 => "whisper.loop1",
                        2 => "whisper.loop2",
                        3 => "whisper.loop3",
                        4 => "whisper.loop4",
                        _ => "whisper.loop5"
                    };
                transitionMissedRetry = false;
                ShowWhisper(TrainCopy.Get(lineKey));
                whisperPending = false;
                elapsed = 0;
            }
            float alpha = 1 - Mathf.SmoothStep(0, 1, elapsed / .8f);
            if (transitionAdvance && !transitionIgnored) memoryFrame.alpha = alpha;
            else fade.alpha = alpha;
            if (alpha > 0) return;
            ClosePassage();
            SetScreen(ScreenState.Ride);
        }

        private void BeginTerminal()
        {
            if (clockText) clockText.text = "00:18";
            if (frontSignText) frontSignText.text = "EXIT";
            endingElapsed = 0;
            endingShot = -1;
            approachSteps = 0;
            endingRest.Clear();
            endingHand = null;
            if (fade) fade.alpha = 1;
            fade.blocksRaycasts = false;
            trainAudio.Stop();
            music.Stop();
            cues.Stop();
            voice.Stop();
            trainAudio.pitch = 1f;
            SetDoorOpen(true, 1);
            if (rearDoorLeft) rearDoorLeft.localPosition = rearLeftClosed;
            if (rearDoorRight) rearDoorRight.localPosition = rearRightClosed;
            if (endingLight)
            {
                endingLight.intensity = 0;
                endingLight.color = ColorOf("#dfe7f5");
            }
            if (carriageLight)
            {
                carriageLight.color = ColorOf("#c9d1df");
                carriageLight.intensity = 1.30f;
            }
            RenderSettings.ambientLight = ColorOf("#6f788c");
            motor.enabled = false;
            motor.transform.position = new Vector3(0.825f, 0f, 4.84f);
            motor.transform.rotation = Quaternion.LookRotation(Vector3.left, Vector3.up);
            character.localPosition = Vector3.zero;
            character.localRotation = Quaternion.identity;
            if (heroAnimator)
            {
                heroAnimator.Rebind();
                heroAnimator.Update(0);
                heroAnimator.enabled = false;
            }
            PoseSeatedYuna();
            if (seatPhone)
            {
                seatPhone.SetActive(true);
                seatPhone.transform.localRotation = Quaternion.identity;
            }
            if (coatProp)
            {
                coatProp.SetActive(true);
                coatProp.transform.position = new Vector3(1.03f, 0.52f, 4.04f);
            }
            if (seatPhoneScreen)
            {
                seatPhoneScreen.enabled = true;
                TintScreen(Color.black);
            }
            if (phoneGlow)
            {
                phoneGlow.transform.position = seatPhone.transform.position + Vector3.up * .13f;
                phoneGlow.intensity = 0;
            }
            if (staffSilhouette) staffSilhouette.SetActive(true);
            SetScreen(ScreenState.TerminalEnding);
            if (endingGroup) endingGroup.alpha = 0;
            if (phoneNotice) phoneNotice.alpha = 0;
            if (view)
            {
                view.fieldOfView = 57;
                view.transform.position = new Vector3(-0.34f, 1.60f, 1.05f);
                cameraVelocity = Vector3.zero;
            }
            currentWash = ColorOf("#c9d1df");
            currentSky = ColorOf("#05070e");
        }

        private void PoseSeatedYuna()
        {
            if (!heroAnimator || !character) return;
            var bones = heroAnimator.GetComponentsInChildren<Transform>(true);
            foreach (Transform bone in bones)
            {
                if (!endingRest.ContainsKey(bone.name)) endingRest[bone.name] = bone.localRotation;
            }
            Pose("Hips", 4, 0, 0);
            Pose("Chest", 10, 0, -3);
            Pose("Head", 20, 6, 6);
            // Drape the long ponytail past her left hip into the aisle so it clears the backrest, divider, and seat cushion.
            Pose("Tail", -41, -13, 25);
            // Level thighs above the 0.47 m cushion top, drop shins cleanly in front of the 0.84 m plinth, and plant boots on floor.
            Pose("Left_UpperLeg", -94, 0, -4);
            Pose("Right_UpperLeg", -92, 0, 4);
            Pose("Left_LowerLeg", 82, 0, 0);
            Pose("Right_LowerLeg", 80, 0, 0);
            Pose("Left_Foot", 11, 0, 0);
            Pose("Right_Foot", 11, 0, 0);
            // Angle both arms forward and clear of hips/skirt so forearms rest naturally on her lap.
            Pose("Left_UpperArm", -28, 0, 18);
            Pose("Right_UpperArm", -25, 0, -18);
            Pose("Left_LowerArm", -34, 18, 6);
            Pose("Right_LowerArm", -31, -16, -6);
            Pose("Left_Hand", 10, 0, -8);
            Pose("Right_Hand", 10, 0, 8);

            Transform hips = FindBone("Hips");
            if (hips) character.position += Vector3.up * (0.580f - hips.position.y);

            endingHand = FindBone("Right_Hand");
            if (seatPhone)
            {
                seatPhone.transform.position = new Vector3(0.95f, 0.492f, 5.185f);
            }
            endingRest.Clear();
        }

        private Transform FindBone(string name)
        {
            if (!heroAnimator) return null;
            foreach (Transform bone in heroAnimator.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == name || bone.name == name.Replace("_", "")) return bone;
            }
            return null;
        }

        private void Pose(string name, float x, float y, float z)
        {
            if (!endingRest.TryGetValue(name, out Quaternion rest))
            {
                Transform direct = FindBone(name);
                if (!direct) return;
                rest = direct.localRotation;
            }
            Transform bone = FindBone(name);
            if (bone) bone.localRotation = rest * Quaternion.Euler(x, y, z);
        }

        private void UpdateEnding(float dt)
        {
            if (Outcome==Finale.Home || Outcome==Finale.Missing) { UpdateAlternate(dt); return; }
            endingElapsed += dt;
            float t = endingElapsed;
            if (t < 1.2f)
            {
                memoryFrame.alpha = 1 - Mathf.SmoothStep(0, 1, t / 1.2f);
            }
            else if (t < 15f)
            {
                if (memoryFrame.gameObject.activeSelf) ClosePassage();
                // Cross the shot boundary at black instead of abruptly darkening the frame.
                float boundary = Mathf.Min(Mathf.Abs(t - 4.5f), Mathf.Abs(t - 8.5f));
                fade.alpha = reducedMotion ? 1 - Mathf.SmoothStep(0, 1, boundary / .55f) : 0;
            }

            int shot = t < 4.5f ? 0 : t < 8.5f ? 1 : t < 15f ? 2 : 3;
            if (shot != endingShot) StartShot(shot);

            if (shot == 0)
            {
                if (approachSteps < 2 && t >= (approachSteps == 0 ? 0.62f : 1.46f))
                {
                    approachSteps++;
                    Step(.21f);
                }
                float u = reducedMotion ? 0.55f : Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 4.5f));
                Vector3 position = Vector3.Lerp(new Vector3(-0.34f, 1.60f, 1.05f), new Vector3(-0.32f, 1.56f, 2.25f), u);
                Vector3 look = Vector3.Lerp(new Vector3(0.20f, 1.26f, 6.25f), new Vector3(0.97f, 0.68f, 4.86f),
                    Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - 0.10f) / 0.78f)));
                AimCamera(position, look, dt, 0.5f);
                view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, 57, dt * 10);
                if (endingLight)
                {
                    endingLight.transform.position = new Vector3(0.38f, 2.14f, 6.38f);
                    Vector3 sweep = Vector3.Lerp(new Vector3(0.0f, 0.95f, 3.0f), new Vector3(0.97f, 0.52f, 4.86f),
                        Mathf.SmoothStep(0, 1, Mathf.Clamp01((u - 0.15f) / 0.7f)));
                    endingLight.transform.rotation = Quaternion.LookRotation((sweep - endingLight.transform.position).normalized);
                    endingLight.intensity = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 1.6f)) * 2.35f;
                }
                float cue = Mathf.Clamp01(Mathf.Min((t - 1.85f) / 0.55f, (4.28f - t) / 0.55f));
                SetEndingLine(TrainCopy.Get("ending.line.staff"), cue);
            }
            else if (shot == 1)
            {
                float u = reducedMotion ? 1f : Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 4.5f) / 4.0f));
                Vector3 position = Vector3.Lerp(new Vector3(0.06f, 1.34f, 3.22f), new Vector3(0.02f, 1.30f, 3.52f), u);
                AimCamera(position, new Vector3(1.00f, 0.83f, 4.82f), dt, 0.45f);
                view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, 52, dt * 10);
                if (endingLight) endingLight.intensity = 2.05f;
                float cue = Mathf.Clamp01(Mathf.Min((t - 5.55f) / 0.5f, (8.12f - t) / 0.45f));
                SetEndingLine(TrainCopy.Get("ending.line.dispatch"), cue);
            }
            else if (shot == 2)
            {
                Vector3 phone = seatPhone ? seatPhone.transform.position : new Vector3(1.0f, 0.505f, 4.5f);
                Vector3 position = phone + new Vector3(-0.36f, 0.43f, 0.08f);
                AimCamera(position, phone + new Vector3(0.01f, -0.04f, -0.03f), dt, 0.32f);
                view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, 43, dt * 6);
                if (endingLight) endingLight.intensity = Mathf.MoveTowards(endingLight.intensity, 1.55f, dt * 1.2f);
                float glow = Mathf.Clamp01((t - 8.55f) / 0.4f);
                if (seatPhoneScreen)
                {
                    seatPhoneScreen.enabled = true;
                    TintScreen(Color.Lerp(Color.black, ScreenLit, glow));
                }
                if (phoneGlow) phoneGlow.intensity = glow * 0.032f;
                float notice = Mathf.Clamp01((t - 9.05f) / 0.45f);
                if (phoneNotice) phoneNotice.alpha = notice;
                SetEndingLine("", 0);
            }
            else
            {
                if (phoneNotice) phoneNotice.alpha = 1;
                if (seatPhoneScreen)
                {
                    seatPhoneScreen.enabled = true;
                    TintScreen(ScreenLit);
                }
                if (phoneGlow) phoneGlow.intensity = 0.032f;
                fade.alpha = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 15f) / 1.6f));
                if (t >= 16.65f) FinishTerminal();
            }
        }

        private void StartShot(int shot)
        {
            endingShot = shot;

            if (endingGroup) endingGroup.alpha = 0;
            if (shot < 2 && phoneNotice) phoneNotice.alpha = 0;
        }

        private void SetEndingLine(string text, float alpha)
        {
            if (endingText) endingText.text = text;
            if (endingGroup) endingGroup.alpha = alpha;
        }

        private void AimCamera(Vector3 position, Vector3 look, float dt, float smooth)
        {
            if (!view) return;
            if (reducedMotion)
            {
                view.transform.SetPositionAndRotation(position, Quaternion.LookRotation(look - position));
                return;
            }
            view.transform.position = Vector3.SmoothDamp(view.transform.position, position, ref cameraVelocity,
                smooth, 25, dt);
            Quaternion aim = Quaternion.LookRotation(look - view.transform.position);
            view.transform.rotation = Quaternion.Slerp(view.transform.rotation, aim, dt * 5.5f);
        }

        private void FinishTerminal()
        {
            fade.alpha = 0;
            if (endingGroup) endingGroup.alpha = 0;
            if (phoneNotice) phoneNotice.alpha = 0;
            if (phoneGlow) phoneGlow.intensity = 0;
            if (view) view.fieldOfView = 57;
            ClosePassage();
            RecordEndingDiscovery(Outcome);
            PlayerPrefs.SetInt(PrefRunsCompleted, PlayerPrefs.GetInt(PrefRunsCompleted, 0) + 1);
            PlayerPrefs.Save();
            if (endingTierLabel)
            {
                if (Outcome == Finale.Missing)
                {
                    endingTierLabel.text = TrainCopy.Get("ending.tier.secret");
                    endingTierLabel.color = ColorOf("#ffd978");
                    PlayCue(chime, 0.34f);
                }
                else if (Outcome == Finale.Home)
                {
                    endingTierLabel.text = TrainCopy.Get("ending.tier.happy");
                    endingTierLabel.color = ColorOf("#ffe4b5");
                }
                else
                {
                    endingTierLabel.text = TrainCopy.Get("ending.tier.bad");
                    endingTierLabel.color = ColorOf("#b8bed5");
                }
            }
            resultLabel.text = Outcome == Finale.Home
                ? TrainCopy.Get("ending.result.home")
                : Outcome == Finale.Missing
                ? TrainCopy.Get("ending.result.missing")
                : IgnoredAnomalies > 0
                ? TrainCopy.Get("ending.result.bad.ignored")
                : TrainCopy.Get("ending.result.bad.unanswered");
            SetScreen(ScreenState.Finished);
        }

        private void Animate(float dt)
        {
            animationTime += dt;
            if (state == ScreenState.TerminalEnding) return;
            if (heroAnimator && heroAnimator.enabled)
            {
                heroAnimator.SetFloat("Walk", walkBlend);
                heroAnimator.SetBool("Inspect", state == ScreenState.Inspect);
            }
            if (leftLeg && rightLeg && leftArm && rightArm)
            {
                float swing = Mathf.Sin(animationTime * 9.5f) * 22 * walkBlend;
                leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
                rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
                leftArm.localRotation = Quaternion.Euler(-swing * 0.56f, 0, -6);
                rightArm.localRotation = Quaternion.Euler(swing * 0.56f, 0, 6);
            }
            if (ponytail) ponytail.localRotation = Quaternion.Euler(0, Mathf.Sin(animationTime * 4) * (3 + 8 * walkBlend), 0);
        }

        private void UpdateMood(float dt)
        {
            if (!carriageLight) return;
            if (backdrop)
            {
                // P0.1: Only fracture windows when the current anomaly explicitly owns it (or deep Car 00 loop / exhaustion bleed)
                bool ownsFracture = Current.enableWindowFracture || IgnoredAnomalies >= 2;
                bool fractured = Current.isAnomaly && ownsFracture && (state == ScreenState.Ride || state == ScreenState.Transition);
                float approach = Mathf.InverseLerp(Beginning, 4.8f, motor.transform.position.z);
                float intensity = (.14f + .08f * beatIndex + .10f * confusionLevel + .06f * IgnoredAnomalies) * (.65f + approach);
                if (Current.anomalyKind == "corrosion") intensity = Mathf.SmoothStep(0f, 0.92f, Mathf.InverseLerp(-0.6f, 4.4f, motor.transform.position.z));
                float loopFracture = state == ScreenState.Ride && !Current.isAnomaly && LoopCount >= 3
                    ? Mathf.Clamp01((LoopCount - 2) * 0.22f)
                    : 0f;
                backdrop.SetFloat("_Fracture", fractured ? Mathf.Clamp01(intensity) * (1f - settle) : loopFracture);
            }
            if (state == ScreenState.TerminalEnding || state == ScreenState.Finished)
            {
                carriageLight.color = currentWash;
                if (backdrop)
                {
                    backdrop.SetColor("_SkyTint", currentSky);
                    backdrop.SetFloat("_Travel", landscapeTravel);
                }
                return;
            }

            Color targetWash = Color.Lerp(Current.wash, beats[0].wash, settle * 0.72f);
            if (confusionLevel >= 1)
                targetWash = new Color(targetWash.r * 0.88f, targetWash.g * 0.88f, targetWash.b * 0.88f, 1);
            targetWash.a = 1;
            currentWash = Color.Lerp(currentWash, targetWash, dt * 3);
            carriageLight.color = currentWash;
            carriageLight.intensity = Mathf.MoveTowards(carriageLight.intensity, 1.55f, dt * 2);

            Color targetSky = Color.Lerp(Current.outside, beats[0].outside, settle * 0.7f);
            currentSky = Color.Lerp(currentSky, targetSky, dt * 3);

            if (backdrop)
            {
                backdrop.SetColor("_SkyTint", currentSky);
                if (state != ScreenState.Pause)
                {
                    float targetTravel = Current.travelSpeed;
                    if (Current.isAnomaly) targetTravel = Mathf.Lerp(Current.travelSpeed, beats[0].travelSpeed, settle);
                    travelSpeed = Mathf.MoveTowards(travelSpeed, targetTravel, dt * 0.6f);
                    landscapeTravel += dt * travelSpeed * (reducedMotion ? 0.22f : 1);
                    backdrop.SetFloat("_Travel", landscapeTravel);
                }
            }

            float volumeTarget = Current.trainVolume;
            if (Current.isAnomaly) volumeTarget = Mathf.Lerp(Current.trainVolume, 0.12f, settle);
            trainAudio.volume = Mathf.MoveTowards(trainAudio.volume, volumeTarget * AmbienceVolumeScale, dt * 0.8f);
            trainAudio.pitch = Mathf.MoveTowards(trainAudio.pitch, ConfusionPitch, dt * 0.5f);

            bool office = Current.anomalyKind == "office";
            if (office)
            {
                EnsureHum();
                if (humClip)
                {
                    if (music.clip != humClip) music.clip = humClip;
                    music.loop = true;
                    if (!music.isPlaying) music.Play();
                }
            }
            else if (music.isPlaying && music.clip == humClip)
            {
                music.Stop();
            }
            float humTarget = office ? (1 - settle) * 0.55f : 0;
            music.volume = Mathf.MoveTowards(music.volume, humTarget * MusicVolumeScale, dt * 0.8f);

            if (dimmedLamps != null && dimmedLamps.Length > 0 && lampBlock != null)
            {
                float tint = Current.anomalyKind == "office" ? 1 - settle : 0;
                if (confusionLevel >= 2) tint = Mathf.Sqrt(tint);
                Color tintColor = Color.Lerp(LampBase, LampDim, tint);
                foreach (Renderer lamp in dimmedLamps)
                {
                    if (!lamp) continue;
                    lamp.GetPropertyBlock(lampBlock);
                    lampBlock.SetColor("_BaseColor", tintColor);
                    lampBlock.SetColor("_Color", tintColor);
                    lamp.SetPropertyBlock(lampBlock);
                }
            }
        }

        private void EnsureHum()
        {
            if (humClip) return;
            const int rate = 44100;
            const int seconds = 2;
            int samples = rate * seconds;
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / rate;
                data[i] = 0.10f * (Mathf.Sin(2 * Mathf.PI * 120 * t)
                    + 0.35f * Mathf.Sin(2 * Mathf.PI * 242 * t)
                    + 0.18f * Mathf.Sin(2 * Mathf.PI * 361 * t));
            }
            humClip = AudioClip.Create("Fluorescent hum", samples, 1, rate, false);
            humClip.SetData(data, 0);
        }

        private Vector3 RideCameraPosition()
        {
            Vector3 p = motor.transform.position;
            return new Vector3(Mathf.Clamp(-0.40f + p.x * 0.06f, -0.45f, 0.45f), 1.92f,
                Mathf.Max(-6.62f, p.z - 1.81f));
        }

        private void UpdateCamera(float dt)
        {
            if (state == ScreenState.Transition && !transitionPayload) return;
            if (state == ScreenState.Inspect && examined)
            {
                Vector3 inspectPos = motor.transform.position;
                Vector3 handFocus = handSocket ? handSocket.position : inspectPos + new Vector3(-0.16f, 1.24f, -0.18f);
                // 3/4 side-front framing so we see Yuna genuinely looking down at the item in her palm,
                // cleanly framed on the left half of the viewport away from the right-side card.
                float camX = Mathf.Clamp(inspectPos.x - 0.52f, -0.58f, 0.58f);
                float camZ = Mathf.Clamp(inspectPos.z - 0.80f, -6.35f, 6.35f);
                Vector3 cam = new Vector3(camX, 1.48f, camZ);
                Vector3 inspectLook = Vector3.Lerp(new Vector3(inspectPos.x, 1.35f, inspectPos.z), handFocus, 0.52f) + new Vector3(0.22f, -0.02f, 0f);
                AimCamera(cam, inspectLook, dt, .22f);
                return;
            }
            if (!view || state == ScreenState.TerminalEnding || state == ScreenState.Finished) return;
            Vector3 p = motor.transform.position;
            float x = Mathf.Clamp(-0.40f + p.x * 0.06f, -0.45f, 0.45f);
            var frontPosition = new Vector3(x, 1.92f, Mathf.Max(-6.62f, p.z - 1.81f));
            var rearPosition = new Vector3(x, 1.92f, Mathf.Min(6.62f, p.z + 1.81f));
            Vector3 position = Vector3.Lerp(frontPosition, rearPosition, cameraRearBlend);
            // Lift over Yuna while the rear framing takes over; a straight lerp would pass through her head.
            position.y += Mathf.Sin(cameraRearBlend * Mathf.PI) * 0.26f;

            // Subtle physical train sway and walking cadence (disabled in Reduced Motion).
            float rollDeg = 0f;
            if (!reducedMotion && state == ScreenState.Ride)
            {
                float trainMove = Mathf.Clamp01(Mathf.Abs(travelSpeed));
                float t = Time.unscaledTime;
                float railPulse = Mathf.Sin(t * 2.2f) * 0.006f + Mathf.Sin(t * 5.6f) * 0.0025f;
                float walkBob = Mathf.Sin(animationTime * 9.5f) * 0.010f * walkBlend;
                position.x += Mathf.Sin(t * 1.15f) * 0.007f * trainMove;
                position.y += railPulse * trainMove + walkBob;
                rollDeg = (Mathf.Sin(t * 1.15f) * 0.28f + Mathf.Sin(t * 2.9f) * 0.10f) * trainMove;
            }

            var frontLook = new Vector3(p.x * 0.4f + 0.12f, 1.04f, p.z + 1.52f);
            var rearLook = new Vector3(p.x * 0.35f, 1.04f, p.z - 1.52f);
            Vector3 look = Vector3.Lerp(frontLook, rearLook, cameraRearBlend);
            look.y += Mathf.Sin(cameraRearBlend * Mathf.PI) * 0.06f;

            Transform cameraTransform = view.transform;
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, position, ref cameraVelocity, 0.21f, 25, dt);
            Quaternion aim = Quaternion.LookRotation(look - cameraTransform.position) * Quaternion.Euler(0f, 0f, rollDeg);
            cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, aim, dt * 8);
        }

        private void SetScreen(ScreenState next)
        {
            state = next;
            inspection.SetActive(next == ScreenState.Inspect);
            if (menu) menu.SetActive(next == ScreenState.Menu);
            if (hud) hud.SetActive(next == ScreenState.Ride);
            if (pause) pause.SetActive(next == ScreenState.Pause);
            if (credits) credits.SetActive(next == ScreenState.Credits);
            if (settings) settings.SetActive(next == ScreenState.Settings);
            if (finished) finished.SetActive(next == ScreenState.Finished);
            if (ending) ending.SetActive(next == ScreenState.TerminalEnding);
            if (phoneNotice) phoneNotice.gameObject.SetActive(next == ScreenState.TerminalEnding);
            if (promptPlate && next != ScreenState.Ride) promptPlate.SetActive(false);
            if (fade) fade.blocksRaycasts = next == ScreenState.Transition;

            Button fallback = DefaultButton();
            if (fallback && fallback.isActiveAndEnabled) fallback.Select();
            else if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Trace(next.ToString());
        }

        private void TintScreen(Color color)
        {
            if (!seatPhoneScreen) return;
            screenBlock ??= new MaterialPropertyBlock();
            seatPhoneScreen.GetPropertyBlock(screenBlock);
            screenBlock.SetColor("_BaseColor", color);
            screenBlock.SetColor("_Color", color);
            seatPhoneScreen.SetPropertyBlock(screenBlock);
        }

        private void PlayCue(AudioClip clip, float volume)
        {
            if (clip && cues) cues.PlayOneShot(clip, volume * SfxVolumeScale);
        }

        private void Trace(string marker)
        {
            if (showStats) Debug.Log($"[Last Train QA] beat={beatIndex} {marker}");
        }

        private void MeasureRide()
        {
            if (!showStats) return;
            statsTime += Time.unscaledDeltaTime;
            statsFrames++;
            if (statsTime < 4) return;
            Debug.Log($"[Last Train QA] beat={beatIndex} fps={statsFrames / statsTime:F1} " +
                $"draws={(drawCalls.Valid ? drawCalls.LastValue : -1)} tris={(triangles.Valid ? triangles.LastValue : -1)} " +
                $"canvas={UnityEngine.Screen.width}x{UnityEngine.Screen.height}");
            statsFrames = 0;
            statsTime = 0;
        }
    }
}
