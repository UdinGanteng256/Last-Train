using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unity.Profiling;

namespace LastTrainGame
{
    public sealed class LastTrain : MonoBehaviour
    {
        private enum ScreenState { Menu, Ride, Memory, Pause, Credits, Transition, Ending, Finished }

        [Serializable]
        public sealed class Phase
        {
            public string title, item;
            [TextArea] public string memory, reaction;
            public GameObject prop;
            public Color wash, outside;
            [Range(0, 1)] public float trainVolume;
        }

        public Phase[] phases;
        public CharacterController motor;
        public Transform character, leftLeg, rightLeg, leftArm, rightArm, ponytail;
        public Animator heroAnimator;
        public Camera view;
        public Transform exit, doorLeft, doorRight, beacon;
        public Renderer outside;
        public Light carriageLight;
        public CanvasGroup fade;
        public RawImage memoryPhoto;
        public GameObject menu, hud, memory, pause, credits, finished, ending;
        public Text chapterText, promptText, memoryLabel, memoryText, reactionText, endingText;
        public Text menuAudioText, pauseAudioText;
        public Button playButton, continueButton, resumeButton, backButton, replayButton;
        public AudioSource trainAudio, cues, music;
        public AudioClip footstep, door, confirm;

        private const float Beginning = -5.25f;
        private const float WalkSpeed = 1.52f;
        private const float InspectRange = 1.17f;
        private ScreenState state;
        private ScreenState creditReturn;
        private int phase;
        private bool inspected, muted;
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
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;

            switch (state)
            {
                case ScreenState.Ride:
                    if (escape) OpenPause();
                    else
                    {
                        Move(keyboard, dt);
                        CheckTarget(pressedE);
                        MeasureRide();
                    }
                    break;
                case ScreenState.Menu:
                    if (pressedE) Begin();
                    break;
                case ScreenState.Memory:
                    if (escape || pressedE) CloseMemory();
                    break;
                case ScreenState.Pause:
                    if (escape || pressedE) Resume();
                    break;
                case ScreenState.Credits:
                    if (escape || pressedE) CloseCredits();
                    break;
                case ScreenState.Transition:
                    UpdateTransition(dt);
                    break;
                case ScreenState.Ending:
                    UpdateEnding(dt);
                    break;
                case ScreenState.Finished:
                    if (escape) OpenMenu();
                    else if (pressedE) Begin();
                    break;
            }

            if (state != ScreenState.Ride) walkBlend = Mathf.MoveTowards(walkBlend, 0, dt * 7);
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
            if (state != ScreenState.Ride) return;
            trainAudio.Pause();
            SetScreen(ScreenState.Pause);
        }

        public void Resume()
        {
            if (state != ScreenState.Pause) return;
            trainAudio.UnPause();
            SetScreen(ScreenState.Ride);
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
            trainAudio.mute = cues.mute = music.mute = muted;
            menuAudioText.text = pauseAudioText.text = muted ? "Sound  /  Off" : "Sound  /  On";
        }

        public void CloseMemory()
        {
            if (state != ScreenState.Memory) return;
            inspected = true;
            SetScreen(ScreenState.Ride);
            Trace("memory complete");
        }

        private void ResetJourney()
        {
            trainAudio.Stop();
            music.Stop();
            cues.Stop();
            phase = 0;
            elapsed = footsteps = animationTime = walkBlend = 0;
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
            motor.enabled = false;
            motor.transform.position = new Vector3(0, 0.025f, Beginning);
            motor.enabled = true;
            character.rotation = Quaternion.identity;
            doorLeft.localPosition = leftClosed;
            doorRight.localPosition = rightClosed;
            for (int i = 0; i < phases.Length; i++)
                if (phases[i].prop) phases[i].prop.SetActive(i == phase);

            chapterText.text = $"{phase + 1:00}   /   {Current.title.ToUpperInvariant()}";
            endingText.text = Current.reaction;
            promptText.text = "";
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

            Vector3 before = motor.transform.position;
            motor.Move((direction.normalized * WalkSpeed + Vector3.down * 3) * dt);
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
                    PlayCue(footstep, 0.19f);
                }
            }

            walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1 : 0, dt * 7);
        }

        private void CheckTarget(bool use)
        {
            if (!inspected && InReach(Current.prop.transform.position))
            {
                promptText.text = $"E   /   Inspect {Current.item}";
                if (use) OpenMemory();
                return;
            }

            if (InReach(exit.position))
            {
                promptText.text = inspected ? "E   /   Open door" : "Door locked   /   Something is still here";
                if (use && inspected)
                {
                    PlayCue(door, 0.46f);
                    elapsed = 0;
                    if (phase == phases.Length - 1)
                    {
                        SetScreen(ScreenState.Ending);
                        if (music.clip) music.Play();
                    }
                    else SetScreen(ScreenState.Transition);
                }
                else if (use) Trace("locked door");
                return;
            }

            promptText.text = "";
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
            memoryLabel.text = Current.item.ToUpperInvariant();
            memoryText.text = Current.memory;
            reactionText.text = Current.reaction;
            memoryPhoto.gameObject.SetActive(Current.item == "photograph" && memoryPhoto.texture != null);
            PlayCue(confirm, 0.35f);
            SetScreen(ScreenState.Memory);
        }

        private void UpdateTransition(float dt)
        {
            elapsed += dt;
            OpenDoor(Mathf.SmoothStep(0, 1, elapsed / 0.48f));
            fade.alpha = Mathf.Clamp01(elapsed / 0.48f);
            if (elapsed < 0.57f) return;
            if (fade.blocksRaycasts)
            {
                fade.blocksRaycasts = false;
                phase++;
                ApplyPhase();
                view.transform.position = RideCameraPosition();
                cameraVelocity = Vector3.zero;
            }
            fade.alpha = 1 - Mathf.Clamp01((elapsed - 0.57f) / 0.65f);
            if (fade.alpha <= 0) SetScreen(ScreenState.Ride);
        }

        private void UpdateEnding(float dt)
        {
            elapsed += dt;
            character.rotation = Quaternion.RotateTowards(character.rotation, Quaternion.identity, dt * 80);
            OpenDoor(Mathf.SmoothStep(0, 1, (elapsed - 1.15f) / 2.7f));
            endingText.color = new Color(1, 0.92f, 0.83f, Mathf.SmoothStep(0, 1, (elapsed - 2f) / 1.2f));
            fade.alpha = Mathf.Clamp01((elapsed - 6.1f) / 1.6f);
            if (elapsed < 7.8f) return;
            fade.alpha = 0;
            trainAudio.Stop();
            SetScreen(ScreenState.Finished);
        }

        private void OpenDoor(float amount)
        {
            doorLeft.localPosition = leftClosed + Vector3.left * (amount * 0.56f);
            doorRight.localPosition = rightClosed + Vector3.right * (amount * 0.56f);
        }

        private void UpdateBeacon()
        {
            Vector3 point = inspected ? exit.position + Vector3.up * 0.39f : Current.prop.transform.position;
            beacon.position = point + Vector3.up * 0.28f;
        }

        private void Animate(float dt)
        {
            animationTime += dt;
            beacon.Rotate(Vector3.up, dt * 47, Space.World);
            beacon.localScale = Vector3.one * (0.075f + 0.018f * Mathf.Sin(animationTime * 4));
            if (heroAnimator)
            {
                heroAnimator.SetFloat("Walk", walkBlend);
                heroAnimator.SetBool("Inspect", state == ScreenState.Memory);
            }

            if (leftLeg && rightLeg && leftArm && rightArm)
            {
                float swing = Mathf.Sin(animationTime * 9.5f) * 22 * walkBlend;
                leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
                rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
                leftArm.localRotation = Quaternion.Euler(-swing * 0.56f, 0, -6);
                float inspectAngle = state == ScreenState.Memory ? -28 : swing * 0.56f;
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
            backdrop.SetColor("_SkyTint", currentSky);
            if (state != ScreenState.Pause) backdrop.SetFloat("_Travel", animationTime * (phase == 2 ? 0.055f : 0.13f));
            trainAudio.volume = Mathf.MoveTowards(trainAudio.volume, Current.trainVolume, dt * 0.28f);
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
            else if (state == ScreenState.Ending || state == ScreenState.Finished)
            {
                float pan = Mathf.SmoothStep(0, 1, elapsed / 4.8f);
                position = Vector3.Lerp(position, new Vector3(-1.19f, 1.39f, p.z + 0.13f), pan);
                look = Vector3.Lerp(look, new Vector3(p.x, 1.35f, p.z + 0.42f), pan);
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
            hud.SetActive(next == ScreenState.Ride);
            memory.SetActive(next == ScreenState.Memory);
            pause.SetActive(next == ScreenState.Pause);
            credits.SetActive(next == ScreenState.Credits);
            finished.SetActive(next == ScreenState.Finished);
            ending.SetActive(next == ScreenState.Ending);
            fade.blocksRaycasts = next == ScreenState.Transition;
            UpdateBeacon();

            switch (next)
            {
                case ScreenState.Menu: playButton.Select(); break;
                case ScreenState.Memory: continueButton.Select(); break;
                case ScreenState.Pause: resumeButton.Select(); break;
                case ScreenState.Credits: backButton.Select(); break;
                case ScreenState.Finished: replayButton.Select(); break;
                default: EventSystem.current.SetSelectedGameObject(null); break;
            }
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
