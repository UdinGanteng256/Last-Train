using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LastTrainGame
{
    /// <summary>
    /// Selects the associated Selectable on pointer hover so mouse, keyboard, and gamepad
    /// share a single active-row highlight and menu triangle pointer.
    /// </summary>
    public sealed class TrainPointerHoverSelect : MonoBehaviour, IPointerEnterHandler
    {
        public Selectable target;
        public int settingsRowIndex = -1;
        public TrainSettingsController settingsController;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (settingsController && settingsRowIndex >= 0)
                settingsController.SetFocusedRow(settingsRowIndex);

            Selectable sel = target ? target : GetComponent<Selectable>();
            if (sel && sel.IsInteractable() && EventSystem.current)
                EventSystem.current.SetSelectedGameObject(sel.gameObject);
        }
    }

    /// <summary>
    /// Smoothly glides the crisp white triangle pointer next to the active item in vertical menus
    /// (Main Menu & Pause Menu) and highlights the focused label in pure white.
    /// </summary>
    public sealed class TrainMenuPointer : MonoBehaviour
    {
        public RectTransform pointer;
        public Button[] buttons;
        public Text[] labels;
        public float pointerXOffset = 104f;

        private static readonly Color ActiveColor = Color.white;
        private static readonly Color IdleColor = new(0.75f, 0.77f, 0.81f, 0.92f);

        private int currentIndex;
        private bool initialized;

        private void OnEnable()
        {
            initialized = false;
            currentIndex = 0;
        }

        private void Update()
        {
            if (buttons == null || buttons.Length == 0) return;

            GameObject selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] && selected == buttons[i].gameObject)
                {
                    currentIndex = i;
                    break;
                }
            }

            if (labels != null)
            {
                for (int i = 0; i < labels.Length; i++)
                {
                    if (!labels[i]) continue;
                    labels[i].color = i == currentIndex ? ActiveColor : IdleColor;
                }
            }

            if (pointer && currentIndex >= 0 && currentIndex < buttons.Length && buttons[currentIndex])
            {
                var btnRect = (RectTransform)buttons[currentIndex].transform;
                Vector2 targetPos = new(btnRect.anchoredPosition.x + pointerXOffset, btnRect.anchoredPosition.y);
                if (!initialized)
                {
                    pointer.anchoredPosition = targetPos;
                    initialized = true;
                }
                else
                {
                    float t = Mathf.Clamp01(Time.unscaledDeltaTime * 18f);
                    pointer.anchoredPosition = Vector2.Lerp(pointer.anchoredPosition, targetPos, t);
                }
            }
        }
    }

    /// <summary>
    /// Full Settings screen controller matching the clean dark minimalist two-column reference:
    /// MUSIC, AMBIENCE, SOUND EFFECTS sliders + LANGUAGE, FULLSCREEN, RESOLUTION, QUALITY,
    /// REDUCED MOTION cycle selectors + RESET TO DEFAULTS, APPLY, BACK actions.
    /// </summary>
    public sealed class TrainSettingsController : MonoBehaviour
    {
        public LastTrain journey;

        [Header("Audio Sliders")]
        public Slider musicSlider;
        public Slider ambienceSlider;
        public Slider sfxSlider;

        [Header("Cycle Selector Values")]
        public Text languageValue;
        public Text fullscreenValue;
        public Text resolutionValue;
        public Text qualityValue;
        public Text motionValue;

        [Header("Row Focus & Highlight")]
        public Image[] rowHighlights;
        public Text[] rowLabels;
        public Selectable[] rowFocusTargets;

        private const string PrefMusic = "LastTrain.Settings.Music";
        private const string PrefAmbience = "LastTrain.Settings.Ambience";
        private const string PrefSfx = "LastTrain.Settings.Sfx";
        private const string PrefLang = "LastTrain.Settings.Language";
        private const string PrefFullscreen = "LastTrain.Settings.Fullscreen";
        private const string PrefResW = "LastTrain.Settings.ResW";
        private const string PrefResH = "LastTrain.Settings.ResH";
        private const string PrefQuality = "LastTrain.Settings.Quality";
        private const string PrefMotion = "LastTrain.Settings.ReducedMotion";

        private static readonly string[] Languages = { "ENGLISH", "INDONESIA" };
        private static readonly Color RowHighlightColor = new(0.205f, 0.175f, 0.148f, 0.92f);
        private static readonly Color LabelActive = Color.white;
        private static readonly Color LabelIdle = new(0.80f, 0.78f, 0.75f, 0.90f);

        private readonly List<Vector2Int> resolutions = new();
        private string[] qualityNames = { "LOW", "MEDIUM", "HIGH", "ULTRA" };

        // Committed values (saved)
        private float savedMusic = 1f;
        private float savedAmbience = 1f;
        private float savedSfx = 1f;
        private int savedLanguage;
        private bool savedFullscreen = true;
        private int savedResolutionIndex;
        private int savedQualityIndex;
        private bool savedReducedMotion;

        // Pending (editable) values while Settings screen is open
        private float pendingMusic = 1f;
        private float pendingAmbience = 1f;
        private float pendingSfx = 1f;
        private int pendingLanguage;
        private bool pendingFullscreen = true;
        private int pendingResolutionIndex;
        private int pendingQualityIndex;
        private bool pendingReducedMotion;

        private int focusedRow = -1;
        private bool initialized;
        private bool suppressingSliderEvents;
        private float horizontalRepeatCooldown;

        public int LanguageIndex => savedLanguage;
        public bool IsIndonesian => savedLanguage == 1;

        private void Awake()
        {
            InitializeCatalogs();
            LoadSavedSettings();
        }

        private void InitializeCatalogs()
        {
            if (initialized) return;
            initialized = true;

            resolutions.Clear();
            var seen = new HashSet<long>();
            foreach (Resolution r in Screen.resolutions)
            {
                if (r.width < 800 || r.height < 600) continue;
                long key = ((long)r.width << 16) | (uint)r.height;
                if (seen.Add(key)) resolutions.Add(new Vector2Int(r.width, r.height));
            }
            if (resolutions.Count == 0)
            {
                resolutions.Add(new Vector2Int(1280, 720));
                resolutions.Add(new Vector2Int(1920, 1080));
                resolutions.Add(new Vector2Int(2560, 1440));
            }
            resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));

            if (QualitySettings.names != null && QualitySettings.names.Length > 0)
            {
                qualityNames = new string[QualitySettings.names.Length];
                for (int i = 0; i < qualityNames.Length; i++)
                    qualityNames[i] = QualitySettings.names[i].ToUpperInvariant();
            }

            if (musicSlider) musicSlider.onValueChanged.AddListener(OnMusicChanged);
            if (ambienceSlider) ambienceSlider.onValueChanged.AddListener(OnAmbienceChanged);
            if (sfxSlider) sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        public void LoadSavedSettings()
        {
            InitializeCatalogs();
            savedMusic = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusic, 1f));
            savedAmbience = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefAmbience, 1f));
            savedSfx = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfx, 1f));
            savedLanguage = Mathf.Clamp(PlayerPrefs.GetInt(PrefLang, 0), 0, Languages.Length - 1);
            savedFullscreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) != 0;

            int defW = PlayerPrefs.GetInt(PrefResW, Screen.width);
            int defH = PlayerPrefs.GetInt(PrefResH, Screen.height);
            savedResolutionIndex = FindClosestResolution(defW, defH);

            int defQ = QualitySettings.GetQualityLevel();
            savedQualityIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefQuality, defQ), 0, qualityNames.Length - 1);
            savedReducedMotion = PlayerPrefs.GetInt(PrefMotion, 0) != 0;

            CopySavedToPending();
            TrainCopy.IsIndonesian = savedLanguage == 1;
            ApplyAudioAndGameplayImmediate(savedMusic, savedAmbience, savedSfx, savedReducedMotion);
            RefreshVisuals();
        }

        public void OnSettingsOpened()
        {
            InitializeCatalogs();
            if (journey) savedReducedMotion = journey.ReducedMotion;
            CopySavedToPending();
            RefreshVisuals();
            SetFocusedRow(0);
            if (rowFocusTargets != null && rowFocusTargets.Length > 0 && rowFocusTargets[0])
                rowFocusTargets[0].Select();
        }

        private void Update()
        {
            if (!gameObject.activeInHierarchy) return;

            SyncFocusFromEventSystem();
            HandleSelectorHorizontalInput();
        }

        private void SyncFocusFromEventSystem()
        {
            GameObject sel = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if (!sel || rowFocusTargets == null) return;
            for (int i = 0; i < rowFocusTargets.Length; i++)
            {
                if (rowFocusTargets[i] && (sel == rowFocusTargets[i].gameObject || sel.transform.IsChildOf(rowFocusTargets[i].transform.parent)))
                {
                    if (focusedRow != i) SetFocusedRow(i);
                    break;
                }
            }
        }

        private void HandleSelectorHorizontalInput()
        {
            // Rows 3..7 are stepped cycle selectors (LANGUAGE, FULLSCREEN, RESOLUTION, QUALITY, MOTION).
            if (focusedRow < 3 || focusedRow > 7) return;

            if (horizontalRepeatCooldown > 0f)
            {
                horizontalRepeatCooldown -= Time.unscaledDeltaTime;
                return;
            }

            int dir = 0;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) dir = -1;
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) dir = 1;
            }
            Gamepad pad = Gamepad.current;
            if (dir == 0 && pad != null)
            {
                if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) dir = -1;
                else if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) dir = 1;
            }

            if (dir != 0)
            {
                horizontalRepeatCooldown = 0.16f;
                switch (focusedRow)
                {
                    case 3: CycleLanguage(dir); break;
                    case 4: CycleFullscreen(dir); break;
                    case 5: CycleResolution(dir); break;
                    case 6: CycleQuality(dir); break;
                    case 7: CycleMotion(dir); break;
                }
            }
        }

        public void SetFocusedRow(int index)
        {
            focusedRow = index;
            if (rowHighlights != null)
            {
                for (int i = 0; i < rowHighlights.Length; i++)
                {
                    if (!rowHighlights[i]) continue;
                    bool active = i == index;
                    rowHighlights[i].color = active ? RowHighlightColor : Color.clear;
                }
            }
            if (rowLabels != null)
            {
                for (int i = 0; i < rowLabels.Length; i++)
                {
                    if (!rowLabels[i]) continue;
                    rowLabels[i].color = i == index ? LabelActive : LabelIdle;
                }
            }
        }

        private void OnMusicChanged(float value)
        {
            if (suppressingSliderEvents) return;
            pendingMusic = Mathf.Clamp01(value);
            SetFocusedRow(0);
            ApplyAudioAndGameplayImmediate(pendingMusic, pendingAmbience, pendingSfx, pendingReducedMotion);
        }

        private void OnAmbienceChanged(float value)
        {
            if (suppressingSliderEvents) return;
            pendingAmbience = Mathf.Clamp01(value);
            SetFocusedRow(1);
            ApplyAudioAndGameplayImmediate(pendingMusic, pendingAmbience, pendingSfx, pendingReducedMotion);
        }

        private void OnSfxChanged(float value)
        {
            if (suppressingSliderEvents) return;
            pendingSfx = Mathf.Clamp01(value);
            SetFocusedRow(2);
            ApplyAudioAndGameplayImmediate(pendingMusic, pendingAmbience, pendingSfx, pendingReducedMotion);
        }

        public void StepLanguagePrev() => CycleLanguage(-1);
        public void StepLanguageNext() => CycleLanguage(1);
        public void StepFullscreenPrev() => CycleFullscreen(-1);
        public void StepFullscreenNext() => CycleFullscreen(1);
        public void StepResolutionPrev() => CycleResolution(-1);
        public void StepResolutionNext() => CycleResolution(1);
        public void StepQualityPrev() => CycleQuality(-1);
        public void StepQualityNext() => CycleQuality(1);
        public void StepMotionPrev() => CycleMotion(-1);
        public void StepMotionNext() => CycleMotion(1);

        private void CycleLanguage(int delta)
        {
            pendingLanguage = (pendingLanguage + delta + Languages.Length) % Languages.Length;
            SetFocusedRow(3);
            RefreshVisuals();
            PlayClick();
        }

        private void CycleFullscreen(int delta)
        {
            pendingFullscreen = !pendingFullscreen;
            SetFocusedRow(4);
            RefreshVisuals();
            PlayClick();
        }

        private void CycleResolution(int delta)
        {
            if (resolutions.Count == 0) return;
            pendingResolutionIndex = (pendingResolutionIndex + delta + resolutions.Count) % resolutions.Count;
            SetFocusedRow(5);
            RefreshVisuals();
            PlayClick();
        }

        private void CycleQuality(int delta)
        {
            if (qualityNames.Length == 0) return;
            pendingQualityIndex = (pendingQualityIndex + delta + qualityNames.Length) % qualityNames.Length;
            SetFocusedRow(6);
            RefreshVisuals();
            PlayClick();
        }

        private void CycleMotion(int delta)
        {
            pendingReducedMotion = !pendingReducedMotion;
            SetFocusedRow(7);
            ApplyAudioAndGameplayImmediate(pendingMusic, pendingAmbience, pendingSfx, pendingReducedMotion);
            RefreshVisuals();
            PlayClick();
        }

        public void ResetToDefaults()
        {
            pendingMusic = 1f;
            pendingAmbience = 1f;
            pendingSfx = 1f;
            pendingLanguage = 0;
            pendingFullscreen = true;
            pendingResolutionIndex = Mathf.Max(0, resolutions.Count - 1);
            pendingQualityIndex = Mathf.Max(0, qualityNames.Length - 1);
            pendingReducedMotion = false;
            ApplyAudioAndGameplayImmediate(pendingMusic, pendingAmbience, pendingSfx, pendingReducedMotion);
            RefreshVisuals();
            PlayClick();
        }

        public void Apply()
        {
            savedMusic = pendingMusic;
            savedAmbience = pendingAmbience;
            savedSfx = pendingSfx;
            savedLanguage = pendingLanguage;
            savedFullscreen = pendingFullscreen;
            savedResolutionIndex = pendingResolutionIndex;
            savedQualityIndex = pendingQualityIndex;
            savedReducedMotion = pendingReducedMotion;

            PlayerPrefs.SetFloat(PrefMusic, savedMusic);
            PlayerPrefs.SetFloat(PrefAmbience, savedAmbience);
            PlayerPrefs.SetFloat(PrefSfx, savedSfx);
            PlayerPrefs.SetInt(PrefLang, savedLanguage);
            PlayerPrefs.SetInt(PrefFullscreen, savedFullscreen ? 1 : 0);
            if (savedResolutionIndex >= 0 && savedResolutionIndex < resolutions.Count)
            {
                Vector2Int r = resolutions[savedResolutionIndex];
                PlayerPrefs.SetInt(PrefResW, r.x);
                PlayerPrefs.SetInt(PrefResH, r.y);
#if !UNITY_EDITOR
                Screen.SetResolution(r.x, r.y, savedFullscreen);
#endif
            }
            PlayerPrefs.SetInt(PrefQuality, savedQualityIndex);
            PlayerPrefs.SetInt(PrefMotion, savedReducedMotion ? 1 : 0);
            PlayerPrefs.Save();

            if (QualitySettings.GetQualityLevel() != savedQualityIndex)
                QualitySettings.SetQualityLevel(savedQualityIndex, true);

            TrainCopy.IsIndonesian = savedLanguage == 1;
            ApplyAudioAndGameplayImmediate(savedMusic, savedAmbience, savedSfx, savedReducedMotion);
            PlayClick();
        }

        public void Back()
        {
            CopySavedToPending();
            TrainCopy.IsIndonesian = savedLanguage == 1;
            ApplyAudioAndGameplayImmediate(savedMusic, savedAmbience, savedSfx, savedReducedMotion);
            RefreshVisuals();
            PlayClick();
            if (journey) journey.CloseSettings();
        }

        private void CopySavedToPending()
        {
            pendingMusic = savedMusic;
            pendingAmbience = savedAmbience;
            pendingSfx = savedSfx;
            pendingLanguage = savedLanguage;
            pendingFullscreen = savedFullscreen;
            pendingResolutionIndex = savedResolutionIndex;
            pendingQualityIndex = savedQualityIndex;
            pendingReducedMotion = savedReducedMotion;
        }

        private void ApplyAudioAndGameplayImmediate(float musicVol, float ambienceVol, float sfxVol, bool reduced)
        {
            if (!journey) return;
            journey.MusicVolumeScale = musicVol;
            journey.AmbienceVolumeScale = ambienceVol;
            journey.SfxVolumeScale = sfxVol;
            journey.SetReducedMotion(reduced);
        }

        private void RefreshVisuals()
        {
            suppressingSliderEvents = true;
            if (musicSlider) musicSlider.value = pendingMusic;
            if (ambienceSlider) ambienceSlider.value = pendingAmbience;
            if (sfxSlider) sfxSlider.value = pendingSfx;
            suppressingSliderEvents = false;

            if (languageValue) languageValue.text = Track(Languages[Mathf.Clamp(pendingLanguage, 0, Languages.Length - 1)]);
            if (fullscreenValue) fullscreenValue.text = Track(pendingFullscreen ? "YES" : "NO");
            if (resolutionValue && resolutions.Count > 0)
            {
                Vector2Int r = resolutions[Mathf.Clamp(pendingResolutionIndex, 0, resolutions.Count - 1)];
                resolutionValue.text = Track($"{r.x} x {r.y}");
            }
            if (qualityValue && qualityNames.Length > 0)
                qualityValue.text = Track(qualityNames[Mathf.Clamp(pendingQualityIndex, 0, qualityNames.Length - 1)]);
            if (motionValue) motionValue.text = Track(pendingReducedMotion ? "REDUCED" : "FULL");
        }

        private int FindClosestResolution(int width, int height)
        {
            int best = 0;
            int bestDist = int.MaxValue;
            for (int i = 0; i < resolutions.Count; i++)
            {
                int d = Mathf.Abs(resolutions[i].x - width) + Mathf.Abs(resolutions[i].y - height);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return best;
        }

        private void PlayClick()
        {
            if (journey && journey.confirm && journey.cues)
                journey.cues.PlayOneShot(journey.confirm, 0.22f * journey.SfxVolumeScale);
        }

        public static string Track(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            // Subtle letter tracking via thin spaces so LegacyRuntime.ttf matches the crisp wide-tracked aesthetic.
            var chars = new char[raw.Length * 2 - 1];
            for (int i = 0; i < raw.Length; i++)
            {
                chars[i * 2] = raw[i];
                if (i < raw.Length - 1) chars[i * 2 + 1] = '\u2009';
            }
            return new string(chars);
        }
    }
}
