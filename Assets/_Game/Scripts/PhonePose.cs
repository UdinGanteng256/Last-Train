using UnityEngine;

namespace LastTrainGame
{
    // Follow the animated palm while keeping the screen angled toward Yuna.
    public sealed class PhonePose : MonoBehaviour
    {
        public Transform owner;

        private void LateUpdate()
        {
            if (!owner) return;
            Vector3 towardFace = owner.TransformPoint(0, 1.55f, 0) - transform.position;
            if (towardFace.sqrMagnitude < 0.0001f) return;
            Vector3 screenNormal = Vector3.RotateTowards(-owner.forward, towardFace.normalized, 0.38f, 0).normalized;
            Vector3 topAxis = Vector3.ProjectOnPlane(owner.up, screenNormal).normalized;
            if (topAxis.sqrMagnitude < 0.001f) topAxis = Vector3.up;
            transform.rotation = Quaternion.LookRotation(topAxis, screenNormal);
        }
    }
}
