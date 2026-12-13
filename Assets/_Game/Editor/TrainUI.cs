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
        private static readonly Color Ink = TrainCarriage.ColorOf("#eef0fa");
        private static readonly Color Muted = TrainCarriage.ColorOf("#b8bed5");
        private static readonly Color Lilac = TrainCarriage.ColorOf("#d0bee8");
        private static readonly Color Night = TrainCarriage.ColorOf("#151a2b");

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

            game.menu = Full(ui.transform, "Main menu");
            Curtain(game.menu.transform, 0.34f);
            var sheet = Panel(game.menu.transform, "Last service", 72, 118, 487, 486, WithAlpha(Night, 0.95f));
            Skin(sheet.gameObject, "card-plate");
            Label(sheet, "00:00     /     THE LAST SERVICE", 33, 22, 405, 29, 16, Lilac, TextAnchor.MiddleLeft, true);
            Skin(Panel(sheet, "Divider", 33, 53, 120, 12, Color.white).gameObject, "divider-rule", false);
            AddSoftShadow(Label(sheet, "The Last Train", 30, 66, 425, 83, 57, Ink, TextAnchor.MiddleLeft, true));
            Label(sheet, "Late service. Stay awake until your stop.", 33, 157, 415, 58, 22, Muted, TextAnchor.UpperLeft);
            game.playButton = Action(sheet, "Begin journey", 33, 224, 421, game.Begin, true);
            Text audio = Action(sheet, "Sound  /  On", 33, 282, 203, game.ToggleAudio).GetComponentInChildren<Text>();
            game.menuAudioText = audio;
            game.menuMotionText = Action(sheet, "Motion  /  Full", 251, 282, 203, game.ToggleMotion).GetComponentInChildren<Text>();
            Action(sheet, "Credits", 33, 335, 421, game.OpenCredits);
            Label(sheet, "WASD / Stick   Move     E / A   Use     Esc / Start   Pause",
                33, 398, 429, 27, 15, Muted, TextAnchor.MiddleLeft);
            game.menuTrackerLabel = Label(sheet, "Endings  0/3    ·    [01 Bad ?]   [02 Happy ?]   [03 Secret ?]",
                33, 434, 429, 26, 14, Lilac, TextAnchor.MiddleLeft);

            game.hud = Full(ui.transform, "Ride HUD");
            // Unobtrusive top-left diegetic carriage badge
            var carBadge = Panel(game.hud.transform, "Carriage badge", 28, 22, 230, 34, WithAlpha(Night, 0.45f));
            Skin(carBadge.gameObject, "prompt-plate");
            Text hudCarText = AddSoftShadow(Label(carBadge, "GERBONG 01   /   23:42", 14, 0, 202, 34, 14, Lilac, TextAnchor.MiddleLeft, true));
            var hudCarGroup = carBadge.gameObject.AddComponent<CanvasGroup>();
            hudCarGroup.alpha = 0.56f;
            hudCarGroup.interactable = false;
            hudCarGroup.blocksRaycasts = false;

            var promptPlate = Panel(game.hud.transform, "Prompt plate", 340, 612, 600, 64, WithAlpha(Night, 0.84f));
            var promptGroup = promptPlate.gameObject.AddComponent<CanvasGroup>();
            Text prompt = Label(promptPlate, "", 54, 0, 492, 64, 23, Ink, TextAnchor.MiddleCenter, true);
            var shadow = prompt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.03f, 0.05f, 0.1f, 0.93f);
            shadow.effectDistance = new Vector2(2, -2);
            game.promptText = prompt;
            game.promptPlate = promptPlate.gameObject;
            game.promptButton = promptPlate.gameObject.AddComponent<Button>();
            game.promptButton.targetGraphic = promptPlate.GetComponent<Image>();
            var promptColors = game.promptButton.colors;
            promptColors.normalColor = Color.white;
            promptColors.highlightedColor = TrainCarriage.ColorOf("#f6f0ff");
            promptColors.pressedColor = TrainCarriage.ColorOf("#cfc4e4");
            promptColors.selectedColor = TrainCarriage.ColorOf("#f3e7cb");
            game.promptButton.colors = promptColors;
            UnityEventTools.AddPersistentListener(game.promptButton.onClick, game.ActivatePrompt);
            Skin(promptPlate.gameObject, "prompt-plate");
            game.promptPlate.SetActive(false);

            var whisper = Panel(game.hud.transform, "Whisper", 250, 536, 780, 56, WithAlpha(Night, 0.60f));
            Skin(whisper.gameObject, "prompt-plate");
            Text whisperLabel = AddSoftShadow(Label(whisper, "", 24, 0, 732, 56, 21, Muted, TextAnchor.MiddleCenter));
            whisperLabel.fontStyle = FontStyle.Italic;
            game.whisperText = whisperLabel;
            game.whisperGroup = whisper.gameObject.AddComponent<CanvasGroup>();
            game.whisperGroup.alpha = 0;
            game.whisperGroup.interactable = false;
            game.whisperGroup.blocksRaycasts = false;

            game.pause = Full(ui.transform, "Pause overlay");
            Curtain(game.pause.transform, 0.55f);
            var paused = Panel(game.pause.transform, "Pause card", 408, 157, 464, 406, Night);
            Skin(paused.gameObject, "card-plate");
            Label(paused, "Paused", 38, 32, 385, 76, 49, Ink, TextAnchor.MiddleLeft, true);
            game.resumeButton = Action(paused, "Resume", 38, 128, 388, game.Resume, true);
            game.pauseAudioText = Action(paused, "Sound  /  On", 38, 183, 388, game.ToggleAudio).GetComponentInChildren<Text>();
            game.pauseMotionText = Action(paused, "Motion  /  Full", 38, 230, 388, game.ToggleMotion).GetComponentInChildren<Text>();
            Action(paused, "Restart journey", 38, 277, 388, game.Begin);
            Action(paused, "Main menu", 38, 324, 388, game.OpenMenu);

            game.credits = Full(ui.transform, "Credits overlay");
            Curtain(game.credits.transform, 0.66f);
            var credits = Panel(game.credits.transform, "Credits card", 342, 150, 596, 420, Night);
            Skin(credits.gameObject, "card-plate");
            Label(credits, "Credits", 40, 31, 520, 65, 51, Ink, TextAnchor.MiddleLeft, true);
            Label(credits, "Original character design  /  supplied reference\n\nGame and story  /  The Last Train project\nArt and audio  /  original project assets",
                42, 131, 510, 153, 22, Muted, TextAnchor.UpperLeft);
            game.backButton = Action(credits, "Back", 40, 332, 516, game.CloseCredits, true);

            game.ending = Full(ui.transform, "Ending subtitle");
            var subtitle = Panel(game.ending.transform, "Subtitle scrim", 272, 575, 736, 76, WithAlpha(Night, 0.83f));
            Skin(subtitle.gameObject, "prompt-plate");
            game.endingText = Label(subtitle, "", 16, 0, 704, 76, 27, Ink, TextAnchor.MiddleCenter);
            var subtitleShadow = game.endingText.gameObject.AddComponent<Shadow>();
            subtitleShadow.effectColor = Night;
            subtitleShadow.effectDistance = new Vector2(2, -2);
            game.endingGroup = subtitle.gameObject.AddComponent<CanvasGroup>();
            game.endingGroup.alpha = 0;

            game.finished = Full(ui.transform, "Finished");
            Curtain(game.finished.transform, 0.95f);
            var endCard = Panel(game.finished.transform, "End card", 241, 134, 798, 452, Night);
            Skin(endCard.gameObject, "card-plate");
            game.endingTierLabel = Label(endCard, "", 40, 32, 718, 34, 19, Lilac, TextAnchor.MiddleCenter, true);
            Label(endCard, "The Last Train", 46, 68, 706, 92, 66, Ink, TextAnchor.MiddleCenter, true);
            game.resultLabel = Label(endCard, "", 44, 166, 710, 96, 22, Ink, TextAnchor.MiddleCenter);
            game.endingTrackerLabel = Label(endCard, "", 40, 272, 718, 32, 16, Lilac, TextAnchor.MiddleCenter, true);
            game.replayButton = Action(endCard, "Replay", 86, 342, 194, game.Begin, true);
            Action(endCard, "Main menu", 302, 342, 194, game.OpenMenu);
            Action(endCard, "Credits", 518, 342, 194, game.OpenCredits);

            var notice = Panel(game.ending.transform, "Phone notification", 322, 486, 636, 128, WithAlpha(Night, 0.90f));
            Skin(notice.gameObject, "prompt-plate");
            game.phoneBody = Label(notice, "Yuna, kamu di mana? Kamu nggak pulang hari ini?", 28, 44, 580, 66, 25,
                Ink, TextAnchor.UpperLeft);
            game.phoneSender = Label(notice, "Ibu", 28, 14, 580, 26, 18, Lilac, TextAnchor.MiddleLeft, true);
            game.phoneNotice = notice.gameObject.AddComponent<CanvasGroup>();
            game.phoneNotice.alpha = 0;
            game.phoneNotice.interactable = false;
            game.phoneNotice.blocksRaycasts = false;

            game.inspection = Full(ui.transform, "Examine");
            var note = Panel(game.inspection.transform, "Keepsake", 748, 146, 468, 416, Night);
            var noteGroup = note.gameObject.AddComponent<CanvasGroup>();
            Skin(note.gameObject, "card-plate");
            // Diegetic phone status header (only shown when inspecting the smartphone)
            var phoneStrip = Panel(note, "Phone status strip", 36, 20, 396, 24, WithAlpha(Night, 0.55f));
            Text phoneStatusText = Label(phoneStrip, "23:54   ·   Tidak ada layanan   ·   4%", 6, 0, 384, 24, 13, Muted, TextAnchor.MiddleRight);
            phoneStrip.gameObject.SetActive(false);
            game.detailLabel = Label(note, "Object", 36, 46, 398, 34, 20, Lilac, TextAnchor.MiddleLeft, true);
            Skin(Panel(note, "Inspect divider", 36, 82, 112, 10, Color.white).gameObject, "divider-rule", false);
            game.detailLine = AddSoftShadow(Label(note, "Note", 36, 98, 396, 152, 23, Ink, TextAnchor.UpperLeft));
            game.closeDetail = Action(note, "Back", 36, 260, 396, game.CloseInspection, true);
            game.replyButton = Action(note, "Reply", 36, 315, 396, game.SendReply);
            game.inspection.SetActive(false);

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

            var album=Full(ui.transform,"Letters from home");
            Curtain(album.transform,1);
            game.memoryFrame=album.AddComponent<CanvasGroup>();
            var photo=Rect(album.transform,"Memory",140,30,1000,562.5f);
            game.memoryImage=photo.gameObject.AddComponent<RawImage>();
            game.memoryImage.color=new Color(1f,.975f,.913f,1f);
            game.memoryLine=Label(album.transform,"Home",55,602,1170,84,28,Ink,TextAnchor.MiddleCenter);
            game.memoryLine.fontStyle=FontStyle.Italic;
            game.memories=new Texture2D[7];
            for (int i=0;i<=game.memories.Length;i++)
            {
                string path=i==7 ? "Assets/_Game/Art/Homecoming/Reunion.png" : $"Assets/_Game/Art/Homecoming/Memory{i+1:00}.png";
                if (AssetImporter.GetAtPath(path) is TextureImporter tex && (tex.mipmapEnabled || tex.npotScale != TextureImporterNPOTScale.None))
                {
                    tex.npotScale=TextureImporterNPOTScale.None;
                    tex.mipmapEnabled=false;
                    tex.wrapMode=TextureWrapMode.Clamp;
                    tex.SaveAndReimport();
                }
                if(i==7)
                {
                    game.reunion=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if(!game.reunion) throw new System.IO.FileNotFoundException(path);
                    break;
                }
                game.memories[i]=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (!game.memories[i]) throw new System.IO.FileNotFoundException(path);
            }
            game.homeTheme=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Cinematic/LyraEnding.wav");
            album.SetActive(false);

            var veil = Full(ui.transform, "Blackout");
            Curtain(veil.transform, 1);
            game.fade = veil.AddComponent<CanvasGroup>();
            game.fade.alpha = 0;
            game.fade.interactable = false;
            game.fade.blocksRaycasts = false;

            game.hud.SetActive(false);
            game.pause.SetActive(false);
            game.credits.SetActive(false);
            game.ending.SetActive(false);
            game.finished.SetActive(false);
            notice.gameObject.SetActive(false);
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

        private static void Curtain(Transform parent, float opacity)
        {
            var rect = (RectTransform)Full(parent, "Curtain").transform;
            rect.gameObject.AddComponent<Image>().color = new Color(0.041f, 0.05f, 0.086f, opacity);
        }

        private static Color WithAlpha(Color color, float a) => new(color.r, color.g, color.b, a);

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
            s.effectColor = new Color(0.02f, 0.03f, 0.08f, 0.82f);
            s.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        internal static Text Label(Transform parent, string value, float x, float y, float width, float height,
            int size, Color color, TextAnchor alignment, bool bold = false)
        {
            var text = Rect(parent, string.IsNullOrWhiteSpace(value) ? "Text" : value, x, y, width, height).gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.color = color;
            text.fontSize = size;
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.raycastTarget = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static Button Action(Transform parent, string label, float x, float y, float width, UnityAction action, bool primary = false)
        {
            var rect = Panel(parent, label, x, y, width, 43, Color.white);
            var button = rect.gameObject.AddComponent<Button>();
            string face = primary ? "button-primary-" : "button-secondary-";
            Skin(rect.gameObject, face + "normal");
            Sprite focus = LoadPlate(face + "selected");
            button.targetGraphic = rect.GetComponent<Image>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = focus,
                selectedSprite = focus,
                pressedSprite = LoadPlate("button-plate")
            };
            Label(rect, label, 10, 0, width - 20, 43, 20, primary ? Night : Ink, TextAnchor.MiddleCenter, true);
            UnityEventTools.AddPersistentListener(button.onClick, action);
            return button;
        }

        private static void Skin(GameObject panel, string file, bool sliced = true)
        {
            Sprite sprite = LoadPlate(file);
            if (!sprite) throw new System.InvalidOperationException($"Missing RailUI sprite {file}");
            var image = panel.GetComponent<Image>();
            if (!image) return;
            image.sprite = sprite;
            if (sliced)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 2;
            }
            image.color = Color.white;
        }

        private static Sprite LoadPlate(string file)
        {
            string path = $"Assets/_Game/Art/RailUI/{file}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
