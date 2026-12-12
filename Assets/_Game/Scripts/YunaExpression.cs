using UnityEngine;

namespace LastTrainGame
{
    public sealed class YunaExpression : MonoBehaviour
    {
        [SerializeField] private LastTrain journey;
        [SerializeField] private SkinnedMeshRenderer face;
        private int blinkIndex;
        private int reliefIndex;
        private float blinkClock;
        private float relief;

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
            enabled = blinkIndex >= 0 && reliefIndex >= 0;
        }

        private void LateUpdate()
        {
            if (journey.pause.activeSelf) return;
            blinkClock = Mathf.Repeat(blinkClock + Time.deltaTime, 4.3f);
            float blink = Mathf.Clamp01(1f - Mathf.Abs(blinkClock - 3.8f) / .09f);
            face.SetBlendShapeWeight(blinkIndex, Mathf.SmoothStep(0f, 100f, blink));
            float target = journey.ending.activeSelf ? 68f : 0f;
            relief = Mathf.MoveTowards(relief, target, 100f * Time.deltaTime);
            face.SetBlendShapeWeight(reliefIndex, relief);
        }
    }
}
