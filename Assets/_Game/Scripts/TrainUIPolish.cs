using UnityEngine;
using UnityEngine.UI;

namespace LastTrainGame
{
    /// <summary>
    /// Adds subtle, refined UI motion (gentle slide-in / fade on contextual prompts, whisper bar,
    /// and inspection card), diegetic smartphone status bar, and an unobtrusive carriage indicator.
    /// Keeps all underlying GameObject active states 100% compatible with automated Play Mode QA.
    /// </summary>
    public sealed class TrainUIPolish : MonoBehaviour
    {
        public LastTrain journey;
        public RectTransform promptRect;
        public CanvasGroup promptGroup;
        public RectTransform whisperRect;
        public RectTransform inspectCardRect;
        public CanvasGroup inspectCardGroup;
        public GameObject phoneStatusStrip;
        public Text phoneStatusText;
        public CanvasGroup hudCarGroup;
        public Text hudCarText;

        private Vector2 promptRestPos;
        private Vector2 whisperRestPos;
        private Vector2 inspectRestPos;
        private bool wasPromptActive;
        private bool wasInspectActive;
        private float promptAnim;
        private float inspectAnim;
        private bool captured;

        private void Awake() => CaptureRest();

        private void CaptureRest()
        {
            if (captured) return;
            if (promptRect) promptRestPos = promptRect.anchoredPosition;
            if (whisperRect) whisperRestPos = whisperRect.anchoredPosition;
            if (inspectCardRect) inspectRestPos = inspectCardRect.anchoredPosition;
            captured = true;
        }

        private void Update()
        {
            if (!journey) return;
            CaptureRest();
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bool reduced = journey.ReducedMotion;

            // 1. Contextual prompt plate gentle rise + fade on activation
            if (journey.promptPlate && promptRect && promptGroup)
            {
                bool active = journey.promptPlate.activeSelf;
                if (active && !wasPromptActive) promptAnim = reduced ? 1f : 0f;
                wasPromptActive = active;
                if (active)
                {
                    promptAnim = Mathf.MoveTowards(promptAnim, 1f, dt * 6.5f);
                    float ease = Mathf.SmoothStep(0f, 1f, promptAnim);
                    promptGroup.alpha = ease;
                    promptRect.anchoredPosition = promptRestPos + new Vector2(0f, (1f - ease) * -10f);
                }
            }

            // 2. Whisper bar gentle float-in synced with its CanvasGroup alpha
            if (whisperRect && journey.whisperGroup)
            {
                float a = journey.whisperGroup.alpha;
                float lift = reduced ? 0f : (1f - Mathf.Clamp01(a)) * -8f;
                whisperRect.anchoredPosition = whisperRestPos + new Vector2(0f, lift);
            }

            // 3. Inspection card clean slide-in from right + diegetic phone status bar
            if (journey.inspection && inspectCardRect && inspectCardGroup)
            {
                bool active = journey.inspection.activeSelf;
                if (active && !wasInspectActive) inspectAnim = reduced ? 1f : 0f;
                wasInspectActive = active;
                if (active)
                {
                    inspectAnim = Mathf.MoveTowards(inspectAnim, 1f, dt * 5.2f);
                    float ease = Mathf.SmoothStep(0f, 1f, inspectAnim);
                    inspectCardGroup.alpha = ease;
                    inspectCardRect.anchoredPosition = inspectRestPos + new Vector2((1f - ease) * 26f, 0f);

                    bool isPhone = journey.IsExaminingPhone;
                    if (phoneStatusStrip && phoneStatusStrip.activeSelf != isPhone)
                        phoneStatusStrip.SetActive(isPhone);
                    if (isPhone && phoneStatusText)
                    {
                        string clock = journey.clockText ? journey.clockText.text : "23:54";
                        bool id = journey.LanguageIndex == 1;
                        string status = journey.Replied
                            ? (id ? "Terkirim" : "Delivered")
                            : (id ? "Tidak ada layanan" : "No service");
                        phoneStatusText.text = $"{clock}   ·   {status}   ·   4%";
                    }
                }
            }

            // 4. Unobtrusive top-left carriage indicator during Ride
            if (hudCarGroup && hudCarText)
            {
                float targetAlpha = journey.IsRiding ? 0.56f : 0f;
                hudCarGroup.alpha = Mathf.MoveTowards(hudCarGroup.alpha, targetAlpha, dt * 3f);
                if (journey.IsRiding && journey.Beats != null && journey.Beats.Length > 0)
                {
                    int idx = Mathf.Clamp(journey.BeatIndex, 0, journey.Beats.Length - 1);
                    string car = journey.LoopCount >= 3 ? "00" : journey.Beats[idx].carLabel;
                    string clock = journey.clockText ? journey.clockText.text : journey.Beats[idx].clockStart;
                    string prefix = journey.LanguageIndex == 1 ? "GERBONG" : "CAR";
                    hudCarText.text = $"{prefix} {car}   /   {clock}";
                }
            }

            // 5. Keep Main Menu ending tracker understated on a fresh 0/3 save
            if (journey.menuTrackerLabel)
            {
                Color c = journey.menuTrackerLabel.color;
                float targetA = journey.menuTrackerLabel.text.Contains("0/3") ? 0.52f : 0.96f;
                if (!Mathf.Approximately(c.a, targetA))
                {
                    c.a = targetA;
                    journey.menuTrackerLabel.color = c;
                }
            }
        }
    }
}
