using UnityEngine;

namespace LastTrainGame
{
    /// <summary>
    /// Drives unsettling, restrained eye-tracking and subtle additive head-tracking on the Shinigami
    /// layered cleanly on top of the Tripo-rigged Animator clips (`Shinigami_Freaky` / `Shinigami_Loom`).
    /// </summary>
    public sealed class ShinigamiGaze : MonoBehaviour
    {
        public Transform headBone;
        public Transform leftEye;
        public Transform rightEye;
        public SkinnedMeshRenderer bodyRenderer;
        public Animator animator;
        public Transform playerTarget;
        public Camera fallbackCamera;

        [Header("Tracking Limits")]
        [SerializeField] private float maxHeadYaw = 24f;
        [SerializeField] private float maxHeadPitch = 14f;
        [SerializeField] private float headTrackSpeed = 3.6f;
        [SerializeField] private float eyeTrackSpeed = 10f;
        [SerializeField] private float maxEyeOffset = 0.010f;
        [SerializeField] private float maxEyeYaw = 22f;
        [SerializeField] private float maxEyePitch = 16f;
        [SerializeField] private bool pupilsUsePositionShift = true;
        [SerializeField] private bool invertForwardAxis;

        private Quaternion headRestLocal;
        private Quaternion leftEyeRestRot;
        private Quaternion rightEyeRestRot;
        private Vector3 leftEyeRestPos;
        private Vector3 rightEyeRestPos;
        private bool initialized;
        private int stareBlendIndex = -1;
        private int grinBlendIndex = -1;
        private float expressionWeight;
        private float currentHeadYaw;
        private float currentHeadPitch;

        public void Bind(Transform head, Transform left, Transform right, SkinnedMeshRenderer renderer,
            Animator anim, Transform player, Camera cam, bool usePositionShift, bool invertForward)
        {
            headBone = head;
            leftEye = left;
            rightEye = right;
            bodyRenderer = renderer;
            animator = anim;
            playerTarget = player;
            fallbackCamera = cam;
            pupilsUsePositionShift = usePositionShift;
            invertForwardAxis = invertForward;
            CaptureRestPose();
        }

        public void SetLoom(bool loom)
        {
            if (animator && animator.isActiveAndEnabled && animator.runtimeAnimatorController)
                animator.SetBool("Loom", loom);
        }

        private void OnEnable()
        {
            if (!initialized) CaptureRestPose();
            currentHeadYaw = 0f;
            currentHeadPitch = 0f;
        }

        private void CaptureRestPose()
        {
            if (headBone) headRestLocal = headBone.localRotation;
            if (leftEye)
            {
                leftEyeRestRot = leftEye.localRotation;
                leftEyeRestPos = leftEye.localPosition;
            }
            if (rightEye)
            {
                rightEyeRestRot = rightEye.localRotation;
                rightEyeRestPos = rightEye.localPosition;
            }
            if (bodyRenderer && bodyRenderer.sharedMesh)
            {
                stareBlendIndex = bodyRenderer.sharedMesh.GetBlendShapeIndex("Stare");
                grinBlendIndex = bodyRenderer.sharedMesh.GetBlendShapeIndex("Grin");
            }
            initialized = true;
        }

        public Vector3 GetTargetWorldPoint()
        {
            if (fallbackCamera && fallbackCamera.isActiveAndEnabled)
            {
                if (playerTarget && playerTarget.gameObject.activeInHierarchy)
                {
                    Vector3 yunaEye = playerTarget.position + Vector3.up * 1.52f;
                    float camDist = Vector3.Distance(fallbackCamera.transform.position, transform.position);
                    return camDist < 2.2f
                        ? Vector3.Lerp(yunaEye, fallbackCamera.transform.position, 0.65f)
                        : Vector3.Lerp(yunaEye, fallbackCamera.transform.position, 0.25f);
                }
                return fallbackCamera.transform.position;
            }
            return playerTarget ? playerTarget.position + Vector3.up * 1.52f : transform.position + transform.forward * 3f;
        }

        private void LateUpdate()
        {
            if (!initialized) CaptureRestPose();
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Vector3 targetWorld = GetTargetWorldPoint();

            Transform basis = transform;
            Vector3 origin = headBone ? headBone.position : transform.position + Vector3.up * 1.55f;
            Vector3 toTargetWorld = targetWorld - origin;
            float dist = toTargetWorld.magnitude;
            if (dist < 0.001f) return;

            Vector3 localDir = basis.InverseTransformDirection(toTargetWorld.normalized);
            // Watcher visual is rotated 180 deg so its front faces -Z in watcher root space.
            if (invertForwardAxis) localDir = new Vector3(-localDir.x, localDir.y, -localDir.z);

            float rawYaw = Mathf.Atan2(localDir.x, Mathf.Max(0.15f, localDir.z)) * Mathf.Rad2Deg;
            float rawPitch = -Mathf.Asin(Mathf.Clamp(localDir.y, -0.95f, 0.95f)) * Mathf.Rad2Deg;

            float headYaw = Mathf.Clamp(rawYaw, -maxHeadYaw, maxHeadYaw);
            float headPitch = Mathf.Clamp(rawPitch, -maxHeadPitch, maxHeadPitch);

            currentHeadYaw = Mathf.Lerp(currentHeadYaw, headYaw, dt * headTrackSpeed);
            currentHeadPitch = Mathf.Lerp(currentHeadPitch, headPitch, dt * headTrackSpeed);

            if (headBone)
            {
                bool animated = animator && animator.isActiveAndEnabled && animator.runtimeAnimatorController;
                Quaternion baseRot = animated ? headBone.localRotation : headRestLocal;
                headBone.localRotation = baseRot * Quaternion.Euler(currentHeadPitch * 0.65f, currentHeadYaw * 0.65f, 0f);
            }

            float eyeYaw = Mathf.Clamp(rawYaw * 0.85f, -maxEyeYaw, maxEyeYaw);
            float eyePitch = Mathf.Clamp(rawPitch * 0.85f, -maxEyePitch, maxEyePitch);

            UpdateEye(leftEye, leftEyeRestPos, leftEyeRestRot, eyeYaw, eyePitch, dt);
            UpdateEye(rightEye, rightEyeRestPos, rightEyeRestRot, eyeYaw, eyePitch, dt);

            float proximity = Mathf.InverseLerp(7.5f, 1.4f, dist);
            float targetExpr = Mathf.Clamp01(proximity) * 100f;
            expressionWeight = Mathf.MoveTowards(expressionWeight, targetExpr, dt * 75f);
            if (bodyRenderer)
            {
                if (stareBlendIndex >= 0) bodyRenderer.SetBlendShapeWeight(stareBlendIndex, expressionWeight);
                if (grinBlendIndex >= 0) bodyRenderer.SetBlendShapeWeight(grinBlendIndex, expressionWeight * 0.72f);
            }
        }

        private void UpdateEye(Transform eye, Vector3 restPos, Quaternion restRot, float yawDeg, float pitchDeg, float dt)
        {
            if (!eye) return;
            if (pupilsUsePositionShift)
            {
                float xNorm = Mathf.Clamp(yawDeg / Mathf.Max(1f, maxEyeYaw), -1f, 1f);
                float yNorm = Mathf.Clamp(-pitchDeg / Mathf.Max(1f, maxEyePitch), -1f, 1f);
                // Convert desired world-right/up shift into the eye's parent bone local space so bone roll never scrambles gaze direction.
                Transform parent = eye.parent;
                Vector3 worldDelta = transform.right * (xNorm * maxEyeOffset * (invertForwardAxis ? -1f : 1f))
                    + transform.up * (yNorm * maxEyeOffset * 0.75f);
                Vector3 localDelta = parent ? parent.InverseTransformVector(worldDelta) : worldDelta;
                eye.localPosition = Vector3.Lerp(eye.localPosition, restPos + localDelta, dt * eyeTrackSpeed);
            }
            else
            {
                Quaternion desiredRot = restRot * Quaternion.Euler(pitchDeg, yawDeg, 0f);
                eye.localRotation = Quaternion.Slerp(eye.localRotation, desiredRot, dt * eyeTrackSpeed);
            }
        }
    }
}
