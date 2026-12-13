using UnityEngine;
using UnityEngine.UI;

namespace LastTrainGame
{
    /// <summary>
    /// Brings the night train carriage and exterior to life:
    /// - Rail-clamped hand straps with anomaly counter-sway
    /// - Real 3D passing night city (catenary poles, mid-ground buildings, far skyscrapers)
    /// - Cyberpunk spatial fragmentation glitch (detached RGB-accented 3D slices + chromatic clock/sign split)
    /// - Passing city streetlight sweep, floating dust motes, composure vignette, and diegetic OLED phone screen
    /// </summary>
    public sealed class TrainAtmosphere : MonoBehaviour
    {
        public LastTrain journey;
        public Transform[] handStraps;
        public Transform[] cityNearProps;
        public Transform[] cityMidBuildings;
        public Transform[] cityFarTowers;
        public Transform[] glitchSlices;
        public Text clockGhostCyan, clockGhostMagenta;
        public Text signGhostCyan, signGhostMagenta;
        public Light citySweepLight;
        public ParticleSystem dustParticles;
        public CanvasGroup vignetteGroup;
        public RawImage vignetteImage;

        private float[] strapPhase;
        private float[] strapAnomalyBias;
        private Vector3[] glitchRestPos;
        private Quaternion[] glitchRestRot;
        private Vector3[] glitchRestScale;
        private Vector3[] cityMidRestX;
        private Vector3 clockRestPos, signRestPos;

        private float sweepCycle;
        private float swayClock;
        private Texture2D vignetteTex;
        private Texture2D phoneUnreadTex;
        private Texture2D phoneRepliedTex;
        private bool lastPhoneReplied;
        private bool phoneTexApplied;

        private const float CityHalfSpan = 28f;

        private void Awake()
        {
            if (handStraps != null && handStraps.Length > 0)
            {
                strapPhase = new float[handStraps.Length];
                strapAnomalyBias = new float[handStraps.Length];
                for (int i = 0; i < handStraps.Length; i++)
                {
                    strapPhase[i] = i * 0.52f;
                    strapAnomalyBias[i] = (i == 2 || i == 6 || i == 11) ? (i % 2 == 0 ? 1f : -1f) : 0f;
                }
            }

            if (glitchSlices != null && glitchSlices.Length > 0)
            {
                glitchRestPos = new Vector3[glitchSlices.Length];
                glitchRestRot = new Quaternion[glitchSlices.Length];
                glitchRestScale = new Vector3[glitchSlices.Length];
                for (int i = 0; i < glitchSlices.Length; i++)
                {
                    if (!glitchSlices[i]) continue;
                    glitchRestPos[i] = glitchSlices[i].localPosition;
                    glitchRestRot[i] = glitchSlices[i].localRotation;
                    glitchRestScale[i] = glitchSlices[i].localScale;
                    glitchSlices[i].gameObject.SetActive(false);
                }
            }

            if (cityMidBuildings != null && cityMidBuildings.Length > 0)
            {
                cityMidRestX = new Vector3[cityMidBuildings.Length];
                for (int i = 0; i < cityMidBuildings.Length; i++)
                    if (cityMidBuildings[i]) cityMidRestX[i] = cityMidBuildings[i].localPosition;
            }

            if (clockGhostCyan)
            {
                clockRestPos = clockGhostCyan.transform.parent.localPosition;
                clockGhostCyan.gameObject.SetActive(false);
            }
            if (clockGhostMagenta) clockGhostMagenta.gameObject.SetActive(false);
            if (signGhostCyan)
            {
                signRestPos = signGhostCyan.transform.parent.localPosition;
                signGhostCyan.gameObject.SetActive(false);
            }
            if (signGhostMagenta) signGhostMagenta.gameObject.SetActive(false);

            if (vignetteImage && !vignetteImage.texture)
            {
                vignetteTex = BuildVignetteTexture(256);
                vignetteImage.texture = vignetteTex;
                vignetteImage.color = new Color(0.02f, 0.03f, 0.07f, 1f);
            }

            phoneUnreadTex = BuildPhoneScreenTexture(false);
            phoneRepliedTex = BuildPhoneScreenTexture(true);
        }

        private void OnDestroy()
        {
            if (vignetteTex) Destroy(vignetteTex);
            if (phoneUnreadTex) Destroy(phoneUnreadTex);
            if (phoneRepliedTex) Destroy(phoneRepliedTex);
        }

        private void Update()
        {
            if (!journey) return;
            if (journey.IsPaused)
            {
                if (dustParticles && dustParticles.isPlaying) dustParticles.Pause();
                return;
            }
            if (dustParticles && dustParticles.isPaused && !journey.Terminal) dustParticles.Play();

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float speed = Mathf.Abs(journey.TravelSpeed);
            bool reduced = journey.ReducedMotion;
            bool terminal = journey.Terminal;

            float anomalyRaw = 0f;
            if (journey.IsRiding && !terminal)
            {
                if (journey.IsAnomalyActive)
                    anomalyRaw = Mathf.Clamp01((1f - journey.SettleBlend) * (0.45f + 0.55f * Mathf.Clamp01(journey.Wear + 0.25f)));
                else if (journey.LoopCount >= 3)
                    anomalyRaw = Mathf.Clamp01((journey.LoopCount - 2) * 0.28f);
            }

            UpdateHandStraps(dt, speed, reduced, terminal, anomalyRaw);
            Update3DCity(dt, reduced, terminal, anomalyRaw);
            UpdateCyberpunkGlitch(dt, reduced, anomalyRaw);
            UpdateCityLightSweep(dt, speed, reduced, terminal);
            UpdateVignette(dt, terminal);
            UpdateDiegeticPhoneScreen();
        }

        private void UpdateHandStraps(float dt, float speed, bool reduced, bool terminal, float anomaly)
        {
            if (handStraps == null || handStraps.Length == 0) return;

            swayClock += dt * (0.9f + speed * 1.15f);
            float motionScale = reduced ? 0.16f : 1f;
            float railBump = Mathf.Sin(swayClock * 2.1f) * 0.35f + Mathf.Sin(swayClock * 5.2f) * 0.15f;
            float baseAmp = terminal ? 0.2f : Mathf.Lerp(0.5f, 3.8f, Mathf.Clamp01(speed)) * motionScale;

            for (int i = 0; i < handStraps.Length; i++)
            {
                Transform strap = handStraps[i];
                if (!strap) continue;

                float phase = strapPhase[i];
                float roll = (Mathf.Sin(swayClock * 1.35f + phase * 0.35f) + railBump) * baseAmp;
                float pitch = Mathf.Cos(swayClock * 0.92f + phase * 0.25f) * baseAmp * 0.5f;

                if (anomaly > 0.04f && Mathf.Abs(strapAnomalyBias[i]) > 0.1f)
                {
                    float steppedTime = reduced ? Time.unscaledTime : Mathf.Floor(Time.unscaledTime * 7f) / 7f;
                    float eerie = Mathf.Sin(steppedTime * 3.1f + phase) * 10.5f * strapAnomalyBias[i] * motionScale;
                    roll = Mathf.Lerp(roll, eerie, anomaly);
                    pitch = Mathf.Lerp(pitch, Mathf.Cos(steppedTime * 2.1f + phase) * 5.0f * motionScale, anomaly);
                }

                Quaternion target = Quaternion.Euler(pitch, 0f, roll);
                strap.localRotation = Quaternion.Slerp(strap.localRotation, target, dt * 7f);
            }
        }

        private void Update3DCity(float dt, bool reduced, bool terminal, float anomaly)
        {
            float travel = terminal ? 0f : journey.TravelSpeed * (reduced ? 0.22f : 1f);
            float nearDelta = -travel * 13.5f * dt;
            float midDelta = -travel * 7.2f * dt;
            float farDelta = -travel * 3.1f * dt;

            ScrollLayer(cityNearProps, nearDelta, CityHalfSpan, 0f, false);
            ScrollLayer(cityMidBuildings, midDelta, CityHalfSpan, anomaly, !reduced);
            ScrollLayer(cityFarTowers, farDelta, CityHalfSpan + 6f, anomaly * 0.5f, !reduced);
        }

        private void ScrollLayer(Transform[] items, float deltaZ, float halfSpan, float glitchAmount, bool allowJitter)
        {
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                Transform item = items[i];
                if (!item) continue;
                Vector3 p = item.localPosition;
                p.z += deltaZ;
                if (p.z < -halfSpan) p.z += halfSpan * 2f;
                else if (p.z > halfSpan) p.z -= halfSpan * 2f;
                item.localPosition = new Vector3(p.x, 0f, p.z);
            }
        }

        private void UpdateCyberpunkGlitch(float dt, bool reduced, float anomaly)
        {
            // Rolled back glitch jitter & chromatic splitting for visual comfort.
            if (glitchSlices != null)
            {
                for (int i = 0; i < glitchSlices.Length; i++)
                    if (glitchSlices[i] && glitchSlices[i].gameObject.activeSelf)
                        glitchSlices[i].gameObject.SetActive(false);
            }
            if (clockGhostCyan && clockGhostCyan.gameObject.activeSelf) clockGhostCyan.gameObject.SetActive(false);
            if (clockGhostMagenta && clockGhostMagenta.gameObject.activeSelf) clockGhostMagenta.gameObject.SetActive(false);
            if (signGhostCyan && signGhostCyan.gameObject.activeSelf) signGhostCyan.gameObject.SetActive(false);
            if (signGhostMagenta && signGhostMagenta.gameObject.activeSelf) signGhostMagenta.gameObject.SetActive(false);
        }

        private void UpdateChromaticGhost(Text source, Text cyan, Text magenta, Vector3 restPos, float anomaly, bool reduced)
        {
            if (!source || !cyan || !magenta) return;
            bool show = anomaly > 0.08f;
            if (cyan.gameObject.activeSelf != show) cyan.gameObject.SetActive(show);
            if (magenta.gameObject.activeSelf != show) magenta.gameObject.SetActive(show);
            if (!show) return;

            cyan.text = source.text;
            magenta.text = source.text;
            float quant = reduced ? Mathf.Sin(Time.unscaledTime * 2f) * 0.5f : (PseudoNoise(Mathf.Floor(Time.unscaledTime * 11f), 4.2f) - 0.5f) * 2f;
            float splitX = (0.018f + Mathf.Abs(quant) * 0.032f) * anomaly * (reduced ? 0.45f : 1f);
            float splitY = quant * 0.008f * anomaly * (reduced ? 0.3f : 1f);

            cyan.transform.parent.localPosition = restPos + new Vector3(-splitX, splitY, -0.003f);
            magenta.transform.parent.localPosition = restPos + new Vector3(splitX, -splitY, -0.004f);
        }

        private static float PseudoNoise(float t, float seed)
        {
            float v = Mathf.Sin(t * 12.9898f + seed * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private void UpdateCityLightSweep(float dt, float speed, bool reduced, bool terminal)
        {
            if (!citySweepLight) return;
            if (reduced || terminal || speed < 0.05f || !journey.IsRiding)
            {
                citySweepLight.intensity = Mathf.MoveTowards(citySweepLight.intensity, 0f, dt * 1.8f);
                return;
            }

            float dir = journey.TravelSpeed >= 0f ? 1f : -1f;
            sweepCycle = Mathf.Repeat(sweepCycle + dt * (0.20f + speed * 0.14f), 1f);
            float z = Mathf.Lerp(9.5f * dir, -9.5f * dir, sweepCycle);
            float side = ((int)(Time.unscaledTime * 0.12f) % 2 == 0) ? 1.85f : -1.85f;
            citySweepLight.transform.localPosition = new Vector3(side, 1.55f, z);

            float envelope = Mathf.Sin(sweepCycle * Mathf.PI);
            float targetIntensity = envelope * envelope * 0.72f * Mathf.Clamp01(speed);
            citySweepLight.intensity = Mathf.MoveTowards(citySweepLight.intensity, targetIntensity, dt * 2.5f);
        }

        private void UpdateVignette(float dt, bool terminal)
        {
            if (!vignetteGroup) return;
            float target = 0.22f;
            if (terminal) target = 0.34f;
            else if (journey.Inspecting) target = 0.30f;
            else if (journey.IsRiding)
            {
                float tension = journey.ConfusionLevel * 0.075f + journey.Wear * 0.18f;
                if (journey.IsAnomalyActive) tension += (1f - journey.SettleBlend) * 0.06f;
                target = Mathf.Clamp(0.22f + tension, 0.20f, 0.52f);
            }
            else target = 0.14f;

            vignetteGroup.alpha = Mathf.MoveTowards(vignetteGroup.alpha, target, dt * 0.9f);
        }

        private void UpdateDiegeticPhoneScreen()
        {
            if (!journey.seatPhoneScreen) return;
            bool shouldShowChat = journey.Inspecting || journey.Terminal || (journey.BeatIndex == 6 && journey.seatPhoneScreen.enabled);
            if (!shouldShowChat)
            {
                if (phoneTexApplied)
                {
                    Material mat = journey.seatPhoneScreen.material;
                    if (mat && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", null);
                    if (mat && mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", null);
                    phoneTexApplied = false;
                }
                return;
            }

            if (!phoneTexApplied || lastPhoneReplied != journey.Replied)
            {
                Texture2D tex = journey.Replied ? phoneRepliedTex : phoneUnreadTex;
                Material mat = journey.seatPhoneScreen.material;
                if (mat)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                }
                lastPhoneReplied = journey.Replied;
                phoneTexApplied = true;
            }
        }

        private static Texture2D BuildVignetteTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float ny = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float dist = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 1.05f);
                    float edge = Mathf.SmoothStep(0.58f, 1.28f, dist);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, edge);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildPhoneScreenTexture(bool replied)
        {
            const int w = 128;
            const int h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color bg = new(0.08f, 0.10f, 0.16f, 1f);
            Color header = new(0.13f, 0.16f, 0.25f, 1f);
            Color lilac = new(0.82f, 0.75f, 0.91f, 1f);
            Color incomingBubble = new(0.20f, 0.25f, 0.37f, 1f);
            Color outgoingBubble = new(0.87f, 0.81f, 0.66f, 1f);
            Color textLight = new(0.88f, 0.90f, 0.96f, 1f);
            Color textDark = new(0.12f, 0.14f, 0.20f, 1f);
            Color lowBattery = new(0.88f, 0.32f, 0.34f, 1f);
            Color inputBar = new(0.14f, 0.17f, 0.24f, 1f);

            var pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            void Fill(int x0, int y0, int bw, int bh, Color c)
            {
                int x1 = Mathf.Clamp(x0 + bw, 0, w);
                int y1 = Mathf.Clamp(y0 + bh, 0, h);
                for (int y = Mathf.Clamp(y0, 0, h); y < y1; y++)
                    for (int x = Mathf.Clamp(x0, 0, w); x < x1; x++)
                        pixels[y * w + x] = c;
            }

            Fill(0, 210, w, 46, header);
            Fill(12, 240, 28, 6, textLight);
            Fill(96, 240, 18, 7, lowBattery);
            Fill(14, 220, 14, 14, lilac);
            Fill(34, 224, 34, 6, textLight);

            Fill(12, 134, 92, 56, incomingBubble);
            Fill(20, 174, 68, 5, textLight);
            Fill(20, 162, 74, 5, textLight);
            Fill(20, 150, 52, 5, lilac);

            if (replied)
            {
                Fill(28, 74, 88, 42, outgoingBubble);
                Fill(38, 102, 62, 5, textDark);
                Fill(38, 90, 44, 5, textDark);
            }

            Fill(10, 16, 108, 22, inputBar);
            Fill(18, 25, 58, 4, new Color(0.45f, 0.50f, 0.62f, 1f));
            Fill(94, 20, 18, 14, replied ? outgoingBubble : lilac);

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
