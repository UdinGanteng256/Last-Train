using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LastTrainGame.Editor
{
    internal static class TrainUI
    {
        // Minimalist dark atmospheric palette matching the Main Menu & Settings references
        private static readonly Color Ink = TrainCarriage.ColorOf("#f2f0ec");
        private static readonly Color Muted = TrainCarriage.ColorOf("#bdb9b2");
        private static readonly Color Subtle = TrainCarriage.ColorOf("#7d7871");
        private static readonly Color Accent = TrainCarriage.ColorOf("#d9d4cb");
        private static readonly Color Obsidian = TrainCarriage.ColorOf("#191715");
        private static readonly Color TrackGrey = TrainCarriage.ColorOf("#6b6762");
        private static readonly Color RowHighlight = TrainCarriage.ColorOf("#342c25");

        internal static void Author(LastTrain game)
        {
            var ui = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            new GameObject("UI input", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Subtle non-blocking radial vignette behind overlays for cinematic framing
            var vignette = Full(ui.transform, "Composure vignette");
            var vigImg = vignette.AddComponent<RawImage>();
            vigImg.raycastTarget = false;
            var vigGroup = vignette.AddComponent<CanvasGroup>();
            vigGroup.alpha = 0.22f;
            vigGroup.interactable = false;
            vigGroup.blocksRaycasts = false;

            AuthorMainMenu(ui.transform, game);
            AuthorRideHud(ui.transform, game, out var hudCarGroup, out var hudCarText, out var promptPlate, out var promptGroup, out var whisper);
            AuthorPauseMenu(ui.transform, game);
            AuthorSettingsMenu(ui.transform, game);
            AuthorAboutOverlay(ui.transform, game);
            AuthorEndingAndFinished(ui.transform, game, out var notice);
            AuthorInspectionOverlay(ui.transform, game, out var note, out var noteGroup, out var phoneStrip, out var phoneStatusText);

            var polish = ui.AddComponent<TrainUIPolish>();
            polish.journey = game;
            polish.promptRect = promptPlate;
            polish.promptGroup = promptGroup;
            polish.whisperRect = whisper;
            polish.inspectCardRect = note;
            polish.inspectCardGroup = noteGroup;
            polish.phoneStatusStrip = phoneStrip.gameObject;
            polish.phoneStatusText = phoneStatusText;
            polish.hudCarGroup = hudCarGroup;
            polish.hudCarText = hudCarText;
            game.uiPolish = polish;

            AuthorMemoryAlbum(ui.transform, game);

            var veil = Full(ui.transform, "Blackout");
            Curtain(veil.transform, 1f, Color.black);
            game.fade = veil.AddComponent<CanvasGroup>();
            game.fade.alpha = 0;
            game.fade.interactable = false;
            game.fade.blocksRaycasts = false;

            game.hud.SetActive(false);
            game.pause.SetActive(false);
            game.credits.SetActive(false);
            game.settings.SetActive(false);
            game.ending.SetActive(false);
            game.finished.SetActive(false);
            notice.gameObject.SetActive(false);
        }

        private static void AuthorMainMenu(Transform uiRoot, LastTrain game)
        {
            game.menu = Full(uiRoot, "Main menu");
            // Light atmospheric wash over the live 3D carriage so Yuna & train stay visible on the right
            Curtain(game.menu.transform, 0.24f, TrainCarriage.ColorOf("#090b10"));

            // Full-height weathered dark vertical strip matching the HEAT GUARDIAN reference
            var strip = new GameObject("Menu banner strip", typeof(RectTransform), typeof(Image));
            var stripRect = (RectTransform)strip.transform;
            stripRect.SetParent(game.menu.transform, false);
            stripRect.anchorMin = new Vector2(0.5f, 0f);
            stripRect.anchorMax = new Vector2(0.5f, 1f);
            stripRect.pivot = new Vector2(0.5f, 0.5f);
            // Placed cleanly in left-center column so the train & Yuna compose cleanly on the right
            stripRect.anchoredPosition = new Vector2(-335f, 0f);
            stripRect.sizeDelta = new Vector2(416f, 0f);
            var stripImg = strip.GetComponent<Image>();
            stripImg.sprite = LoadSprite("menu-banner-strip");
            stripImg.color = Color.white;
            stripImg.raycastTarget = false;

            // Distressed stacked logo overhanging the dark vertical strip edges (like HEAT / GUARDIAN)
            var logo = new GameObject("Title logo", typeof(RectTransform), typeof(Image));
            var logoRect = (RectTransform)logo.transform;
            logoRect.SetParent(stripRect, false);
            logoRect.anchorMin = logoRect.anchorMax = new Vector2(0.5f, 1f);
            logoRect.pivot = new Vector2(0.5f, 1f);
            logoRect.anchoredPosition = new Vector2(0f, -86f);
            logoRect.sizeDelta = new Vector2(476f, 159f);
            var logoImg = logo.GetComponent<Image>();
            logoImg.sprite = LoadSprite("title-logo");
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;

            // Vertical menu stack inside the dark strip (no heavy boxes, crisp uppercase text + gliding triangle)
            var navHost = new GameObject("Menu items", typeof(RectTransform));
            var navRect = (RectTransform)navHost.transform;
            navRect.SetParent(stripRect, false);
            navRect.anchorMin = navRect.anchorMax = new Vector2(0.5f, 0.5f);
            navRect.pivot = new Vector2(0.5f, 0.5f);
            navRect.anchoredPosition = new Vector2(0f, -44f);
            navRect.sizeDelta = new Vector2(320f, 240f);

            var menuButtons = new List<Button>();
            var menuLabels = new List<Text>();

            game.playButton = MinimalMenuButton(navRect, "PLAY", 72f, game.Begin, menuButtons, menuLabels);
            MinimalMenuButton(navRect, "SETTINGS", 20f, game.OpenSettings, menuButtons, menuLabels);
            MinimalMenuButton(navRect, "ABOUT", -32f, game.OpenCredits, menuButtons, menuLabels);
            MinimalMenuButton(navRect, "EXIT", -84f, game.QuitGame, menuButtons, menuLabels);
            WireVerticalNavigation(menuButtons);

            // Crisp white dart pointer to the right of the selected item (like PLAY  ▶)
            var pointerObj = new GameObject("Selection pointer", typeof(RectTransform), typeof(Image));
            var pointerRect = (RectTransform)pointerObj.transform;
            pointerRect.SetParent(navRect, false);
            pointerRect.anchorMin = pointerRect.anchorMax = new Vector2(0.5f, 0.5f);
            pointerRect.pivot = new Vector2(0.5f, 0.5f);
            pointerRect.sizeDelta = new Vector2(18f, 18f);
            var pointerImg = pointerObj.GetComponent<Image>();
            pointerImg.sprite = LoadSprite("menu-pointer");
            pointerImg.color = Color.white;
            pointerImg.raycastTarget = false;

            var menuPointer = game.menu.AddComponent<TrainMenuPointer>();
            menuPointer.pointer = pointerRect;
            menuPointer.buttons = menuButtons.ToArray();
            menuPointer.labels = menuLabels.ToArray();
            menuPointer.pointerXOffset = 104f;

            // Subtle endings tracker & bottom credit anchored to bottom of strip (like GAME BY DENIS RUDOY)
            var trackerObj = new GameObject("Ending tracker", typeof(RectTransform));
            var trackerRect = (RectTransform)trackerObj.transform;
            trackerRect.SetParent(stripRect, false);
            trackerRect.anchorMin = trackerRect.anchorMax = new Vector2(0.5f, 0f);
            trackerRect.pivot = new Vector2(0.5f, 0f);
            trackerRect.anchoredPosition = new Vector2(0f, 66f);
            trackerRect.sizeDelta = new Vector2(360f, 24f);
            var trackerText = trackerObj.AddComponent<Text>();
            ConfigureText(trackerText, "Endings  0/3    ·    [01 Bad ?]   [02 Happy ?]   [03 Secret ?]", 12, Subtle, TextAnchor.MiddleCenter, false);
            game.menuTrackerLabel = trackerText;

            var creditObj = new GameObject("Bottom credit", typeof(RectTransform));
            var creditRect = (RectTransform)creditObj.transform;
            creditRect.SetParent(stripRect, false);
            creditRect.anchorMin = creditRect.anchorMax = new Vector2(0.5f, 0f);
            creditRect.pivot = new Vector2(0.5f, 0f);
            creditRect.anchoredPosition = new Vector2(0f, 28f);
            creditRect.sizeDelta = new Vector2(340f, 24f);
            var creditText = creditObj.AddComponent<Text>();
            ConfigureText(creditText, "GAME BY  THE LAST TRAIN PROJECT", 12, Subtle, TextAnchor.MiddleCenter, true);
        }

        private static void AuthorSettingsMenu(Transform uiRoot, LastTrain game)
        {
            game.settings = Full(uiRoot, "Settings overlay");
            // Solid warm obsidian-charcoal backdrop matching Reference 1 (#1A1816)
            Curtain(game.settings.transform, 0.97f, Obsidian);

            var controller = game.settings.AddComponent<TrainSettingsController>();
            controller.journey = game;
            game.settingsController = controller;

            var container = Rect(game.settings.transform, "Settings list", 210, 62, 860, 600);

            var highlights = new List<Image>();
            var labels = new List<Text>();
            var navTargets = new List<Selectable>();

            float rowY = 12f;
            const float rowStep = 50f;

            // 1-3: Audio Sliders (MUSIC, AMBIENCE, SOUND EFFECTS)
            controller.musicSlider = SettingsSliderRow(container, "MUSIC", rowY, 0, controller, highlights, labels, navTargets);
            rowY += rowStep;
            controller.ambienceSlider = SettingsSliderRow(container, "AMBIENCE", rowY, 1, controller, highlights, labels, navTargets);
            rowY += rowStep;
            controller.sfxSlider = SettingsSliderRow(container, "SOUND EFFECTS", rowY, 2, controller, highlights, labels, navTargets);
            rowY += rowStep;

            // 4-8: Stepped Cycle Selectors (LANGUAGE, FULLSCREEN, RESOLUTION, QUALITY, REDUCED MOTION)
            controller.languageValue = SettingsCycleRow(container, "LANGUAGE", "ENGLISH", rowY, 3, controller,
                controller.StepLanguagePrev, controller.StepLanguageNext, highlights, labels, navTargets);
            rowY += rowStep;
            controller.fullscreenValue = SettingsCycleRow(container, "FULLSCREEN", "YES", rowY, 4, controller,
                controller.StepFullscreenPrev, controller.StepFullscreenNext, highlights, labels, navTargets);
            rowY += rowStep;
            controller.resolutionValue = SettingsCycleRow(container, "RESOLUTION", "1920 x 1080", rowY, 5, controller,
                controller.StepResolutionPrev, controller.StepResolutionNext, highlights, labels, navTargets);
            rowY += rowStep;
            controller.qualityValue = SettingsCycleRow(container, "QUALITY", "ULTRA", rowY, 6, controller,
                controller.StepQualityPrev, controller.StepQualityNext, highlights, labels, navTargets);
            rowY += rowStep;
            controller.motionValue = SettingsCycleRow(container, "REDUCED MOTION", "FULL", rowY, 7, controller,
                controller.StepMotionPrev, controller.StepMotionNext, highlights, labels, navTargets);

            // Bottom centered actions matching Reference 1 (RESET TO DEFAULTS, APPLY, BACK)
            float actionY = rowY + 68f;
            SettingsActionRow(container, "RESET TO DEFAULTS", actionY, 8, controller, controller.ResetToDefaults, highlights, labels, navTargets);
            actionY += 44f;
            SettingsActionRow(container, "APPLY", actionY, 9, controller, controller.Apply, highlights, labels, navTargets);
            actionY += 44f;
            Button backBtn = SettingsActionRow(container, "BACK", actionY, 10, controller, controller.Back, highlights, labels, navTargets);

            controller.rowHighlights = highlights.ToArray();
            controller.rowLabels = labels.ToArray();
            controller.rowFocusTargets = navTargets.ToArray();
            game.settingsDefaultButton = backBtn;

            // Explicit Up/Down navigation across all 11 settings rows
            for (int i = 0; i < navTargets.Count; i++)
            {
                Selectable current = navTargets[i];
                if (!current) continue;
                Navigation nav = current.navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = navTargets[(i - 1 + navTargets.Count) % navTargets.Count];
                nav.selectOnDown = navTargets[(i + 1) % navTargets.Count];
                current.navigation = nav;
            }

            // Bottom-right muted build stamp (matching Reference 1's bottom-right version code)
            var versionObj = new GameObject("Version stamp", typeof(RectTransform));
            var versionRect = (RectTransform)versionObj.transform;
            versionRect.SetParent(game.settings.transform, false);
            versionRect.anchorMin = versionRect.anchorMax = new Vector2(1f, 0f);
            versionRect.pivot = new Vector2(1f, 0f);
            versionRect.anchoredPosition = new Vector2(-36f, 24f);
            versionRect.sizeDelta = new Vector2(220f, 24f);
            var versionText = versionObj.AddComponent<Text>();
            ConfigureText(versionText, "0.1.0-LASTTRAIN-DEV", 13, new Color(0.36f, 0.34f, 0.32f, 0.85f), TextAnchor.MiddleRight, false);
        }

        private static void AuthorPauseMenu(Transform uiRoot, LastTrain game)
        {
            game.pause = Full(uiRoot, "Pause overlay");
            Curtain(game.pause.transform, 0.62f, TrainCarriage.ColorOf("#090b10"));

            // Centered weathered dark vertical strip matching the Main Menu aesthetic
            var strip = new GameObject("Pause banner strip", typeof(RectTransform), typeof(Image));
            var stripRect = (RectTransform)strip.transform;
            stripRect.SetParent(game.pause.transform, false);
            stripRect.anchorMin = new Vector2(0.5f, 0f);
            stripRect.anchorMax = new Vector2(0.5f, 1f);
            stripRect.pivot = new Vector2(0.5f, 0.5f);
            stripRect.anchoredPosition = Vector2.zero;
            stripRect.sizeDelta = new Vector2(400f, 0f);
            var stripImg = strip.GetComponent<Image>();
            stripImg.sprite = LoadSprite("menu-banner-strip");
            stripImg.color = Color.white;
            stripImg.raycastTarget = false;

            var headerObj = new GameObject("Pause title", typeof(RectTransform));
            var headerRect = (RectTransform)headerObj.transform;
            headerRect.SetParent(stripRect, false);
            headerRect.anchorMin = headerRect.anchorMax = new Vector2(0.5f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.anchoredPosition = new Vector2(0f, -150f);
            headerRect.sizeDelta = new Vector2(320f, 64f);
            var headerText = headerObj.AddComponent<Text>();
            ConfigureText(headerText, TrainSettingsController.Track("PAUSED"), 36, Ink, TextAnchor.MiddleCenter, true);

            var navHost = new GameObject("Pause items", typeof(RectTransform));
            var navRect = (RectTransform)navHost.transform;
            navRect.SetParent(stripRect, false);
            navRect.anchorMin = navRect.anchorMax = new Vector2(0.5f, 0.5f);
            navRect.pivot = new Vector2(0.5f, 0.5f);
            navRect.anchoredPosition = new Vector2(0f, -20f);
            navRect.sizeDelta = new Vector2(320f, 240f);

            var pauseButtons = new List<Button>();
            var pauseLabels = new List<Text>();

            game.resumeButton = MinimalMenuButton(navRect, "RESUME", 72f, game.Resume, pauseButtons, pauseLabels);
            MinimalMenuButton(navRect, "SETTINGS", 20f, game.OpenSettings, pauseButtons, pauseLabels);
            MinimalMenuButton(navRect, "RESTART", -32f, game.Begin, pauseButtons, pauseLabels);
            MinimalMenuButton(navRect, "MAIN MENU", -84f, game.OpenMenu, pauseButtons, pauseLabels);
            WireVerticalNavigation(pauseButtons);

            var pointerObj = new GameObject("Pause pointer", typeof(RectTransform), typeof(Image));
            var pointerRect = (RectTransform)pointerObj.transform;
            pointerRect.SetParent(navRect, false);
            pointerRect.anchorMin = pointerRect.anchorMax = new Vector2(0.5f, 0.5f);
            pointerRect.pivot = new Vector2(0.5f, 0.5f);
            pointerRect.sizeDelta = new Vector2(18f, 18f);
            var pointerImg = pointerObj.GetComponent<Image>();
            pointerImg.sprite = LoadSprite("menu-pointer");
            pointerImg.color = Color.white;
            pointerImg.raycastTarget = false;

            var pausePointer = game.pause.AddComponent<TrainMenuPointer>();
            pausePointer.pointer = pointerRect;
            pausePointer.buttons = pauseButtons.ToArray();
            pausePointer.labels = pauseLabels.ToArray();
            pausePointer.pointerXOffset = 114f;
        }

        private static void AuthorAboutOverlay(Transform uiRoot, LastTrain game)
        {
            game.credits = Full(uiRoot, "Credits overlay");
            Curtain(game.credits.transform, 0.94f, Obsidian);

            var card = DarkPanel(game.credits.transform, "Credits card", 320, 146, 640, 428);
            Label(card, TrainSettingsController.Track("ABOUT"), 44, 34, 552, 54, 34, Ink, TextAnchor.MiddleCenter, true);
            Panel(card, "About divider", 240, 98, 160, 2, new Color(0.42f, 0.39f, 0.35f, 0.7f));
            Label(card,
                "After another night of overtime, Yuna boards the last train home.\nObserve every carriage closely. Step forward when everything matches.\nTurn back when something feels wrong.\n\nCHARACTER DESIGN   ·   SUPPLIED REFERENCE\nSTORY & DIRECTION   ·   THE LAST TRAIN PROJECT\nART & AUDIO   ·   ORIGINAL PROJECT ASSETS",
                48, 126, 544, 200, 18, Muted, TextAnchor.UpperCenter);
            game.backButton = ObsidianActionButton(card, "BACK", 190, 348, 260, game.CloseCredits);
        }

        private static void AuthorRideHud(Transform uiRoot, LastTrain game,
            out CanvasGroup hudCarGroup, out Text hudCarText,
            out RectTransform promptPlate, out CanvasGroup promptGroup, out RectTransform whisper)
        {
            game.hud = Full(uiRoot, "Ride HUD");

            // Minimal obsidian top-left carriage indicator
            var carBadge = DarkPanel(game.hud.transform, "Carriage badge", 28, 22, 240, 34);
            hudCarText = AddSoftShadow(Label(carBadge, "CAR 01   /   23:42", 14, 0, 212, 34, 13, Accent, TextAnchor.MiddleLeft, true));
            hudCarGroup = carBadge.gameObject.AddComponent<CanvasGroup>();
            hudCarGroup.alpha = 0.56f;
            hudCarGroup.interactable = false;
            hudCarGroup.blocksRaycasts = false;

            // Contextual interaction prompt
            promptPlate = DarkPanel(game.hud.transform, "Prompt plate", 360, 616, 560, 56);
            promptGroup = promptPlate.gameObject.AddComponent<CanvasGroup>();
            Text prompt = AddSoftShadow(Label(promptPlate, "", 32, 0, 496, 56, 20, Ink, TextAnchor.MiddleCenter, true));
            game.promptText = prompt;
            game.promptPlate = promptPlate.gameObject;
            game.promptButton = promptPlate.gameObject.AddComponent<Button>();
            game.promptButton.targetGraphic = promptPlate.GetComponent<Image>();
            var promptColors = game.promptButton.colors;
            promptColors.normalColor = Color.white;
            promptColors.highlightedColor = new Color(1.12f, 1.09f, 1.05f, 1f);
            promptColors.pressedColor = new Color(0.85f, 0.82f, 0.78f, 1f);
            promptColors.selectedColor = Color.white;
            game.promptButton.colors = promptColors;
            UnityEventTools.AddPersistentListener(game.promptButton.onClick, game.ActivatePrompt);
            game.promptPlate.SetActive(false);

            // Minimal whisper bar
            whisper = DarkPanel(game.hud.transform, "Whisper", 250, 544, 780, 52);
            Text whisperLabel = AddSoftShadow(Label(whisper, "", 24, 0, 732, 52, 20, Muted, TextAnchor.MiddleCenter));
            whisperLabel.fontStyle = FontStyle.Italic;
            game.whisperText = whisperLabel;
            game.whisperGroup = whisper.gameObject.AddComponent<CanvasGroup>();
            game.whisperGroup.alpha = 0;
            game.whisperGroup.interactable = false;
            game.whisperGroup.blocksRaycasts = false;
        }

        private static void AuthorEndingAndFinished(Transform uiRoot, LastTrain game, out RectTransform notice)
        {
            game.ending = Full(uiRoot, "Ending subtitle");
            var subtitle = DarkPanel(game.ending.transform, "Subtitle scrim", 272, 578, 736, 70);
            game.endingText = AddSoftShadow(Label(subtitle, "", 16, 0, 704, 70, 25, Ink, TextAnchor.MiddleCenter));
            game.endingGroup = subtitle.gameObject.AddComponent<CanvasGroup>();
            game.endingGroup.alpha = 0;

            game.finished = Full(uiRoot, "Finished");
            Curtain(game.finished.transform, 0.96f, Obsidian);
            var endCard = DarkPanel(game.finished.transform, "End card", 241, 134, 798, 452);
            game.endingTierLabel = Label(endCard, "", 40, 32, 718, 34, 17, Accent, TextAnchor.MiddleCenter, true);
            Label(endCard, TrainSettingsController.Track("THE LAST TRAIN"), 46, 72, 706, 78, 48, Ink, TextAnchor.MiddleCenter, true);
            Panel(endCard, "End divider", 319, 156, 160, 2, new Color(0.42f, 0.39f, 0.35f, 0.7f));
            game.resultLabel = Label(endCard, "", 44, 174, 710, 92, 21, Ink, TextAnchor.MiddleCenter);
            game.endingTrackerLabel = Label(endCard, "", 40, 276, 718, 30, 15, Muted, TextAnchor.MiddleCenter, true);
            game.replayButton = ObsidianActionButton(endCard, "REPLAY", 86, 346, 194, game.Begin);
            ObsidianActionButton(endCard, "MAIN MENU", 302, 346, 194, game.OpenMenu);
            ObsidianActionButton(endCard, "ABOUT", 518, 346, 194, game.OpenCredits);

            notice = DarkPanel(game.ending.transform, "Phone notification", 322, 486, 636, 128);
            game.phoneBody = Label(notice, "Yuna, kamu di mana? Kamu nggak pulang hari ini?", 28, 44, 580, 66, 24,
                Ink, TextAnchor.UpperLeft);
            game.phoneSender = Label(notice, "Ibu", 28, 14, 580, 26, 17, Accent, TextAnchor.MiddleLeft, true);
            game.phoneNotice = notice.gameObject.AddComponent<CanvasGroup>();
            game.phoneNotice.alpha = 0;
            game.phoneNotice.interactable = false;
            game.phoneNotice.blocksRaycasts = false;
        }

        private static void AuthorInspectionOverlay(Transform uiRoot, LastTrain game,
            out RectTransform note, out CanvasGroup noteGroup, out RectTransform phoneStrip, out Text phoneStatusText)
        {
            game.inspection = Full(uiRoot, "Examine");
            note = DarkPanel(game.inspection.transform, "Keepsake", 748, 146, 468, 416);
            noteGroup = note.gameObject.AddComponent<CanvasGroup>();

            phoneStrip = Panel(note, "Phone status strip", 36, 20, 396, 24, new Color(0.11f, 0.10f, 0.09f, 0.75f));
            phoneStatusText = Label(phoneStrip, "23:54   ·   Tidak ada layanan   ·   4%", 6, 0, 384, 24, 13, Muted, TextAnchor.MiddleRight);
            phoneStrip.gameObject.SetActive(false);

            game.detailLabel = Label(note, "Object", 36, 48, 398, 32, 18, Accent, TextAnchor.MiddleLeft, true);
            Panel(note, "Inspect divider", 36, 84, 112, 2, new Color(0.45f, 0.41f, 0.36f, 0.75f));
            game.detailLine = AddSoftShadow(Label(note, "Note", 36, 100, 396, 152, 21, Ink, TextAnchor.UpperLeft));
            game.closeDetail = ObsidianActionButton(note, "BACK", 36, 264, 396, game.CloseInspection);
            game.replyButton = ObsidianActionButton(note, "REPLY", 36, 320, 396, game.SendReply);
            game.inspection.SetActive(false);
        }

        private static void AuthorMemoryAlbum(Transform uiRoot, LastTrain game)
        {
            var album = Full(uiRoot, "Letters from home");
            Curtain(album.transform, 1f, Color.black);
            game.memoryFrame = album.AddComponent<CanvasGroup>();
            var photo = Rect(album.transform, "Memory", 140, 30, 1000, 562.5f);
            game.memoryImage = photo.gameObject.AddComponent<RawImage>();
            game.memoryImage.color = new Color(1f, .975f, .913f, 1f);
            game.memoryLine = Label(album.transform, "Home", 55, 602, 1170, 84, 26, Ink, TextAnchor.MiddleCenter);
            game.memoryLine.fontStyle = FontStyle.Italic;
            game.memories = new Texture2D[7];
            for (int i = 0; i <= game.memories.Length; i++)
            {
                string path = i == 7 ? "Assets/_Game/Art/Homecoming/Reunion.png" : $"Assets/_Game/Art/Homecoming/Memory{i + 1:00}.png";
                if (AssetImporter.GetAtPath(path) is TextureImporter tex && (tex.mipmapEnabled || tex.npotScale != TextureImporterNPOTScale.None))
                {
                    tex.npotScale = TextureImporterNPOTScale.None;
                    tex.mipmapEnabled = false;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.SaveAndReimport();
                }
                if (i == 7)
                {
                    game.reunion = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (!game.reunion) throw new System.IO.FileNotFoundException(path);
                    break;
                }
                game.memories[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (!game.memories[i]) throw new System.IO.FileNotFoundException(path);
            }
            game.homeTheme = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Cinematic/LyraEnding.wav");
            album.SetActive(false);
        }

        // --- Settings Row Builders (matching Reference 1) ---

        private static Slider SettingsSliderRow(Transform parent, string labelText, float y, int rowIndex,
            TrainSettingsController controller, List<Image> highlights, List<Text> labels, List<Selectable> navTargets)
        {
            var row = CreateSettingsRowHighlight(parent, labelText, y, 860f, 44f, rowIndex, controller, highlights);
            Text label = Label(row, TrainSettingsController.Track(labelText), 24, 0, 340, 44, 21, Muted, TextAnchor.MiddleLeft, true);
            labels.Add(label);

            var sliderRect = Rect(row, labelText + " slider", 440, 8, 390, 28);
            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.direction = Slider.Direction.LeftToRight;

            // Unfilled grey track
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var bgRect = (RectTransform)bg.transform;
            bgRect.SetParent(sliderRect, false);
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.sizeDelta = new Vector2(0f, 5f);
            var bgImg = bg.GetComponent<Image>();
            bgImg.sprite = LoadSlicedSprite("slider-track", new Vector4(8, 4, 8, 4));
            bgImg.type = Image.Type.Sliced;
            bgImg.color = TrackGrey;

            // Fill area + crisp white fill bar
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            var fillAreaRect = (RectTransform)fillArea.transform;
            fillAreaRect.SetParent(sliderRect, false);
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.sizeDelta = new Vector2(-12f, 5f);

            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fillRect = (RectTransform)fill.transform;
            fillRect.SetParent(fillAreaRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            var fillImg = fill.GetComponent<Image>();
            fillImg.sprite = LoadSlicedSprite("slider-track", new Vector4(8, 4, 8, 4));
            fillImg.type = Image.Type.Sliced;
            fillImg.color = Color.white;

            // Handle slide area + hollow white circular ring knob
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            var handleAreaRect = (RectTransform)handleArea.transform;
            handleAreaRect.SetParent(sliderRect, false);
            handleAreaRect.anchorMin = Vector2.zero;
            handleAreaRect.anchorMax = Vector2.one;
            handleAreaRect.offsetMin = new Vector2(11f, 0f);
            handleAreaRect.offsetMax = new Vector2(-11f, 0f);

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            var handleRect = (RectTransform)handle.transform;
            handleRect.SetParent(handleAreaRect, false);
            handleRect.sizeDelta = new Vector2(24f, 24f);
            var handleImg = handle.GetComponent<Image>();
            handleImg.sprite = LoadSprite("slider-knob");
            handleImg.color = Color.white;

            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
            slider.transition = Selectable.Transition.None;

            AttachSettingsHover(row.gameObject, slider, rowIndex, controller);
            AttachSettingsHover(sliderRect.gameObject, slider, rowIndex, controller);
            navTargets.Add(slider);
            return slider;
        }

        private static Text SettingsCycleRow(Transform parent, string labelText, string initialValue, float y, int rowIndex,
            TrainSettingsController controller, UnityAction onPrev, UnityAction onNext,
            List<Image> highlights, List<Text> labels, List<Selectable> navTargets)
        {
            var row = CreateSettingsRowHighlight(parent, labelText, y, 860f, 44f, rowIndex, controller, highlights);
            Text label = Label(row, TrainSettingsController.Track(labelText), 24, 0, 340, 44, 21, Muted, TextAnchor.MiddleLeft, true);
            labels.Add(label);

            // Focusable invisible row button so keyboard/gamepad Up/Down lands on this row cleanly,
            // and clicking/Enter cycles forward while Left/Right arrows cycle either direction.
            var rowFocus = row.gameObject.AddComponent<Button>();
            rowFocus.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(rowFocus.onClick, onNext);

            // Left triangle arrow (<)
            Button prevBtn = TriangleArrowButton(row, labelText + " prev", 442, 10, "arrow-left", onPrev);
            // Centered tracked uppercase value
            Text valueText = Label(row, TrainSettingsController.Track(initialValue), 472, 0, 326, 44, 21, Ink, TextAnchor.MiddleCenter, true);
            // Right triangle arrow (>)
            Button nextBtn = TriangleArrowButton(row, labelText + " next", 804, 10, "arrow-right", onNext);

            // Prevent arrow buttons from hijacking Up/Down navigation
            DisableNavigation(prevBtn);
            DisableNavigation(nextBtn);

            AttachSettingsHover(row.gameObject, rowFocus, rowIndex, controller);
            AttachSettingsHover(prevBtn.gameObject, rowFocus, rowIndex, controller);
            AttachSettingsHover(nextBtn.gameObject, rowFocus, rowIndex, controller);
            navTargets.Add(rowFocus);
            return valueText;
        }

        private static Button SettingsActionRow(Transform parent, string labelText, float y, int rowIndex,
            TrainSettingsController controller, UnityAction action,
            List<Image> highlights, List<Text> labels, List<Selectable> navTargets)
        {
            var row = CreateSettingsRowHighlight(parent, labelText, y, 420f, 40f, rowIndex, controller, highlights, centerX: 430f);
            Text label = Label(row, TrainSettingsController.Track(labelText), 0, 0, 420, 40, 21, Muted, TextAnchor.MiddleCenter, true);
            labels.Add(label);

            var btn = row.gameObject.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(btn.onClick, action);
            AttachSettingsHover(row.gameObject, btn, rowIndex, controller);
            navTargets.Add(btn);
            return btn;
        }

        private static RectTransform CreateSettingsRowHighlight(Transform parent, string name, float y, float width, float height,
            int rowIndex, TrainSettingsController controller, List<Image> highlights, float centerX = -1f)
        {
            float x = centerX > 0f ? centerX - width * 0.5f : 0f;
            var rect = Rect(parent, "Row · " + name, x, y, width, height);
            var bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = LoadSlicedSprite("row-highlight", new Vector4(24, 20, 24, 20));
            bg.type = Image.Type.Sliced;
            bg.color = rowIndex == 0 ? RowHighlight : Color.clear;
            highlights.Add(bg);
            return rect;
        }

        private static Button TriangleArrowButton(Transform parent, string name, float x, float y, string spriteName, UnityAction action)
        {
            var rect = Rect(parent, name, x, y, 24, 24);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = LoadSprite(spriteName);
            img.color = Muted;
            var btn = rect.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Muted;
            colors.highlightedColor = Color.white;
            colors.pressedColor = Accent;
            colors.selectedColor = Color.white;
            btn.colors = colors;
            UnityEventTools.AddPersistentListener(btn.onClick, action);
            return btn;
        }

        private static void AttachSettingsHover(GameObject targetObj, Selectable selectable, int rowIndex, TrainSettingsController controller)
        {
            var hover = targetObj.AddComponent<TrainPointerHoverSelect>();
            hover.target = selectable;
            hover.settingsRowIndex = rowIndex;
            hover.settingsController = controller;
        }

        private static void DisableNavigation(Selectable sel)
        {
            var nav = sel.navigation;
            nav.mode = Navigation.Mode.None;
            sel.navigation = nav;
        }

        // --- Minimalist Vertical Menu Button (HEAT GUARDIAN style) ---

        private static Button MinimalMenuButton(Transform parent, string labelText, float anchoredY, UnityAction action,
            List<Button> buttonList, List<Text> labelList)
        {
            var obj = new GameObject(labelText, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)obj.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, anchoredY);
            rect.sizeDelta = new Vector2(240f, 42f);

            var hitImg = obj.GetComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0.001f); // Transparent raycast catcher

            var btn = obj.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(btn.onClick, action);

            var hover = obj.AddComponent<TrainPointerHoverSelect>();
            hover.target = btn;

            var textObj = new GameObject("Label", typeof(RectTransform));
            var textRect = (RectTransform)textObj.transform;
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;

            var txt = textObj.AddComponent<Text>();
            ConfigureText(txt, TrainSettingsController.Track(labelText), 24, Ink, TextAnchor.MiddleCenter, true);
            AddSoftShadow(txt);

            buttonList.Add(btn);
            labelList.Add(txt);
            return btn;
        }

        private static void WireVerticalNavigation(List<Button> buttons)
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                Navigation nav = buttons[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnUp = buttons[(i - 1 + buttons.Count) % buttons.Count];
                nav.selectOnDown = buttons[(i + 1) % buttons.Count];
                buttons[i].navigation = nav;
            }
        }

        // --- Shared Obsidian Panel & Action Button Helpers ---

        private static RectTransform DarkPanel(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = Rect(parent, name, x, y, width, height);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = LoadSlicedSprite("dark-panel", new Vector4(20, 20, 20, 20));
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return rect;
        }

        private static Button ObsidianActionButton(Transform parent, string labelText, float x, float y, float width, UnityAction action)
        {
            var rect = Rect(parent, labelText, x, y, width, 44);
            var img = rect.gameObject.AddComponent<Image>();
            img.sprite = LoadSlicedSprite("row-highlight", new Vector4(24, 20, 24, 20));
            img.type = Image.Type.Sliced;
            img.color = new Color(0.18f, 0.16f, 0.14f, 0.90f);

            var btn = rect.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = new Color(0.18f, 0.16f, 0.14f, 0.88f);
            colors.highlightedColor = RowHighlight;
            colors.selectedColor = RowHighlight;
            colors.pressedColor = new Color(0.28f, 0.24f, 0.20f, 1f);
            btn.colors = colors;

            Label(rect, TrainSettingsController.Track(labelText), 10, 0, width - 20, 44, 18, Ink, TextAnchor.MiddleCenter, true);
            UnityEventTools.AddPersistentListener(btn.onClick, action);
            var hover = rect.gameObject.AddComponent<TrainPointerHoverSelect>();
            hover.target = btn;
            return btn;
        }

        private static GameObject Full(Transform parent, string name)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)item.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return item;
        }

        private static void Curtain(Transform parent, float opacity, Color tint)
        {
            var rect = (RectTransform)Full(parent, "Curtain").transform;
            rect.gameObject.AddComponent<Image>().color = new Color(tint.r, tint.g, tint.b, opacity);
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var item = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)item.transform;
            rect.SetParent(parent, false);
            if (parent.parent && parent.parent.GetComponent<Canvas>())
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(x - 640, 360 - y);
            }
            else
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = new Vector2(x, -y);
            }
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static RectTransform Panel(Transform parent, string name, float x, float y, float width, float height, Color color)
        {
            var panel = Rect(parent, name, x, y, width, height);
            panel.gameObject.AddComponent<Image>().color = color;
            return panel;
        }

        private static Text AddSoftShadow(Text text)
        {
            var s = text.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0.02f, 0.02f, 0.03f, 0.85f);
            s.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        private static void ConfigureText(Text text, string value, int size, Color color, TextAnchor alignment, bool bold)
        {
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.color = color;
            text.fontSize = size;
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        internal static Text Label(Transform parent, string value, float x, float y, float width, float height,
            int size, Color color, TextAnchor alignment, bool bold = false)
        {
            var text = Rect(parent, string.IsNullOrWhiteSpace(value) ? "Text" : value, x, y, width, height).gameObject.AddComponent<Text>();
            ConfigureText(text, value, size, color, alignment, bold);
            return text;
        }

        private static Sprite LoadSprite(string file)
        {
            string path = $"Assets/_Game/Art/RailUI/{file}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer && (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || importer.npotScale != TextureImporterNPOTScale.None))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new System.InvalidOperationException($"Missing RailUI sprite {file} at {path}");
            return sprite;
        }

        private static Sprite LoadSlicedSprite(string file, Vector4 border)
        {
            string path = $"Assets/_Game/Art/RailUI/{file}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer && (importer.textureType != TextureImporterType.Sprite || importer.spriteBorder != border || importer.mipmapEnabled))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (!sprite) throw new System.InvalidOperationException($"Missing RailUI sliced sprite {file} at {path}");
            return sprite;
        }
    }
}
