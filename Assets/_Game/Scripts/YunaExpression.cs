using UnityEngine;

namespace LastTrainGame
{
    /// <summary>
    /// Drives Yuna's subtle living details: natural blinking with fatigue/relief modulation,
    /// gentle idle breathing, attentive head glances (including looking directly down at
    /// held items during Inspect), and soft ponytail secondary motion.
    /// </summary>
    public sealed class YunaExpression : MonoBehaviour
    {
        [SerializeField] private LastTrain journey;
        [SerializeField] private SkinnedMeshRenderer face;

        private int blinkIndex = -1;
        private int reliefIndex = -1;
        private float blinkClock;
        private float relief;
        private float fatigueBlink;
        private float breathClock;
        private float lookYaw;
        private float lookPitch;
        private float lastRootYaw;
        private float tailSway;

        private Transform headBone;
        private Transform chestBone;
        private Transform tailBone;

        public void Bind(LastTrain director, SkinnedMeshRenderer head)
        {
            journey = director;
            face = head;
        }

        private void Awake()
        {
            if (!journey || !face || !face.sharedMesh)
            {
                enabled = false;
                return;
            }

            blinkIndex = face.sharedMesh.GetBlendShapeIndex("Blink");
            reliefIndex = face.sharedMesh.GetBlendShapeIndex("Relief");

            foreach (Transform bone in GetComponentsInChildren<Transform>(true))
            {
                if (!headBone && bone.name == "Head") headBone = bone;
                else if (!chestBone && bone.name == "Chest") chestBone = bone;
                else if (!tailBone && bone.name == "Tail") tailBone = bone;
            }

            if (journey.character) lastRootYaw = journey.character.eulerAngles.y;
            enabled = (blinkIndex >= 0 && reliefIndex >= 0) || headBone != null || chestBone != null || tailBone != null;
        }

        private void LateUpdate()
        {
            if (!journey || !face) return;
            if (journey.Terminal)
            {
                if (blinkIndex >= 0) face.SetBlendShapeWeight(blinkIndex, 100f);
                if (reliefIndex >= 0) face.SetBlendShapeWeight(reliefIndex, 0f);
                return;
            }
            if (journey.pause && journey.pause.activeSelf) return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            // 1. Natural blinking with gentle downward-gaze lid droop while inspecting an item.
            if (blinkIndex >= 0 && reliefIndex >= 0)
            {
                float targetBaseLid = journey.Inspecting ? 18f
                    : (journey.ConfusionLevel >= 1 && !journey.Settled) ? 14f : 0f;
                fatigueBlink = Mathf.MoveTowards(fatigueBlink, targetBaseLid, dt * 28f);

                blinkClock = Mathf.Repeat(blinkClock + dt, 4.3f);
                float blink = Mathf.Clamp01(1f - Mathf.Abs(blinkClock - 3.8f) / 0.09f);
                float blinkWeight = Mathf.Max(fatigueBlink, Mathf.SmoothStep(0f, 100f, blink));
                face.SetBlendShapeWeight(blinkIndex, blinkWeight);

                float targetRelief = journey.Settled ? 28f : (journey.Inspecting && journey.Replied ? 22f : 0f);
                relief = Mathf.MoveTowards(relief, targetRelief, 42f * dt);
                face.SetBlendShapeWeight(reliefIndex, relief);
            }

            // 2. Subtle chest breathing (slightly quicker when tense/confused).
            float breathRate = journey.ConfusionLevel >= 1 ? 2.65f : 1.75f;
            breathClock += dt * breathRate;
            if (chestBone && !journey.ReducedMotion)
            {
                float breathAmp = Mathf.Lerp(1.15f, 0.45f, journey.WalkBlend);
                float breathPitch = Mathf.Sin(breathClock) * breathAmp;
                chestBone.localRotation *= Quaternion.Euler(breathPitch, 0f, 0f);
            }

            // 3. Head look-at: during Inspect, look directly down at the held phone/ticket/cup;
            // during Ride, glance naturally at nearby props, clock, or watcher.
            if (headBone)
            {
                float targetYaw = 0f;
                float targetPitch = 0f;
                if (journey.Inspecting && journey.HeldPropTransform)
                {
                    Vector3 toItem = journey.HeldPropTransform.position - (headBone.position + Vector3.up * 0.08f);
                    if (toItem.sqrMagnitude > 0.005f)
                    {
                        Vector3 localDir = transform.InverseTransformDirection(toItem.normalized);
                        targetYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.15f, localDir.z)) * Mathf.Rad2Deg * 0.72f, -24f, 24f);
                        targetPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.9f, 0.9f)) * Mathf.Rad2Deg * 0.65f, 6f, 26f);
                    }
                    else
                    {
                        targetPitch = 16f;
                    }
                }
                else if (journey.IsRiding && !journey.ReducedMotion)
                {
                    Vector3? interest = FindInterestPoint();
                    if (interest.HasValue)
                    {
                        Vector3 toTarget = interest.Value - headBone.position;
                        if (toTarget.sqrMagnitude > 0.04f)
                        {
                            Vector3 localDir = transform.InverseTransformDirection(toTarget.normalized);
                            if (localDir.z > 0.15f)
                            {
                                targetYaw = Mathf.Clamp(Mathf.Atan2(localDir.x, localDir.z) * Mathf.Rad2Deg * 0.48f, -18f, 18f);
                                targetPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(localDir.y, -0.8f, 0.8f)) * Mathf.Rad2Deg * 0.45f, -10f, 10f);
                            }
                        }
                    }
                }
                float speed = journey.Inspecting ? 7.5f : 4.2f;
                lookYaw = Mathf.Lerp(lookYaw, targetYaw, dt * speed);
                lookPitch = Mathf.Lerp(lookPitch, targetPitch, dt * speed);
                headBone.localRotation *= Quaternion.Euler(lookPitch, lookYaw, 0f);
            }

            // 4. Gentle ponytail secondary motion synced to walking stride and turning inertia.
            if (tailBone && !journey.ReducedMotion && journey.character)
            {
                float currentYaw = journey.character.eulerAngles.y;
                float yawVel = Mathf.DeltaAngle(lastRootYaw, currentYaw) / Mathf.Max(dt, 0.005f);
                lastRootYaw = currentYaw;

                float strideSway = Mathf.Sin(Time.unscaledTime * 7.2f) * (1.4f + 5.2f * journey.WalkBlend);
                float turnLag = Mathf.Clamp(-yawVel * 0.045f, -11f, 11f);
                tailSway = Mathf.Lerp(tailSway, strideSway + turnLag, dt * 7.5f);
                tailBone.localRotation *= Quaternion.Euler(0f, 0f, tailSway);
            }
        }

        private Vector3? FindInterestPoint()
        {
            if (journey.watcher && journey.watcher.gameObject.activeInHierarchy)
                return journey.watcher.position + Vector3.up * 1.55f;

            GameObject nearest = journey.CurrentNearestObject;
            if (nearest)
            {
                float dist = Vector3.Distance(nearest.transform.position, journey.motor.transform.position);
                if (dist < 2.6f) return nearest.transform.position + Vector3.up * 0.08f;
            }

            if (journey.motor && journey.motor.transform.position.z > 2.2f && journey.clockText)
                return journey.clockText.transform.position;

            return null;
        }
    }
}
