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
        private static readonly Color Cell = TrainCarriage.ColorOf("#333952");

        internal static void Author(LastTrain game)
        {
            var ui = new GameObject("Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            ui.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = ui.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var events = new GameObject("UI input", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // The input module enables its package defaults when the scene starts.

            game.menu = Full(ui.transform, "Main menu");
            Curtain(game.menu.transform, 0.34f);
            var sheet = Panel(game.menu.transform, "Last service", 72, 127, 487, 465, WithAlpha(Night, 0.95f));
            Skin(sheet.gameObject, "card-plate");
            Label(sheet, "00:00     /     THE LAST SERVICE", 33, 22, 405, 29, 16, Lilac, TextAnchor.MiddleLeft, true);
            Skin(Panel(sheet, "Divider", 33, 53, 120, 12, Color.white).gameObject, "divider-rule", false);
            Label(sheet, "The Last Train", 30, 66, 425, 83, 57, Ink, TextAnchor.MiddleLeft, true);
            Label(sheet, "Some things cannot wait.", 33, 157, 405, 43, 24, Muted, TextAnchor.UpperLeft);
            game.playButton = Action(sheet, "Begin journey", 33, 224, 421, game.Begin, true);
            var audio = Action(sheet, "Sound  /  On", 33, 282, 203, game.ToggleAudio);
            game.menuAudioText = audio.GetComponentInChildren<Text>();
            game.menuMotionText = Action(sheet, "Motion  /  Full", 251, 282, 203, game.ToggleMotion).GetComponentInChildren<Text>();
            Action(sheet, "Credits", 33, 335, 421, game.OpenCredits);
            Label(sheet, "WASD / arrows   Move     E   Interact     Esc   Pause", 33, 403, 429, 27, 17, Muted, TextAnchor.MiddleLeft);

            game.hud = Full(ui.transform, "Ride HUD");
            var chapter = Panel(game.hud.transform, "Chapter tab", 33, 29, 268, 52, WithAlpha(Night, 0.86f));
            chapter.anchorMin = chapter.anchorMax = new Vector2(0, 1);
            chapter.anchoredPosition = new Vector2(27, -23);
            game.chapterText = Label(chapter, "", 20, 6, 206, 40, 17, Lilac, TextAnchor.MiddleLeft, true);
            Skin(chapter.gameObject, "chapter-plate");

            var promptPlate = Panel(game.hud.transform, "Prompt plate", 340, 612, 600, 64, WithAlpha(Night, 0.84f));
            var prompt = Label(promptPlate, "", 54, 0, 492, 64, 23, Ink, TextAnchor.MiddleCenter, true);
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
            var holdArea = promptPlate.gameObject.AddComponent<TrainHoldArea>();
            holdArea.game = game;
            Skin(promptPlate.gameObject, "prompt-plate");

            var hold = Panel(game.hud.transform, "Steady progress", 490, 600, 300, 5, WithAlpha(Cell, 0.92f));
            var holdFillRect = Rect(hold, "Progress", 0, 0, 300, 5);
            var holdFill = holdFillRect.gameObject.AddComponent<Image>();
            holdFill.sprite = LoadPlate("button-plate");
            holdFill.type = Image.Type.Filled;
            holdFill.fillMethod = Image.FillMethod.Horizontal;
            holdFill.fillOrigin = 0;
            holdFill.fillAmount = 0;
            holdFill.color = Lilac;
            holdFill.raycastTarget = false;
            game.holdBar = hold.gameObject;
            game.holdFill = holdFill;
            hold.gameObject.SetActive(false);

            var hintPanel = Panel(game.hud.transform, "Walk hint", 480, 684, 320, 32, WithAlpha(Night, 0.82f));
            Skin(hintPanel.gameObject, "prompt-plate");
            Label(hintPanel, "WASD / arrows   Walk", 0, 0, 320, 32, 18, Ink, TextAnchor.MiddleCenter);
            game.hint = hintPanel.gameObject.AddComponent<CanvasGroup>();
            game.hint.alpha = 0;

            game.memory = Full(ui.transform, "Memory overlay");
            Curtain(game.memory.transform, 0.37f);
            var memory = Panel(game.memory.transform, "Memory card", 620, 129, 574, 463, Night);
            Skin(memory.gameObject, "memory-plate", false);
            Skin(Panel(memory, "Divider", 37, 32, 96, 10, Color.white).gameObject, "divider-rule", false);
            game.memoryLabel = Label(memory, "TICKET", 37, 48, 500, 35, 21, Lilac, TextAnchor.MiddleLeft, true);
            game.memoryText = Label(memory, "", 37, 101, 478, 126, 30, Ink, TextAnchor.UpperLeft);
            game.reactionText = Label(memory, "", 37, 299, 491, 60, 23, Muted, TextAnchor.LowerLeft);
            game.reactionText.fontStyle = FontStyle.Italic;
            var picture = Rect(memory, "Family photo", 347, 108, 185, 147);
            game.memoryPhoto = picture.gameObject.AddComponent<RawImage>();
            game.memoryPhoto.raycastTarget = false;
            game.continueButton = Action(memory, "Continue    E", 37, 382, 500, game.CloseMemory, true);

            game.draftPanel = Rect(memory, "Draft replies", 0, 0, 574, 463).gameObject;
            game.draftPromptText = Label(game.draftPanel.transform, "The reply is still a draft.", 37, 291, 500, 32, 21,
                Lilac, TextAnchor.MiddleLeft, true);
            game.draftButtonA = Action(game.draftPanel.transform, "Draft A", 37, 330, 500, game.ChooseDraftA);
            game.draftButtonB = Action(game.draftPanel.transform, "Draft B", 37, 381, 500, game.ChooseDraftB);
            Link(game.draftButtonA, game.draftButtonB);
            Link(game.draftButtonB, game.draftButtonA);
            game.draftAckText = Label(game.draftPanel.transform, "", 37, 286, 500, 90, 20, Muted, TextAnchor.UpperLeft);
            game.draftPanel.SetActive(false);

            game.pause = Full(ui.transform, "Pause overlay");
            Curtain(game.pause.transform, 0.55f);
            var pausa = Panel(game.pause.transform, "Pause card", 408, 157, 464, 406, Night);
            Skin(pausa.gameObject, "card-plate");
            Label(pausa, "Paused", 38, 32, 385, 76, 49, Ink, TextAnchor.MiddleLeft, true);
            game.resumeButton = Action(pausa, "Resume", 38, 128, 388, game.Resume, true);
            game.pauseAudioText = Action(pausa, "Sound  /  On", 38, 183, 388, game.ToggleAudio).GetComponentInChildren<Text>();
            game.pauseMotionText = Action(pausa, "Motion  /  Full", 38, 230, 388, game.ToggleMotion).GetComponentInChildren<Text>();
            Action(pausa, "Restart journey", 38, 277, 388, game.Begin);
            Action(pausa, "Main menu", 38, 324, 388, game.OpenMenu);

            game.credits = Full(ui.transform, "Credits overlay");
            Curtain(game.credits.transform, 0.66f);
            var credits = Panel(game.credits.transform, "Credits card", 342, 150, 596, 420, Night);
            Skin(credits.gameObject, "card-plate");
            Label(credits, "Credits", 40, 31, 520, 65, 51, Ink, TextAnchor.MiddleLeft, true);
            Label(credits, "Original character design  /  supplied reference\n\nGame and story  /  The Last Train project\nArt and audio  /  original project assets", 42, 131, 510, 153, 22, Muted, TextAnchor.UpperLeft);
            game.backButton = Action(credits, "Back", 40, 332, 516, game.CloseCredits, true);

            game.decision = Full(ui.transform, "Reach out");
            var reach = Panel(game.decision.transform, "Phone action", 432, 552, 416, 116, WithAlpha(Night, 0.94f));
            Skin(reach.gameObject, "prompt-plate");
            game.draftEcho = Label(reach, "", 20, 10, 376, 38, 20, Ink, TextAnchor.MiddleCenter);
            game.reachButton = Action(reach, "Reach out     E", 32, 52, 352, game.ReachOut, true);

            game.ending = Full(ui.transform, "Ending subtitle");
            var subtitle = Panel(game.ending.transform, "Subtitle scrim", 272, 575, 736, 76, WithAlpha(Night, 0.83f));
            Skin(subtitle.gameObject, "prompt-plate");
            game.endingText = Label(subtitle, "", 16, 0, 704, 76, 29, Ink, TextAnchor.MiddleCenter);
            var subtitleShadow = game.endingText.gameObject.AddComponent<Shadow>();
            subtitleShadow.effectColor = Night;
            subtitleShadow.effectDistance = new Vector2(2, -2);

            game.finished = Full(ui.transform, "Ending and replay");
            Curtain(game.finished.transform, 0.95f);
            var epilogue = Panel(game.finished.transform, "End card", 281, 142, 718, 420, Night);
            Skin(epilogue.gameObject, "card-plate");
            Label(epilogue, "The Last Train", 46, 49, 626, 104, 72, Ink, TextAnchor.MiddleCenter, true);
            Label(epilogue, "A journey home", 46, 159, 626, 38, 23, Lilac, TextAnchor.MiddleCenter);
            Label(epilogue, "Character design from the supplied reference\nOriginal carriage, illustration and music", 46, 218, 626, 60, 19, Muted, TextAnchor.MiddleCenter);
            game.replayButton = Action(epilogue, "Replay", 62, 329, 186, game.Begin, true);
            Action(epilogue, "Main menu", 266, 329, 186, game.OpenMenu);
            Action(epilogue, "Credits", 470, 329, 186, game.OpenCredits);

            var veil = Full(ui.transform, "Blackout");
            Curtain(veil.transform, 1);
            game.fade = veil.AddComponent<CanvasGroup>();
            game.fade.alpha = 0;
            game.fade.interactable = false;
            game.fade.blocksRaycasts = false;
            game.epilogue = Full(ui.transform, "Epilogue");
            Curtain(game.epilogue.transform, 1);
            Text finalLine = Label(game.epilogue.transform, "Not everything can wait until tomorrow.", 230, 288, 820, 57, 31, Ink, TextAnchor.MiddleCenter);
            game.epilogueLine = finalLine.gameObject.AddComponent<CanvasGroup>();
            game.epilogueLine.alpha = 0;
            Text finalTitle = Label(game.epilogue.transform, "T H E   L A S T   T R A I N", 230, 366, 820, 48, 24, Lilac, TextAnchor.MiddleCenter);
            game.epilogueTitle = finalTitle.gameObject.AddComponent<CanvasGroup>();
            game.epilogueTitle.alpha = 0;
            game.epilogue.SetActive(false);
            game.decision.SetActive(false);
            game.hud.SetActive(false);
            game.memory.SetActive(false);
            game.pause.SetActive(false);
            game.credits.SetActive(false);
            game.ending.SetActive(false);
            game.finished.SetActive(false);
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

        private static void Link(Button from, Button to)
        {
            var nav = from.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnUp = to;
            nav.selectOnDown = to;
            from.navigation = nav;
        }
    }
}
