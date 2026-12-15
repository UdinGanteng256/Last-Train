using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LastTrainGame
{
    public sealed partial class LastTrain
    {
        public enum Finale { None, Exhausted, Home, Missing }
        public Finale Outcome { get; private set; }
        public int Meetings { get; private set; }
        public int LoopCount { get; private set; }
        public int IgnoredAnomalies { get; private set; }
        public int InspectedCount => inspectedItems.Count;
        public bool Replied { get; private set; }
        public bool HandHoldingProp => state == ScreenState.Inspect && heldProp != null;
        public bool IsExaminingPhone => state == ScreenState.Inspect && examined == seatPhone;
        public Transform HeldPropTransform => heldProp ? heldProp.transform : null;
        public Transform HandSocket => handSocket;

        public Button replyButton;
        public Text resultLabel, endingTierLabel, endingTrackerLabel, menuTrackerLabel;
        public Texture2D reunion;
        public AudioClip homeTheme;
        private bool seenThisVisit;
        public AudioClip otherHeel;
        public Transform gangway, watcher;
        public ShinigamiGaze watcherGaze;
        public GameObject depotWall, patina;
        public Material patinaMaterial;
        public Texture2D[] memories;
        public CanvasGroup memoryFrame;
        public RawImage memoryImage;
        public Text memoryLine, detailLabel, detailLine;
        public GameObject inspection;
        public Button closeDetail;
        public bool Inspecting => state == ScreenState.Inspect;
        public bool Recalling => memoryFrame && memoryFrame.alpha > .9f;
        public float Wear { get; private set; }

        private int nextFoot, inspectFrame, consumedSubmitFrame = -1;
        private GameObject examined;
        private Material patinaInstance;
        private Vector3 crossingOrigin;
        private Quaternion crossingRotation;
        private bool skipMemory;
        private readonly HashSet<string> inspectedItems = new();

        // Handheld inspection state
        private Transform handSocket;
        private Transform rightLowerArm, rightHand, rightFingers, rightThumb;
        private GameObject heldProp;
        private Transform heldOriginParent;
        private Vector3 heldOriginPos, heldOriginScale;
        private Quaternion heldOriginRot;
        private Transform detachedBag;
        private Vector3 bagOriginLocalPos, bagOriginLocalScale;
        private Quaternion bagOriginLocalRot;
        private bool phoneScreenWasEnabled;
        private float inspectHoldBlend;
        private Quaternion inspectCharTargetRot;
        private bool secretChimePlayed;

        private const string PrefEnding01 = "LastTrain.Ending.01";
        private const string PrefEnding02 = "LastTrain.Ending.02";
        private const string PrefEnding03 = "LastTrain.Ending.03";

        private void ResetMemories()
        {
            ReleaseHeldProp();
            ClosePassage();
            nextFoot = 0;
            examined = null;
            inspectedItems.Clear();
            LoopCount = 0;
            IgnoredAnomalies = 0;
            secretChimePlayed = false;
            if (inspection) inspection.SetActive(false);
            if (watcher) watcher.gameObject.SetActive(false);
            if (watcherGaze) watcherGaze.SetLoom(false);
            Wear = 0;
            if (patina) patina.SetActive(false);
            rightLowerArm = rightHand = rightFingers = rightThumb = handSocket = null;
            EnsureGripBones();
            RefreshEndingTracker();
        }

        private void Step(float gain)
        {
            PlayCue((nextFoot++ & 1) == 0 || !otherHeel ? footstep : otherHeel, gain);
        }

        private GameObject NearestObject()
        {
            GameObject item = null;
            float best = 1.55f;
            void Consider(GameObject candidate)
            {
                if (!candidate || !candidate.activeInHierarchy) return;
                var d = candidate.transform.position - motor.transform.position;
                float distance = Mathf.Abs(d.z) + .22f * Mathf.Abs(d.x);
                if (distance >= best) return;
                best = distance;
                item = candidate;
            }
            Consider(receipt);
            Consider(receiptDuplicate);
            Consider(cupRow);
            Consider(seatPhone);
            Consider(coatProp);
            return item;
        }

        private string ObjectName(GameObject item) => item == cupRow ? TrainCopy.Get("item.cups") :
            item == seatPhone ? TrainCopy.Get("item.phone") : item == coatProp ? TrainCopy.Get("item.coat") : TrainCopy.Get("item.receipt");

        private void Examine(GameObject item)
        {
            if (!item || state != ScreenState.Ride) return;
            inspectFrame = Time.frameCount;
            examined = item;
            inspectedItems.Add(ObjectName(item));
            BeginHoldProp(item);

            detailLabel.text = ObjectName(item).ToUpperInvariant();
            detailLine.text = item == seatPhone ? (beatIndex == 6 ?
                TrainCopy.Get("inspect.phone.close") :
                TrainCopy.Get("inspect.phone.dinner")) :
                item == coatProp ? TrainCopy.Get("inspect.coat") :
                item == cupRow ? TrainCopy.Get("inspect.cups") :
                receiptDuplicate && receiptDuplicate.activeSelf ? TrainCopy.Get("inspect.receipt.duplicate") :
                TrainCopy.Get("inspect.receipt.normal");
            replyButton.gameObject.SetActive(item == seatPhone && !Replied);
            if (item == seatPhone && Replied)
                detailLine.text = IgnoredAnomalies > 0
                    ? TrainCopy.Get("inspect.phone.sent.guilty")
                    : TrainCopy.Get("inspect.phone.sent.clean");
            replyButton.GetComponentInChildren<Text>().text = (usingPad ? "X" : "R") + "    /    " + TrainCopy.Get("prompt.reply");
            PlayCue(confirm, .23f);
            SetScreen(ScreenState.Inspect);
            closeDetail.GetComponentInChildren<Text>().text = (usingPad ? "A" : "E") + "    /    " + TrainCopy.Get("prompt.close");
            closeDetail.Select();
        }

        private void EnsureGripBones()
        {
            if (!rightLowerArm) rightLowerArm = FindBone("Right_LowerArm");
            if (!rightHand) rightHand = FindBone("Right_Hand");
            if (!rightFingers) rightFingers = FindBone("Right_Fingers");
            if (!rightThumb) rightThumb = FindBone("Right_Thumb");
            if (!handSocket) handSocket = FindBone("PhoneGrip") ?? rightHand;
        }

        private static void GetTruePalmBasis(Transform hand, out Vector3 palmNormal, out Vector3 handDir, out Vector3 thumbSide)
        {
            handDir = hand.up;
            Vector3 rawPalm = -hand.right - hand.forward;
            palmNormal = Vector3.ProjectOnPlane(rawPalm, handDir).normalized;
            if (palmNormal.sqrMagnitude < 0.001f) palmNormal = -hand.right;
            thumbSide = Vector3.Cross(palmNormal, handDir).normalized;
        }

        private void BeginHoldProp(GameObject item)
        {
            ReleaseHeldProp();
            EnsureGripBones();

            // Pick a single realistic item for Yuna to hold in her right hand.
            GameObject target = item;
            if (item == cupRow)
            {
                Transform singleCup = item.transform.Find("Paper cup 2") ?? item.transform.Find("Paper cup 1");
                if (singleCup) target = singleCup.gameObject;
            }
            else if (item == coatProp)
            {
                Transform bag = item.transform.Find("Bag");
                if (bag)
                {
                    detachedBag = bag;
                    bagOriginLocalPos = bag.localPosition;
                    bagOriginLocalRot = bag.localRotation;
                    bagOriginLocalScale = bag.localScale;
                    bag.SetParent(item.transform.parent, true);
                }
            }

            heldProp = target;
            heldOriginParent = heldProp.transform.parent;
            heldOriginPos = heldProp.transform.localPosition;
            heldOriginRot = heldProp.transform.localRotation;
            heldOriginScale = heldProp.transform.localScale;
            inspectHoldBlend = 0f;

            if (item == seatPhone && seatPhoneScreen)
            {
                phoneScreenWasEnabled = seatPhoneScreen.enabled;
                seatPhoneScreen.enabled = true;
                TintScreen(ScreenLit);
            }

            // Angle Yuna toward the camera on the left side of the frame so her face and held item read clearly.
            inspectCharTargetRot = Quaternion.LookRotation(new Vector3(-0.34f, 0f, -0.94f).normalized, Vector3.up);
        }

        private void ReleaseHeldProp()
        {
            if (heldProp)
            {
                heldProp.transform.SetParent(heldOriginParent, false);
                heldProp.transform.localPosition = heldOriginPos;
                heldProp.transform.localRotation = heldOriginRot;
                heldProp.transform.localScale = heldOriginScale;
                heldProp = null;
            }
            if (detachedBag && coatProp)
            {
                detachedBag.SetParent(coatProp.transform, false);
                detachedBag.localPosition = bagOriginLocalPos;
                detachedBag.localRotation = bagOriginLocalRot;
                detachedBag.localScale = bagOriginLocalScale;
                detachedBag = null;
            }
            if (examined == seatPhone && seatPhoneScreen)
            {
                seatPhoneScreen.enabled = phoneScreenWasEnabled || (Current != null && Current.anomalyKind == "self");
                if (phoneGlow)
                {
                    phoneGlow.transform.position = phoneRest + Vector3.up * .13f;
                    phoneGlow.intensity = Current != null && Current.anomalyKind == "self" ? .075f * (1f - settle) : 0f;
                }
            }
            inspectHoldBlend = 0f;
        }

        private void LateUpdate()
        {
            if (state != ScreenState.Inspect || !heldProp) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            character.rotation = Quaternion.RotateTowards(character.rotation, inspectCharTargetRot, dt * 420f);
            float blendSeconds = reducedMotion ? 0.12f : 0.28f;
            inspectHoldBlend = Mathf.MoveTowards(inspectHoldBlend, 1f, dt / blendSeconds);
            float ease = Mathf.SmoothStep(0f, 1f, inspectHoldBlend);

            EnsureGripBones();

            (float forearmDrop, float supinate, float wristPitch, float fingerCurl, float thumbOppose, float thumbCurl) =
                examined == seatPhone ? (2f, 6f, -10f, 28f, 36f, 18f) :
                examined == cupRow    ? (4f, -14f, -10f, 46f, 38f, 18f) :
                examined == coatProp  ? (28f, 22f, -58f, 20f, 24f, 12f) :
                                        (2f, 10f, -8f, 30f, 40f, 20f);

            Vector3 palmCenter, palmNormal, handDir, thumbSide;
            if (rightLowerArm && rightHand && rightFingers && rightThumb)
            {
                if (Mathf.Abs(forearmDrop) > 0.01f)
                    rightLowerArm.rotation = Quaternion.AngleAxis(forearmDrop * ease, character.right) * rightLowerArm.rotation;

                Vector3 forearmDir = (rightHand.position - rightLowerArm.position).normalized;
                if (forearmDir.sqrMagnitude > 0.001f && Mathf.Abs(supinate) > 0.01f)
                    rightLowerArm.rotation = Quaternion.AngleAxis(-supinate * 0.45f * ease, forearmDir) * rightLowerArm.rotation;

                GetTruePalmBasis(rightHand, out _, out Vector3 handDir0, out _);
                if (Mathf.Abs(supinate) > 0.01f)
                    rightHand.rotation = Quaternion.AngleAxis(-supinate * 0.55f * ease, handDir0) * rightHand.rotation;

                GetTruePalmBasis(rightHand, out _, out _, out Vector3 thumbSide0);
                if (Mathf.Abs(wristPitch) > 0.01f)
                    rightHand.rotation = Quaternion.AngleAxis(wristPitch * ease, thumbSide0) * rightHand.rotation;

                GetTruePalmBasis(rightHand, out palmNormal, out handDir, out thumbSide);

                rightFingers.rotation = Quaternion.AngleAxis(-fingerCurl * ease, thumbSide) * rightFingers.rotation;
                rightThumb.rotation = Quaternion.AngleAxis(thumbOppose * ease, handDir) * rightThumb.rotation;
                rightThumb.rotation = Quaternion.AngleAxis(-thumbCurl * ease, thumbSide) * rightThumb.rotation;

                palmCenter = Vector3.Lerp(rightHand.position, rightFingers.position, 0.65f);
            }
            else
            {
                palmCenter = handSocket ? handSocket.position : character.TransformPoint(0.10f, 1.24f, 0.24f);
                handDir = (character.up * 0.88f - character.right * 0.42f + character.forward * 0.16f).normalized;
                palmNormal = Vector3.ProjectOnPlane(-character.forward * 0.82f - character.right * 0.52f, handDir).normalized;
                if (palmNormal.sqrMagnitude < 0.001f) palmNormal = -character.forward;
                thumbSide = Vector3.Cross(palmNormal, handDir).normalized;
            }

            Vector3 desiredPos;
            Quaternion desiredRot;
            Vector3 desiredScale;

            if (examined == seatPhone)
            {
                Vector3 phoneNormal = (palmNormal * 0.90f + handDir * 0.16f - thumbSide * 0.34f).normalized;
                Vector3 phoneTop = Vector3.ProjectOnPlane(handDir, phoneNormal).normalized;
                if (phoneTop.sqrMagnitude < 0.001f) phoneTop = Vector3.up;
                desiredPos = palmCenter + palmNormal * 0.045f + handDir * 0.036f - thumbSide * 0.008f;
                desiredRot = Quaternion.LookRotation(phoneTop, phoneNormal);
                desiredScale = new Vector3(0.068f, 0.010f, 0.140f);
                if (phoneGlow)
                {
                    phoneGlow.transform.position = desiredPos + phoneNormal * 0.065f;
                    phoneGlow.intensity = 0.022f;
                }
            }
            else if (examined == cupRow)
            {
                Vector3 cupUp = (Vector3.up * 0.96f + palmNormal * 0.12f).normalized;
                Vector3 cupFwd = Vector3.ProjectOnPlane(character.forward, cupUp).normalized;
                if (cupFwd.sqrMagnitude < 0.001f) cupFwd = character.forward;
                desiredPos = palmCenter + palmNormal * 0.049f + handDir * 0.022f + thumbSide * 0.004f;
                desiredRot = Quaternion.LookRotation(cupFwd, cupUp);
                desiredScale = heldOriginScale * 0.80f;
            }
            else if (examined == coatProp)
            {
                Vector3 coatUp = (character.up * 0.82f + character.forward * 0.44f - character.right * 0.24f).normalized;
                Vector3 coatFwd = Vector3.ProjectOnPlane(handDir * 0.80f + character.forward * 0.40f, coatUp).normalized;
                if (coatFwd.sqrMagnitude < 0.001f) coatFwd = Vector3.ProjectOnPlane(character.forward, coatUp).normalized;
                desiredPos = palmCenter + palmNormal * 0.016f + coatUp * 0.041f + handDir * 0.028f + character.forward * 0.016f;
                desiredRot = Quaternion.LookRotation(coatFwd, coatUp);
                desiredScale = new Vector3(0.210f, 0.046f, 0.154f);
            }
            else
            {
                Vector3 slipNormal = (palmNormal * 0.90f + handDir * 0.18f - thumbSide * 0.34f).normalized;
                Vector3 slipTop = Vector3.ProjectOnPlane(handDir, slipNormal).normalized;
                if (slipTop.sqrMagnitude < 0.001f) slipTop = Vector3.up;
                desiredPos = palmCenter + palmNormal * 0.044f + handDir * 0.054f + thumbSide * 0.002f;
                desiredRot = Quaternion.LookRotation(slipTop, slipNormal) * Quaternion.Euler(0f, 90f, 0f);
                desiredScale = new Vector3(0.116f, 0.0018f, 0.060f);
            }

            Vector3 originWorldPos = heldOriginParent ? heldOriginParent.TransformPoint(heldOriginPos) : heldOriginPos;
            Quaternion originWorldRot = heldOriginParent ? heldOriginParent.rotation * heldOriginRot : heldOriginRot;

            heldProp.transform.position = Vector3.Lerp(originWorldPos, desiredPos, ease);
            heldProp.transform.rotation = Quaternion.Slerp(originWorldRot, desiredRot, ease);
            heldProp.transform.localScale = Vector3.Lerp(heldOriginScale, desiredScale, ease);
        }

        public void SendReply()
        {
            if (state != ScreenState.Inspect || examined != seatPhone || Replied) return;
            Replied = true;
            detailLine.text = IgnoredAnomalies > 0
                ? TrainCopy.Get("inspect.reply.sent.guilty")
                : TrainCopy.Get("inspect.reply.sent.clean");
            replyButton.gameObject.SetActive(false);
            closeDetail.Select();
            PlayCue(chime, .23f);
        }

        public void CloseInspection()
        {
            if (state != ScreenState.Inspect || Time.frameCount == inspectFrame) return;
            // The EventSystem may process South before the director sees the same press.
            consumedSubmitFrame = Time.frameCount;
            ReleaseHeldProp();
            examined = null;
            SetScreen(ScreenState.Ride);
            CheckDoors(false);
        }

        private void UpdateHaunting()
        {
            if (state == ScreenState.Pause || state == ScreenState.Inspect) return;
            if (Outcome == Finale.Missing || (state == ScreenState.Transition && !transitionAdvance && !transitionPayload)) return;
            bool active = state == ScreenState.Ride && Current.isAnomaly;
            float proximity = Mathf.InverseLerp(Beginning, 4.5f, motor.transform.position.z);
            float fracture = active ? (1 - settle) * (.40f + .60f * proximity) : 0;

            // P0.1: Decouple global patina spoiler! Patina only fires on anomalies that explicitly own it
            // (self / corrosion), deep Car 00 looping (LoopCount >= 3), or severe exhaustion bleed (IgnoredAnomalies >= 2).
            float loopWear = state == ScreenState.Ride && LoopCount >= 3
                ? Mathf.Clamp01((LoopCount - 2) * 0.22f)
                : 0f;
            float anomalyWear = 0f;
            if (active && (Current.enablePatina || IgnoredAnomalies >= 2))
            {
                if (Current.anomalyKind == "corrosion")
                    anomalyWear = Mathf.SmoothStep(0f, 0.85f, Mathf.InverseLerp(-0.5f, 4.2f, motor.transform.position.z)) * (1f - settle);
                else
                    anomalyWear = fracture * (.25f + .16f * beatIndex + .10f * confusionLevel + .08f * IgnoredAnomalies);
            }

            Wear = Mathf.Clamp01(Mathf.Max(loopWear, anomalyWear));
            if (patina.activeSelf != (Wear > .005f)) patina.SetActive(Wear > .005f);
            if (patina.activeSelf) patinaInstance.SetFloat("_Wear", Wear);

            // A12 Window Watcher: Shinigami stands motionless outside the right glass tracking Yuna.
            bool windowStare = active && Current.windowWatcher && settle < 0.75f;
            bool nearDeath = active && Current.anomalyKind == "self" && fracture > .42f;
            bool showWatcher = nearDeath || windowStare;
            if (watcher.gameObject.activeSelf != showWatcher) watcher.gameObject.SetActive(showWatcher);
            if (windowStare)
            {
                watcher.localPosition = new Vector3(2.15f, -0.05f, 2.60f);
                watcher.localRotation = Quaternion.Euler(0, -90f, 0);
                if (watcherGaze) watcherGaze.SetLoom(false);
            }
            else if (nearDeath)
            {
                float lean = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.42f, .86f, fracture));
                watcher.localPosition = new Vector3(Mathf.Lerp(-1.75f, -.84f, lean), 0, 6.49f);
                watcher.localRotation = Quaternion.Euler(0, 0, -lean * 6);
                if (fracture > .72f && !seenThisVisit)
                {
                    RegisterMeeting();
                    if (Meetings >= 3 && LoopCount >= 4) { BeginLost(); return; }
                }
            }
            if (active && Current.anomalyKind == "self")
                clockText.text = calmClues ? "23:42" : fracture > .72f ? "*(#$%" : fracture > .54f ? "0#:!8" : "--:--";
            else if (state == ScreenState.Ride && !Current.isAnomaly && LoopCount >= 3)
                clockText.text = LoopCount >= 5 ? "*(#$%" : "00:00";
        }

        private void OpenPassage(bool front)
        {
            crossingOrigin = view.transform.position;
            crossingRotation = view.transform.rotation;
            gangway.SetPositionAndRotation(new Vector3(0, 0, front ? 7f : -7f), Quaternion.Euler(0, front ? 0 : 180, 0));
            depotWall.SetActive(false);
            gangway.gameObject.SetActive(true);
            memoryImage.texture = memories[beatIndex];
            memoryLine.text = TrainCopy.Get($"memory.{beatIndex + 1}");
            memoryFrame.alpha = 0;
            watcher.gameObject.SetActive(false);
            memoryFrame.gameObject.SetActive(transitionAdvance && !transitionIgnored);
            skipMemory = false;
            SetDoorOpen(front, 0);
        }

        private void ClosePassage()
        {
            memoryFrame.alpha = 0;
            memoryFrame.gameObject.SetActive(false);
            gangway.gameObject.SetActive(false);
            depotWall.SetActive(true);
        }

        private void RegisterMeeting()
        {
            if (seenThisVisit) return;
            seenThisVisit = true;
            Meetings++;
            PlayCue(door, .18f);
        }

        private void ShowWatcherInDoor()
        {
            RegisterMeeting();
            watcher.gameObject.SetActive(true);
            float depth = Meetings >= 3 ? 1.95f : Meetings == 2 ? 2.25f : 2.65f;
            watcher.SetPositionAndRotation(gangway.TransformPoint(.14f, 0, depth),
                gangway.rotation * Quaternion.Euler(0, 0, -4));
            if (watcherGaze) watcherGaze.SetLoom(Meetings >= 3);
        }

        private void BeginLost()
        {
            Outcome = Finale.Missing;
            endingElapsed = 0;
            secretChimePlayed = false;
            if (watcherGaze) watcherGaze.SetLoom(true);
            SetScreen(ScreenState.TerminalEnding);
            trainAudio.Stop();
            music.Stop();
            fade.alpha = 0;
            phoneNotice.alpha = 0;
            currentWash = new Color(.54f, .58f, .71f);
            clockText.text = "00:00";
        }

        private void BeginHome()
        {
            Outcome = Finale.Home;
            endingElapsed = 0;
            SetScreen(ScreenState.TerminalEnding);
            trainAudio.Stop();
            music.Stop();
            music.clip = homeTheme;
            music.loop = false;
            music.volume = 0;
            music.Play();
            memoryLine.text = TrainCopy.Get("memory.homeLine");
        }

        private void UpdateAlternate(float dt)
        {
            endingElapsed += dt;
            float t = endingElapsed;
            if (Outcome == Finale.Home)
            {
                music.volume = .34f * MusicVolumeScale * Mathf.SmoothStep(0, 1, t / 2) * Mathf.Clamp01((11 - t) / 2);
                fade.alpha = t < 2 ? Mathf.SmoothStep(0, 1, (t - 1.25f) / .75f) :
                    t < 9 ? 1 - Mathf.SmoothStep(0, 1, (t - 2) / 1.1f) : Mathf.SmoothStep(0, 1, (t - 9) / 2);
                if (t >= 2)
                {
                    memoryImage.texture = reunion;
                    memoryLine.text = t < 6 ? TrainCopy.Get("memory.welcome") : TrainCopy.Get("memory.dinner");
                }
                if (t >= 11) { music.Stop(); FinishTerminal(); }
                return;
            }
            // Secret Ending 03: dramatic close-up of the Shinigami's tracking gaze, then the endless 00:00 midnight train.
            fade.alpha = t < 2.6f ? Mathf.SmoothStep(0, 1, (t - 1.85f) / .75f) :
                t < 9.2f ? 1 - Mathf.SmoothStep(0, 1, (t - 2.6f) / .9f) : Mathf.SmoothStep(0, 1, (t - 9.2f) / 1.5f);
            if (t < 2.6f)
            {
                Vector3 eye = watcherGaze && watcherGaze.headBone
                    ? watcherGaze.headBone.position + Vector3.up * 0.04f
                    : watcher.TransformPoint(-.24f, 1.62f, -.12f);
                // Keep the lens cleanly past the adjacent car's entrance jamb while letting the eyes follow the camera.
                float distance = gangway.gameObject.activeSelf ? 1.05f : 1.58f;
                Vector3 fwd = watcher.forward;
                Vector3 pos = eye - fwd * (reducedMotion ? distance : Mathf.Lerp(distance, .78f, t / 2.6f));
                pos.x += reducedMotion ? 0f : Mathf.Sin(t * 1.4f) * 0.14f;
                view.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(eye - pos));
                return;
            }
            if (watcher.gameObject.activeSelf)
            {
                watcher.gameObject.SetActive(false);
                character.gameObject.SetActive(false);
                patina.SetActive(false);
                SetDoorOpen(true, 0);
                SetDoorOpen(false, 0);
                ClosePassage();
                clockText.text = "00:00";
                seatPhone.SetActive(true);
                seatPhoneScreen.enabled = true;
                TintScreen(new Color(0.95f, 0.87f, 0.64f, 1f));
                phoneGlow.intensity = .14f;
                PlayCue(chime, .26f);
            }
            if (t >= 6.4f && !secretChimePlayed)
            {
                secretChimePlayed = true;
                PlayCue(chime, .22f);
            }
            var cameraPoint = new Vector3(-.28f, 1.43f, reducedMotion ? -4 : Mathf.Lerp(-4, -1.8f, (t - 2.6f) / 7.5f));
            view.transform.SetPositionAndRotation(cameraPoint, Quaternion.LookRotation(new Vector3(.35f, .9f, 5) - cameraPoint));
            string secretCopy = t < 6.0f
                ? TrainCopy.Get("ending.secret.line1")
                : TrainCopy.Get("ending.secret.line2");
            SetEndingLine(secretCopy, Mathf.Clamp01((t - 3.0f) * 2));
            if (t >= 10.7f) FinishTerminal();
        }

        private void TravelCamera()
        {
            float sign = transitionFront ? 1 : -1;
            float push = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / 1.75f));
            SetDoorOpen(transitionFront, Mathf.SmoothStep(0, 1, elapsed / .65f));
            Vector3 aim = new Vector3(0, 1.19f, sign * 12f);
            Vector3 approach = new Vector3(-.37f, 1.68f, sign * 5.52f);
            Vector3 far = new Vector3(-.06f, 1.36f, sign * (transitionAdvance ? 9.82f : 7.38f));
            float pivot = Mathf.SmoothStep(0, 1, elapsed / .52f);
            Vector3 pos = Vector3.Lerp(crossingOrigin, Vector3.Lerp(approach, far, reducedMotion ? .58f : push), pivot);
            view.transform.SetPositionAndRotation(pos, Quaternion.Slerp(crossingRotation, Quaternion.LookRotation(aim - pos), pivot));
        }

        private void Cross(float dt, bool skip)
        {
            elapsed += dt;
            TravelCamera();
            float memoryAt = useDeterministicQAOrder ? 2.24f : 1.65f;
            float skipAt = useDeterministicQAOrder ? 3.52f : (PlayerPrefs.GetInt(PrefRunsCompleted, 0) > 0 ? 1.95f : 2.35f);
            float autoAt = useDeterministicQAOrder ? 6.75f : 5.20f;
            if (elapsed >= memoryAt && memoryFrame.alpha == 0) PlayCue(chime, .19f);
            memoryFrame.alpha = Mathf.SmoothStep(0, 1, (elapsed - memoryAt) / .55f);
            if (skip && elapsed >= skipAt) skipMemory = true;
            if (elapsed < autoAt && !skipMemory) return;

            // Swap the carriage only behind the fully visible memory.
            transitionPayload = true;
            beatIndex++;
            motor.enabled = false;
            motor.transform.SetPositionAndRotation(new Vector3(0, .025f, Beginning), Quaternion.identity);
            motor.enabled = true;
            character.localRotation = Quaternion.identity;
            SetDoorOpen(true, 0);
            SetDoorOpen(false, 0);
            gangway.gameObject.SetActive(false);
            depotWall.SetActive(true);
            cameraVelocity = Vector3.zero;
            if (!transitionToEnding)
            {
                ApplyBeat();
                currentWash = Current.wash;
                currentSky = Current.outside;
                view.transform.position = RideCameraPosition();
            }
            else
            {
                // Happy Ending: answered Ibu and stayed lucid (1-mistake grace in normal play; strict 0 in QA).
                int maxAllowed = useDeterministicQAOrder ? 0 : 1;
                if (Replied && IgnoredAnomalies <= maxAllowed) BeginHome();
                else { Outcome = Finale.Exhausted; BeginTerminal(); }
                fade.alpha = 0;
            }
            elapsed = 0;
        }

        private void RecordEndingDiscovery(Finale outcome)
        {
            if (outcome == Finale.Exhausted) PlayerPrefs.SetInt(PrefEnding01, 1);
            else if (outcome == Finale.Home) PlayerPrefs.SetInt(PrefEnding02, 1);
            else if (outcome == Finale.Missing) PlayerPrefs.SetInt(PrefEnding03, 1);
            PlayerPrefs.Save();
            RefreshEndingTracker();
        }

        private void RefreshEndingTracker()
        {
            bool e1 = PlayerPrefs.GetInt(PrefEnding01, 0) == 1;
            bool e2 = PlayerPrefs.GetInt(PrefEnding02, 0) == 1;
            bool e3 = PlayerPrefs.GetInt(PrefEnding03, 0) == 1;
            int count = (e1 ? 1 : 0) + (e2 ? 1 : 0) + (e3 ? 1 : 0);
            string summary = $"Endings  {count}/3    ·    " +
                $"[01 Bad {(e1 ? "✓" : "?")}]   [02 Happy {(e2 ? "✓" : "?")}]   [03 Secret {(e3 ? "★" : "?")}]";
            if (endingTrackerLabel) endingTrackerLabel.text = summary;
            if (menuTrackerLabel) menuTrackerLabel.text = summary;
        }
    }
}
