using UnityEngine;

namespace LastTrainGame
{
    // Follow the animated palm while keeping the screen angled toward Yuna.
    public sealed class PhonePose : MonoBehaviour
    {
        public Transform owner;

        private void LateUpdate()
        {
            Vector3 towardFace = owner.TransformPoint(0, 1.55f, 0) - transform.position;
            Vector3 normal = Vector3.RotateTowards(-owner.forward, towardFace.normalized, 0.38f, 0);
            transform.rotation = Quaternion.LookRotation(-normal, owner.up);
        }
    }
}
