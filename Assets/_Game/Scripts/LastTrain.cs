using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.Audio;
using UnityEngine.UI;
using Unity.Profiling;

namespace LastTrainGame
{
    public sealed class LastTrain : MonoBehaviour
    {
        private enum ScreenState { Menu, Ride, Interact, Memory, Pause, Credits, Transition, Decision, Ending, Epilogue, Finished }

        private enum GateKind { None, Tap, Hold }

        [Serializable]
        public sealed class Phase
        {
            public string title, item, label;
            [TextArea] public string memory, reaction;
            public GameObject prop;
            public Color wash, outside;
            [Range(0, 1)] public float trainVolume;
            public AudioClip dialogue;
        }

        public Phase[] phases;
        public CharacterController motor;
        public Transform character, leftLeg, rightLeg, leftArm, rightArm, ponytail;
        public Animator heroAnimator;
        public Camera view;
        public Transform exit, doorLeft, doorRight, beacon;
        public Renderer outside;
        public Light carriageLight, sunriseLight;
        public Collider finalBarrier;
        public GameObject handPhone, decision, epilogue;
        public CanvasGroup epilogueTitle, epilogueLine, hint;
        public Text menuMotionText, pauseMotionText;
        public Button reachButton;
        public CanvasGroup fade;
        public RawImage memoryPhoto;
        public GameObject menu, hud, memory, pause, credits, finished, ending;
        public Text chapterText, promptText, memoryLabel, memoryText, reactionText, endingText;
        public Text menuAudioText, pauseAudioText;
        public Button playButton, continueButton, resumeButton, backButton, replayButton;
        public GameObject promptPlate;
        public Button promptButton;
        public GameObject holdBar;
        public Image holdFill;
        public GameObject draftPanel;
        public Text draftPromptText, draftAckText, draftEcho, clockText;
        public Button draftButtonA, draftButtonB;
        [TextArea] public string draftA = "I'm home.";
        [TextArea] public string draftB = "I'm on my way.";
        public AudioSource trainAudio, cues, music, voice;
        public AudioClip footstep, door, confirm, chime;
        public AudioMixerSnapshot[] chapterMix;

        public bool RevealPending => state == ScreenState.Interact;
        public bool ExitUnlocked => inspected;
        public int DraftPicked => draftChoice;
        public GameObject PromptPlate => promptPlate;

        private const float Beginning = -5.25f;
        private const float FinalStart = 4.15f;
        private const float WalkSpeed = 1.52f;
        private const float InspectRange = 1.17f;
        private const float HoldSeconds = 0.95f;
        private ScreenState state;
        private ScreenState creditReturn, pauseReturn;
        private int phase, draftChoice = -1;
        private bool inspected, muted, reducedMotion, daylightOpened, finalMusicStarted;
        private bool finalDoorCue, doorFrame, hintDismissed;
        private GateKind gate;
        private float revealTime, holdProgress, poseReveal, suppressActivateUntil;
        private bool settling, pointerHeld, propReturning;
        private Vector3[] propRestPosition;
        private Quaternion[] propRestRotation;
        private float landscapeTravel, travelSpeed, departureFade = -1, hintTime;
        private float doorFrameBlend;
        private const float DoorReadyTime = 4.8f;
        private const float ExitThreshold = 7.15f;
        private float elapsed, footsteps, animationTime, walkBlend;
        private Vector3 cameraVelocity;
        private Vector3 leftClosed, rightClosed;
        private Material backdrop;
        private Color currentWash, currentSky;
        private bool showStats;
        private float statsTime;
        private int statsFrames;
        private ProfilerRecorder drawCalls, triangles;
        private Phase Current => phases[phase];

        private void Start()
        {
            leftClosed = doorLeft.localPosition;
            rightClosed = doorRight.localPosition;
            CapturePropRest();
            backdrop = outside.material;
            showStats = Debug.isDebugBuild || Application.absoluteURL.Contains("qa=1");
            if (showStats)
            {
                drawCalls = ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
                triangles = ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            }
            OpenMenu();
        }

        private void OnDestroy()
        {
            if (drawCalls.Valid) drawCalls.Dispose();
            if (triangles.Valid) triangles.Dispose();
            if (backdrop) Destroy(backdrop);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.06f);
            Keyboard keyboard = Keyboard.current;
            bool pressedE = keyboard != null && keyboard.eKey.wasPressedThisFrame;
            Gamepad pad = Gamepad.current;
            bool gamepadInteract = pad != null && pad.buttonSouth.wasPressedThisFrame;
            bool interact = pressedE || gamepadInteract;
            bool escapeKey = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool padStart = pad != null && pad.startButton.wasPressedThisFrame;
            bool escape = escapeKey || padStart;
            bool held = (keyboard != null && keyboard.eKey.isPressed)
                || (pad != null && pad.buttonSouth.isPressed) || pointerHeld;

            KeepSelection();

            switch (state)
            {
                case ScreenState.Ride:
                    if (escape) OpenPause();
                    else
                    {
                        Move(keyboard, dt);
                        CheckTarget(interact);
                        UpdateHint(dt);
                        MeasureRide();
                    }
                    break;
                case ScreenState.Interact:
                    if (padStart) OpenPause();
                    else if (escapeKey) CancelInteract();
                    else UpdateInteract(held, dt);
                    break;
                case ScreenState.Menu:
                    if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Memory:
                    if (escape && !DraftsOpen) CloseMemory();
                    else if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Pause:
                    if (escape) Resume();
                    else if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Credits:
                    if (escape) CloseCredits();
                    else if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Transition:
                    UpdateTransition(dt);
                    break;
                case ScreenState.Decision:
                    if (escape) OpenPause();
                    else if (pressedE) SubmitSelected();
                    break;
                case ScreenState.Ending:
                    if (escape && departureFade < 0) OpenPause();
                    else UpdateEnding(keyboard, dt);
                    break;
                case ScreenState.Epilogue:
                    elapsed += dt;
                    if (epilogueLine) epilogueLine.alpha = Mathf.SmoothStep(0, 1, (elapsed - 0.42f) / 0.95f);
                    epilogueTitle.alpha = Mathf.SmoothStep(0, 1, (elapsed - 1.62f) / 1.15f);
                    if (elapsed >= 6.7f) SetScreen(ScreenState.Finished);
                    break;
                case ScreenState.Finished:
                    if (escape) OpenMenu();
                    else if (pressedE) SubmitSelected();
                    break;
            }

            if (state != ScreenState.Ride && !(state == ScreenState.Ending && daylightOpened && departureFade < 0)) walkBlend = Mathf.MoveTowards(walkBlend, 0, dt * 7);
            if (state != ScreenState.Pause) Animate(dt);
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
            if (state == ScreenState.Interact) CancelInteract(true);
            if (state != ScreenState.Ride && state != ScreenState.Decision && state != ScreenState.Ending) return;
            pauseReturn = state;
            trainAudio.Pause();
            voice.Pause();
            music.Pause();
            cues.Pause();
            SetScreen(ScreenState.Pause);
        }

        public void Resume()
        {
            if (state != ScreenState.Pause) return;
            trainAudio.UnPause();
            voice.UnPause();
            music.UnPause();
            cues.UnPause();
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

        public void ToggleAudio()
        {
            muted = !muted;
            trainAudio.mute = cues.mute = music.mute = voice.mute = muted;
            menuAudioText.text = pauseAudioText.text = muted ? "Sound  /  Off" : "Sound  /  On";
        }

        public void ToggleMotion()
        {
            reducedMotion = !reducedMotion;
            menuMotionText.text = pauseMotionText.text = reducedMotion ? "Motion  /  Reduced" : "Motion  /  Full";
        }

        public void ReachOut()
        {
            if (state != ScreenState.Decision) return;
            elapsed = 0;
            PlayDialogue();
            SetScreen(ScreenState.Ending);
        }

        private bool DraftsOpen => phase == 2 && draftChoice < 0 && HasDrafts;

        private bool HasDrafts => draftPanel && draftButtonA && draftButtonB;

        public void ActivatePrompt()
        {
            if (Time.unscaledTime < suppressActivateUntil) return;
            if (state == ScreenState.Ride) CheckTarget(true);
        }

        public void HoldPressed()
        {
            if (state != ScreenState.Ride || phase != 1 || inspected || !InReach(Current.prop.transform.position)) return;
            pointerHeld = true;
            BeginInteract();
        }

        public void HoldReleased() => pointerHeld = false;

        public void ChooseDraftA() => ChooseDraft(0);

        public void ChooseDraftB() => ChooseDraft(1);

        private void ChooseDraft(int choice)
        {
            if (state != ScreenState.Memory || !DraftsOpen) return;
            draftChoice = choice;
            if (draftEcho) draftEcho.text = "Unsent    /    “" + (choice == 0 ? draftA : draftB) + "”";
            PlayCue(confirm, 0.22f);
            if (draftPromptText) draftPromptText.gameObject.SetActive(false);
            if (draftButtonA) draftButtonA.gameObject.SetActive(false);
            if (draftButtonB) draftButtonB.gameObject.SetActive(false);
            if (reactionText) reactionText.gameObject.SetActive(false);
            if (draftAckText)
            {
                draftAckText.gameObject.SetActive(true);
                draftAckText.text = "Draft kept — \"" + (choice == 0 ? draftA : draftB) + "\"\n" + Current.reaction;
            }
            if (continueButton)
            {
                continueButton.gameObject.SetActive(true);
                continueButton.Select();
            }
            Trace("draft " + choice);
        }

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
                case ScreenState.Menu: return playButton;
                case ScreenState.Memory:
                    if (DraftsOpen && draftButtonA && draftButtonA.isActiveAndEnabled) return draftButtonA;
                    return continueButton;
                case ScreenState.Pause: return resumeButton;
                case ScreenState.Credits: return backButton;
                case ScreenState.Decision: return reachButton;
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

        private void UpdateHint(float dt)
        {
            if (!hint) return;
            hintTime += dt;
            if (phase > 0 || hintTime > 8.5f) hintDismissed = true;
            hint.alpha = Mathf.MoveTowards(hint.alpha, hintDismissed ? 0 : 1, dt * (hintDismissed ? 2.4f : 3.2f));
        }

        public void CloseMemory()
        {
            if (state != ScreenState.Memory || DraftsOpen) return;
            inspected = true;
            voice.Stop();
            if (Current.prop) Current.prop.SetActive(false);
            propReturning = false;
            SetScreen(ScreenState.Ride);
            Trace("memory complete");
        }

        private void ResetJourney()
        {
            trainAudio.Stop();
            music.Stop();
            cues.Stop();
            voice.Stop();
            landscapeTravel = 0;
            travelSpeed = 0.95f;
            departureFade = -1;
            daylightOpened = finalMusicStarted = false;
            finalDoorCue = doorFrame = hintDismissed = false;
            hintTime = 0;
            doorFrameBlend = 0;
            if (hint) hint.alpha = 0;
            if (epilogueLine) epilogueLine.alpha = 0;
            if (finalBarrier) finalBarrier.enabled = true;
            if (sunriseLight) sunriseLight.intensity = 0;
            phase = 0;
            elapsed = footsteps = animationTime = walkBlend = 0;
            gate = GateKind.None;
            revealTime = holdProgress = poseReveal = suppressActivateUntil = 0;
            settling = pointerHeld = propReturning = false;
            draftChoice = -1;
            if (draftEcho) draftEcho.text = "";
            fade.alpha = 0;
            ApplyPhase();
            currentWash = Current.wash;
            currentSky = Current.outside;
            trainAudio.volume = Current.trainVolume;
            view.transform.position = RideCameraPosition();
            cameraVelocity = Vector3.zero;
        }

        private void ApplyPhase()
        {
            inspected = Current.prop == null;
            gate = GateKind.None;
            revealTime = holdProgress = poseReveal = suppressActivateUntil = 0;
            settling = pointerHeld = propReturning = false;
            if (clockText) clockText.text = "00:00";
            if (chapterMix != null && phase < chapterMix.Length && chapterMix[phase])
                chapterMix[phase].TransitionTo(phase == 0 ? 0.05f : 0.72f);
            voice.Stop();
            motor.enabled = false;
            motor.transform.position = new Vector3(0, 0.025f,
                phase == phases.Length - 1 ? FinalStart : Beginning);
            motor.enabled = true;
            character.rotation = Quaternion.identity;
            doorLeft.localPosition = leftClosed;
            doorRight.localPosition = rightClosed;
            for (int i = 0; i < phases.Length; i++)
                if (phases[i].prop) phases[i].prop.SetActive(i == phase);
            ResetPropTransforms();
            PrepareMemoryLayout();
            if (holdBar) holdBar.SetActive(false);
            if (holdFill) holdFill.fillAmount = 0;

            chapterText.text = $"{phase + 1:00}   /   {Current.title.ToUpperInvariant()}";
            endingText.text = Current.reaction;
            SetPrompt("");
            UpdateBeacon();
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

            Vector3 before = motor.transform.position;
            motor.Move((direction.normalized * WalkSpeed + Vector3.down * 3) * dt);
            Vector3 displacement = motor.transform.position - before;
            displacement.y = 0;
            bool walking = direction.sqrMagnitude > 0.1f && displacement.sqrMagnitude > 0.000001f;
            if (walking)
            {
                hintDismissed = true;
                Quaternion face = Quaternion.LookRotation(direction);
                character.rotation = Quaternion.RotateTowards(character.rotation, face, dt * 530);
                footsteps += displacement.magnitude;
                if (footsteps >= 0.62f)
                {
                    footsteps = 0;
                    PlayCue(footstep, 0.19f);
                }
            }

            walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1 : 0, dt * 7);
        }

        private void CheckTarget(bool use)
        {
            if (!inspected && Current.prop && InReach(Current.prop.transform.position))
            {
                SetPrompt(PromptForCurrentProp());
                if (use) BeginInteract();
                return;
            }

            if (InReach(exit.position))
            {
                bool final = phase == phases.Length - 1;
                SetPrompt(inspected
                    ? (final ? "E   /   The last door" : "E   /   Open door")
                    : "Door locked   /   Something is still here");
                if (use && inspected)
                {
                    elapsed = 0;
                    if (final)
                    {
                        SetScreen(ScreenState.Decision);
                    }
                    else
                    {
                        PlayCue(door, 0.46f);
                        SetScreen(ScreenState.Transition);
                    }
                }
                else if (use)
                {
                    PlayCue(confirm, 0.10f);
                    Trace("locked door");
                }
                return;
            }

            SetPrompt("");
        }

        private string PromptForCurrentProp()
        {
            switch (phase)
            {
                case 0: return "E   /   Flip the ticket";
                case 1: return "Hold E   /   Steady the photograph";
                case 2: return "E   /   Wake the phone";
                default: return $"E   /   Inspect {Current.item}";
            }
        }

        private void SetPrompt(string text)
        {
            if (promptText) promptText.text = text;
            if (promptPlate) promptPlate.SetActive(!string.IsNullOrEmpty(text));
        }

        private void CapturePropRest()
        {
            propRestPosition = new Vector3[phases.Length];
            propRestRotation = new Quaternion[phases.Length];
            for (int i = 0; i < phases.Length; i++)
            {
                if (!phases[i].prop) continue;
                propRestPosition[i] = phases[i].prop.transform.localPosition;
                propRestRotation[i] = phases[i].prop.transform.localRotation;
            }
        }

        private void ResetPropTransforms()
        {
            for (int i = 0; i < phases.Length; i++)
            {
                if (!phases[i].prop) continue;
                phases[i].prop.transform.localPosition = propRestPosition[i];
                phases[i].prop.transform.localRotation = propRestRotation[i];
            }
        }

        private void PrepareMemoryLayout()
        {
            bool drafts = phase == 2 && HasDrafts;
            if (draftPanel) draftPanel.gameObject.SetActive(drafts);
            if (draftPromptText) draftPromptText.gameObject.SetActive(drafts);
            if (draftButtonA)
            {
                SetButtonLabel(draftButtonA, draftA);
                draftButtonA.gameObject.SetActive(drafts);
            }
            if (draftButtonB)
            {
                SetButtonLabel(draftButtonB, draftB);
                draftButtonB.gameObject.SetActive(drafts);
            }
            if (draftAckText)
            {
                draftAckText.text = "";
                draftAckText.gameObject.SetActive(false);
            }
            if (reactionText) reactionText.gameObject.SetActive(!drafts);
            if (continueButton) continueButton.gameObject.SetActive(!drafts);
        }

        private static void SetButtonLabel(Button button, string text)
        {
            if (!button) return;
            Text label = button.GetComponentInChildren<Text>(true);
            if (label) label.text = text;
        }

        private void BeginInteract()
        {
            if (state != ScreenState.Ride || inspected || !Current.prop) return;
            gate = phase == 1 ? GateKind.Hold : GateKind.Tap;
            revealTime = holdProgress = poseReveal = 0;
            settling = propReturning = false;
            SetScreen(ScreenState.Interact);
            SetPrompt(gate == GateKind.Hold ? "Hold E   /   Steady the photograph" : "E   /   " + InteractVerb());
            if (holdBar) holdBar.SetActive(gate == GateKind.Hold);
            if (holdFill) holdFill.fillAmount = 0;
            PlayCue(confirm, 0.20f);
            Trace("interaction start");
        }

        private string InteractVerb() => phase == 0 ? "Flip the ticket" : phase == 2 ? "Wake the phone" : "Inspect";

        private void UpdateInteract(bool held, float dt)
        {
            revealTime += dt;
            switch (gate)
            {
                case GateKind.Tap:
                {
                    float duration = (phase == 0 ? 0.62f : 0.48f) * (reducedMotion ? 0.5f : 1);
                    float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(revealTime / duration));
                    AnimateProp(t);
                    if (t >= 1) CompleteReveal();
                    break;
                }
                case GateKind.Hold:
                {
                    if (settling)
                    {
                        float duration = 0.34f * (reducedMotion ? 0.5f : 1);
                        float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(revealTime / duration));
                        if (t >= 1) CompleteReveal();
                        break;
                    }

                    if (!held)
                    {
                        CancelInteract();
                        break;
                    }

                    holdProgress = Mathf.MoveTowards(holdProgress, 1, dt / HoldSeconds);
                    AnimateProp(Mathf.SmoothStep(0, 1, holdProgress));
                    if (holdFill) holdFill.fillAmount = holdProgress;
                    if (holdProgress >= 1)
                    {
                        settling = true;
                        revealTime = 0;
                        PlayCue(confirm, 0.16f);
                    }
                    break;
                }
                default:
                    CancelInteract();
                    break;
            }
        }

        private void AnimateProp(float reveal)
        {
            if (!Current.prop) return;
            poseReveal = reveal;
            Transform prop = Current.prop.transform;
            Vector3 rest = propRestPosition[phase];
            Quaternion spin = propRestRotation[phase];
            if (phase == 0)
            {
                prop.localPosition = rest + Vector3.up * (0.07f * reveal);
                prop.localRotation = spin * Quaternion.Euler(180f * reveal, 0, 0);
            }
            else if (phase == 1)
            {
                prop.localPosition = rest + Vector3.up * (0.05f * reveal);
                prop.localRotation = spin * Quaternion.Euler(-18f * reveal, 0, 0);
            }
            else
            {
                prop.localPosition = rest + Vector3.up * (0.035f * reveal);
                prop.localRotation = spin * Quaternion.Euler(-12f * reveal, 0, 0);
            }
        }

        private void CancelInteract(bool snap = false)
        {
            suppressActivateUntil = Time.unscaledTime + 0.22f;
            gate = GateKind.None;
            holdProgress = poseReveal = revealTime = 0;
            settling = pointerHeld = false;
            if (holdBar) holdBar.SetActive(false);
            if (holdFill) holdFill.fillAmount = 0;
            if (snap) ResetPropTransforms();
            else propReturning = true;
            SetPrompt("");
            SetScreen(ScreenState.Ride);
            Trace("interaction cancelled");
        }

        private void CompleteReveal()
        {
            if (!Current.prop) { CancelInteract(); return; }
            inspected = true;
            gate = GateKind.None;
            holdProgress = 1;
            if (holdBar) holdBar.SetActive(false);
            SetPrompt("");
            OpenMemory();
        }

        private bool InReach(Vector3 point)
        {
            Vector3 delta = point - motor.transform.position;
            delta.y = 0;
            return delta.sqrMagnitude <= InspectRange * InspectRange;
        }

        private void OpenMemory()
        {
            Vector3 direction = Current.prop.transform.position - motor.transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.005f) character.rotation = Quaternion.LookRotation(direction);
            memoryLabel.text = string.IsNullOrEmpty(Current.label)
                ? Current.item.ToUpperInvariant() : Current.label;
            memoryText.text = Current.memory;
            reactionText.text = Current.reaction;
            bool hasImage = Current.item == "photograph" && memoryPhoto.texture != null;
            memoryPhoto.gameObject.SetActive(hasImage);
            memoryText.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, hasImage ? 282 : 478);
            PrepareMemoryLayout();
            PlayCue(chime ? chime : confirm, phase == 2 ? 0.12f : 0.30f);
            PlayDialogue();
            SetScreen(ScreenState.Memory);
        }

        private void LateUpdate()
        {
            if (state != ScreenState.Memory || phase > 1 || !handPhone || !Current.prop) return;
            // The same palm socket carries the printed keepsakes, with the print facing Yuna.
            Transform grip = handPhone.transform.parent;
            Vector3 towardFace = character.TransformPoint(0, 1.53f, 0) - grip.position;
            Quaternion pose = Quaternion.LookRotation(-towardFace, Vector3.up) * Quaternion.Euler(-90, 0, 0);
            Current.prop.transform.SetPositionAndRotation(grip.position + character.up * 0.025f, pose);
        }

        private void UpdateTransition(float dt)
        {
            elapsed += dt;
            if (fade.blocksRaycasts) OpenDoor(Mathf.SmoothStep(0, 1, elapsed / 0.55f));
            fade.alpha = Mathf.Clamp01((elapsed - 0.22f) / 0.52f);
            if (elapsed < 0.81f) return;
            if (fade.blocksRaycasts)
            {
                fade.blocksRaycasts = false;
                phase++;
                ApplyPhase();
                view.transform.position = RideCameraPosition();
                Vector3 p = motor.transform.position;
                view.transform.rotation = Quaternion.LookRotation(new Vector3(0.12f, 1.04f, p.z + 1.52f) - view.transform.position);
                currentWash = Current.wash;
                currentSky = Current.outside;
                cameraVelocity = Vector3.zero;
            }
            fade.alpha = 1 - Mathf.Clamp01((elapsed - 0.81f) / 0.72f);
            if (fade.alpha <= 0) SetScreen(ScreenState.Ride);
        }

        private void UpdateEnding(Keyboard keyboard, float dt)
        {
            elapsed += dt;
            if (!daylightOpened)
                character.rotation = Quaternion.RotateTowards(character.rotation, Quaternion.identity, dt * 80);

            float doorOpening = Mathf.SmoothStep(0, 1, (elapsed - 4.12f) / 1.1f);
            OpenDoor(doorOpening);
            if (!finalDoorCue && elapsed >= 4.12f)
            {
                finalDoorCue = true;
                PlayCue(door, 0.41f);
            }
            sunriseLight.intensity = doorOpening * 2.3f;
            if (!finalMusicStarted && elapsed > 3.7f)
            {
                finalMusicStarted = true;
                if (music.clip) music.Play();
            }

            if (elapsed < DoorReadyTime)
            {
                endingText.color = new Color(1, 0.94f, 0.87f, Mathf.SmoothStep(0, 1, elapsed / 0.45f));
                return;
            }

            if (!doorFrame)
            {
                doorFrame = true;
                cameraVelocity = Vector3.zero;
                return;
            }
            doorFrameBlend = Mathf.Clamp01((elapsed - DoorReadyTime) / (reducedMotion ? 0.30f : 1.20f));

            if (!daylightOpened)
            {
                if (elapsed < DoorReadyTime + (reducedMotion ? 0.34f : 1.25f)) return;
                daylightOpened = true;
                if (clockText) clockText.text = "00:01";
                finalBarrier.enabled = false;
                handPhone.SetActive(false);
                PlayCue(chime, 0.27f);
                endingText.text = "Walk toward the dawn";
                endingText.color = Color.white;
                Trace("door open");
            }

            if (departureFade < 0)
            {
                Move(keyboard, dt);
                if (motor.transform.position.z < ExitThreshold) return;
                departureFade = 0;
                endingText.text = "";
            }

            departureFade += dt;
            fade.alpha = Mathf.SmoothStep(0, 1, departureFade / 0.95f);
            if (fade.alpha < 1) return;
            trainAudio.Stop();
            voice.Stop();
            elapsed = 0;
            epilogueTitle.alpha = 0;
            if (epilogueLine) epilogueLine.alpha = 0;
            SetScreen(ScreenState.Epilogue);
            fade.alpha = 0;
        }

        private void PlayDialogue()
        {
            voice.Stop();
            voice.clip = Current.dialogue;
            if (voice.clip) voice.Play();
        }

        private void OpenDoor(float amount)
        {
            doorLeft.localPosition = leftClosed + Vector3.left * (amount * 0.56f);
            doorRight.localPosition = rightClosed + Vector3.right * (amount * 0.56f);
        }

        private void UpdateBeacon()
        {
            Vector3 point = inspected || !Current.prop
                ? exit.position + Vector3.up * 0.39f : Current.prop.transform.position;
            beacon.gameObject.SetActive(state == ScreenState.Ride);
            beacon.position = point + Vector3.up * 0.28f;
        }

        private void Animate(float dt)
        {
            animationTime += dt;
            beacon.Rotate(Vector3.up, dt * 47, Space.World);
            beacon.localScale = Vector3.one * (0.075f + 0.018f * Mathf.Sin(animationTime * 4));
            if (propReturning && Current.prop)
            {
                Transform prop = Current.prop.transform;
                float ease = 1 - Mathf.Exp(-dt * 12);
                prop.localPosition = Vector3.Lerp(prop.localPosition, propRestPosition[phase], ease);
                prop.localRotation = Quaternion.Slerp(prop.localRotation, propRestRotation[phase], ease);
                if ((prop.localPosition - propRestPosition[phase]).sqrMagnitude < 0.000001f
                    && Quaternion.Angle(prop.localRotation, propRestRotation[phase]) < 0.2f)
                {
                    prop.localPosition = propRestPosition[phase];
                    prop.localRotation = propRestRotation[phase];
                    propReturning = false;
                }
            }
            if (heroAnimator)
            {
                heroAnimator.SetFloat("Walk", walkBlend);
                heroAnimator.SetBool("Inspect", state == ScreenState.Interact || state == ScreenState.Memory
                    || state == ScreenState.Decision || state == ScreenState.Ending && !daylightOpened);
            }

            if (leftLeg && rightLeg && leftArm && rightArm)
            {
                float swing = Mathf.Sin(animationTime * 9.5f) * 22 * walkBlend;
                leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
                rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
                leftArm.localRotation = Quaternion.Euler(-swing * 0.56f, 0, -6);
                float inspectAngle = state == ScreenState.Memory ? -28
                    : state == ScreenState.Interact ? -24 * Mathf.Max(poseReveal, 0.35f) : swing * 0.56f;
                rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation,
                    Quaternion.Euler(inspectAngle, 0, 6), dt * 8);
            }
            if (ponytail) ponytail.localRotation = Quaternion.Euler(0, Mathf.Sin(animationTime * 4) * (3 + 8 * walkBlend), 0);
        }

        private void UpdateMood(float dt)
        {
            currentWash = Color.Lerp(currentWash, Current.wash, dt * 3);
            currentSky = Color.Lerp(currentSky, Current.outside, dt * 3);
            carriageLight.color = currentWash;
            if (backdrop)
            {
                backdrop.SetColor("_SkyTint", currentSky);
                if (state != ScreenState.Pause)
                {
                    float targetSpeed = phase == 2 ? 0.53f : phase == 3 ? 0.75f : 0.95f;
                    if (phase == 2 && Current.prop)
                    {
                        float distance = Mathf.Abs(Current.prop.transform.position.z - motor.transform.position.z);
                        float near = Mathf.InverseLerp(4.2f, 0.9f, distance);
                        targetSpeed = Mathf.Lerp(0.53f, 0.28f, near);
                    }
                    travelSpeed = Mathf.MoveTowards(travelSpeed, targetSpeed, dt * 0.40f);
                    landscapeTravel += dt * travelSpeed * (reducedMotion ? 0.22f : 1);
                    backdrop.SetFloat("_Travel", landscapeTravel);
                }
            }
            float duck = voice.isPlaying ? 0.46f : 1;
            trainAudio.volume = Mathf.MoveTowards(trainAudio.volume, Current.trainVolume * duck, dt * 0.8f);
            music.volume = Mathf.MoveTowards(music.volume, 0.50f * duck, dt * 0.8f);
        }

        private Vector3 RideCameraPosition()
        {
            Vector3 p = motor.transform.position;
            return new Vector3(-0.61f + p.x * 0.22f, 1.92f, Mathf.Max(-6.62f, p.z - 1.81f));
        }

        private void UpdateCamera(float dt)
        {
            Vector3 p = motor.transform.position;
            Vector3 position = RideCameraPosition();
            Vector3 look = new Vector3(p.x * 0.4f + 0.12f, 1.04f, p.z + 1.52f);
            if (state == ScreenState.Memory)
            {
                float side = Mathf.Sign(Current.prop.transform.position.x);
                position = new Vector3(-side * 0.89f, 1.46f, Mathf.Max(-6.52f, p.z - 0.78f));
                look = new Vector3(p.x * 0.75f + side * 0.25f, 1.26f, p.z + 0.12f);
                look += Vector3.Cross(Vector3.up, (look - position).normalized) * 0.34f;
            }
            else if (!reducedMotion && state == ScreenState.Decision)
            {
                position = new Vector3(-0.53f, 1.55f, Mathf.Min(6.55f, p.z + 0.82f));
                look = new Vector3(p.x + 0.03f, 1.405f, p.z + 0.12f);
            }
            else if (state == ScreenState.Ending)
            {
                Vector3 shoulder = new Vector3(-0.30f + p.x * 0.18f, 1.55f, Mathf.Max(-6.62f, p.z - 2.60f));
                Vector3 doorway = new Vector3(0.08f, 1.21f, 6.90f);
                if (!reducedMotion)
                {
                    Vector3 closeUp = new Vector3(-0.54f, 1.50f, Mathf.Min(6.60f, p.z + 0.93f));
                    Vector3 face = new Vector3(p.x, 1.49f, p.z + 0.07f);
                    float t = Mathf.SmoothStep(0, 1, doorFrameBlend);
                    position = Vector3.Lerp(closeUp, shoulder, t);
                    look = Vector3.Lerp(face, doorway, t);
                }
                else if (doorFrame)
                {
                    position = shoulder;
                    look = doorway;
                }
            }

            Transform cameraTransform = view.transform;
            cameraTransform.position = Vector3.SmoothDamp(cameraTransform.position, position, ref cameraVelocity, 0.21f, 25, dt);
            Quaternion aim = Quaternion.LookRotation(look - cameraTransform.position);
            cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, aim, dt * 8);
        }

        private void SetScreen(ScreenState next)
        {
            state = next;
            menu.SetActive(next == ScreenState.Menu);
            hud.SetActive(next == ScreenState.Ride || next == ScreenState.Interact);
            memory.SetActive(next == ScreenState.Memory);
            pause.SetActive(next == ScreenState.Pause);
            credits.SetActive(next == ScreenState.Credits);
            finished.SetActive(next == ScreenState.Finished);
            ending.SetActive(next == ScreenState.Ending);
            if (decision) decision.SetActive(next == ScreenState.Decision);
            if (epilogue) epilogue.SetActive(next == ScreenState.Epilogue);
            bool readingPhone = phase == 2 && next == ScreenState.Memory;
            if (readingPhone) Current.prop.SetActive(false);
            if (handPhone) handPhone.SetActive(readingPhone || next == ScreenState.Decision
                || next == ScreenState.Ending && !daylightOpened);
            fade.blocksRaycasts = next == ScreenState.Transition;
            UpdateBeacon();

            Button fallback = DefaultButton();
            if (fallback && fallback.isActiveAndEnabled) fallback.Select();
            else if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Trace(next.ToString());
        }

        private void PlayCue(AudioClip clip, float volume)
        {
            if (clip) cues.PlayOneShot(clip, volume);
        }

        private void Trace(string marker)
        {
            if (showStats) Debug.Log($"[Last Train QA] phase={phase + 1} {marker}");
        }

        private void MeasureRide()
        {
            if (!showStats) return;
            statsTime += Time.unscaledDeltaTime;
            statsFrames++;
            if (statsTime < 4) return;
            Debug.Log($"[Last Train QA] phase={phase + 1} fps={statsFrames / statsTime:F1} " +
                $"draws={(drawCalls.Valid ? drawCalls.LastValue : -1)} tris={(triangles.Valid ? triangles.LastValue : -1)} " +
                $"canvas={UnityEngine.Screen.width}x{UnityEngine.Screen.height}");
            statsFrames = 0;
            statsTime = 0;
        }
    }
}
