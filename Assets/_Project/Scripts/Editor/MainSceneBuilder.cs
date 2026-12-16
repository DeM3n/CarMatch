using System.IO;
using CarMatch.Gameplay;
using CarMatch.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CarMatch.Editor
{
    public static class MainSceneBuilder
    {
        public const string MainScenePath = "Assets/_Project/Scenes/Main.unity";

        [MenuItem("Tools/Car Match/Build Main Scene")]
        public static void BuildMainScene()
        {
            string dir = Path.GetDirectoryName(MainScenePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // 1. Main Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = VisualPalette.BackgroundColor;
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            // 2. EventSystem with New Input System UI Module (WebGL + Desktop + Mobile safe)
            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystemGo.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            // 3. Root Canvas (1080x1920 Portrait responsive)
            var canvasGo = new GameObject("GameCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Full background fill
            var bg = CreatePanel("Background", canvasGo.transform, VisualPalette.BackgroundColor);
            Stretch(bg, 0f);

            // Safe content column (clamped to portrait aspect on wide desktop browsers)
            var safeArea = new GameObject("SafeContent", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(canvasGo.transform, false);
            safeArea.anchorMin = new Vector2(0.5f, 0f);
            safeArea.anchorMax = new Vector2(0.5f, 1f);
            safeArea.pivot = new Vector2(0.5f, 0.5f);
            safeArea.sizeDelta = new Vector2(1040f, 0f);
            safeArea.anchoredPosition = Vector2.zero;

            // 4. Compact Top Bar (HUD) to maximize vertical gameplay space
            var topBar = CreatePanel("TopBar", safeArea, new Color(0.11f, 0.14f, 0.20f, 0.98f));
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.anchoredPosition = new Vector2(0f, -10f);
            topBar.sizeDelta = new Vector2(-24f, 96f);

            Button levelsBtn = CreateButton("LevelsButton", topBar, "LEVELS", font, new Color(0.20f, 0.27f, 0.38f, 1f), 22);
            var levelsBtnRect = levelsBtn.GetComponent<RectTransform>();
            levelsBtnRect.anchorMin = new Vector2(0f, 0.5f);
            levelsBtnRect.anchorMax = new Vector2(0f, 0.5f);
            levelsBtnRect.pivot = new Vector2(0f, 0.5f);
            levelsBtnRect.anchoredPosition = new Vector2(16f, 0f);
            levelsBtnRect.sizeDelta = new Vector2(148f, 62f);

            Button restartBtn = CreateButton("RestartButton", topBar, "RESTART", font, new Color(0.75f, 0.30f, 0.24f, 1f), 22);
            var restartBtnRect = restartBtn.GetComponent<RectTransform>();
            restartBtnRect.anchorMin = new Vector2(1f, 0.5f);
            restartBtnRect.anchorMax = new Vector2(1f, 0.5f);
            restartBtnRect.pivot = new Vector2(1f, 0.5f);
            restartBtnRect.anchoredPosition = new Vector2(-16f, 0f);
            restartBtnRect.sizeDelta = new Vector2(148f, 62f);

            Text levelTitleText = CreateText("LevelTitle", topBar, "LEVEL 1", font, 28, Color.white);
            levelTitleText.rectTransform.anchorMin = new Vector2(0.20f, 0.44f);
            levelTitleText.rectTransform.anchorMax = new Vector2(0.80f, 0.96f);
            levelTitleText.rectTransform.offsetMin = Vector2.zero;
            levelTitleText.rectTransform.offsetMax = Vector2.zero;

            Text remainingCarsText = CreateText("RemainingCars", topBar, "CARS: 12", font, 20, new Color(0.60f, 0.80f, 1f, 1f));
            remainingCarsText.rectTransform.anchorMin = new Vector2(0.20f, 0.04f);
            remainingCarsText.rectTransform.anchorMax = new Vector2(0.80f, 0.46f);
            remainingCarsText.rectTransform.offsetMin = Vector2.zero;
            remainingCarsText.rectTransform.offsetMax = Vector2.zero;

            // 5. Center Board Area (expanded to maximize gameplay space)
            var boardViewport = new GameObject("BoardViewport", typeof(RectTransform)).GetComponent<RectTransform>();
            boardViewport.SetParent(safeArea, false);
            boardViewport.anchorMin = new Vector2(0f, 0f);
            boardViewport.anchorMax = new Vector2(1f, 1f);
            boardViewport.offsetMin = new Vector2(16f, 204f);
            boardViewport.offsetMax = new Vector2(-16f, -120f);

            // 6. Compact Bottom Holding Tray Area
            var trayPanel = CreatePanel("TrayPanel", safeArea, VisualPalette.TrayPanelColor);
            trayPanel.anchorMin = new Vector2(0f, 0f);
            trayPanel.anchorMax = new Vector2(1f, 0f);
            trayPanel.pivot = new Vector2(0.5f, 0f);
            trayPanel.anchoredPosition = new Vector2(0f, 20f);
            trayPanel.sizeDelta = new Vector2(-24f, 168f);

            var trayTitle = CreateText("TrayLabel", trayPanel, "HOLDING TRAY  (MATCH 3)", font, 16, new Color(0.70f, 0.76f, 0.85f, 0.82f));
            trayTitle.rectTransform.anchorMin = new Vector2(0f, 0.78f);
            trayTitle.rectTransform.anchorMax = new Vector2(1f, 0.96f);
            trayTitle.rectTransform.offsetMin = Vector2.zero;
            trayTitle.rectTransform.offsetMax = Vector2.zero;

            var slotsContainer = new GameObject("SlotsContainer", typeof(RectTransform)).GetComponent<RectTransform>();
            slotsContainer.SetParent(trayPanel, false);
            slotsContainer.anchorMin = new Vector2(0f, 0.06f);
            slotsContainer.anchorMax = new Vector2(1f, 0.76f);
            slotsContainer.offsetMin = new Vector2(20f, 0f);
            slotsContainer.offsetMax = new Vector2(-20f, 0f);

            var dangerBorderGo = new GameObject("DangerBorder", typeof(RectTransform), typeof(Image));
            dangerBorderGo.transform.SetParent(trayPanel, false);
            var dangerBorderRect = dangerBorderGo.GetComponent<RectTransform>();
            Stretch(dangerBorderRect, -4f);
            var dangerBorderImg = dangerBorderGo.GetComponent<Image>();
            dangerBorderImg.color = VisualPalette.TrayDangerColor;
            dangerBorderImg.raycastTarget = false;
            dangerBorderImg.enabled = false;

            // Keep DangerBorder as an outline frame behind slots using Outline effect
            var trayOutline = trayPanel.gameObject.AddComponent<Outline>();
            trayOutline.effectColor = new Color(1f, 1f, 1f, 0.08f);
            trayOutline.effectDistance = new Vector2(3f, -3f);
            dangerBorderImg.fillCenter = false;
            dangerBorderGo.transform.SetAsFirstSibling();

            // 7. Animation Layer (above board and tray)
            var animLayer = new GameObject("AnimationLayer", typeof(RectTransform)).GetComponent<RectTransform>();
            animLayer.SetParent(canvasGo.transform, false);
            Stretch(animLayer, 0f);

            // 8. Level Select Overlay
            var levelSelectOverlay = CreatePanel("LevelSelectOverlay", canvasGo.transform, new Color(0.03f, 0.05f, 0.08f, 0.86f));
            Stretch(levelSelectOverlay, 0f);
            levelSelectOverlay.GetComponent<Image>().raycastTarget = true;

            var levelCard = CreatePanel("LevelCard", levelSelectOverlay, new Color(0.13f, 0.17f, 0.24f, 1f));
            levelCard.sizeDelta = new Vector2(860f, 1080f);

            var lsTitle = CreateText("Title", levelCard, "SELECT LEVEL", font, 42, Color.white);
            lsTitle.rectTransform.anchorMin = new Vector2(0f, 0.87f);
            lsTitle.rectTransform.anchorMax = new Vector2(1f, 0.97f);
            lsTitle.rectTransform.offsetMin = Vector2.zero;
            lsTitle.rectTransform.offsetMax = Vector2.zero;

            var listGo = new GameObject("LevelList", typeof(RectTransform), typeof(VerticalLayoutGroup));
            listGo.transform.SetParent(levelCard, false);
            var listRect = listGo.GetComponent<RectTransform>();
            listRect.anchorMin = new Vector2(0.07f, 0.16f);
            listRect.anchorMax = new Vector2(0.93f, 0.85f);
            listRect.offsetMin = Vector2.zero;
            listRect.offsetMax = Vector2.zero;
            var vlg = listGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 18f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Button closeLsBtn = CreateButton("CloseButton", levelCard, "CLOSE", font, new Color(0.28f, 0.34f, 0.44f, 1f), 30);
            var closeLsRect = closeLsBtn.GetComponent<RectTransform>();
            closeLsRect.anchorMin = new Vector2(0.5f, 0f);
            closeLsRect.anchorMax = new Vector2(0.5f, 0f);
            closeLsRect.pivot = new Vector2(0.5f, 0f);
            closeLsRect.anchoredPosition = new Vector2(0f, 36f);
            closeLsRect.sizeDelta = new Vector2(320f, 90f);

            levelSelectOverlay.gameObject.SetActive(false);

            // 9. Result Popup Overlay (Win / Lose)
            var resultOverlay = CreatePanel("ResultOverlay", canvasGo.transform, new Color(0.03f, 0.05f, 0.08f, 0.86f));
            Stretch(resultOverlay, 0f);
            resultOverlay.GetComponent<Image>().raycastTarget = true;

            var resultCard = CreatePanel("ResultCard", resultOverlay, new Color(0.13f, 0.17f, 0.24f, 1f));
            resultCard.sizeDelta = new Vector2(820f, 640f);

            Text resultTitle = CreateText("ResultTitle", resultCard, "LEVEL COMPLETE!", font, 52, Color.white);
            resultTitle.rectTransform.anchorMin = new Vector2(0.06f, 0.68f);
            resultTitle.rectTransform.anchorMax = new Vector2(0.94f, 0.90f);
            resultTitle.rectTransform.offsetMin = Vector2.zero;
            resultTitle.rectTransform.offsetMax = Vector2.zero;

            Text resultSubtitle = CreateText("ResultSubtitle", resultCard, "All cars matched!", font, 30, new Color(0.80f, 0.85f, 0.92f, 1f));
            resultSubtitle.rectTransform.anchorMin = new Vector2(0.08f, 0.44f);
            resultSubtitle.rectTransform.anchorMax = new Vector2(0.92f, 0.68f);
            resultSubtitle.rectTransform.offsetMin = Vector2.zero;
            resultSubtitle.rectTransform.offsetMax = Vector2.zero;

            Button primaryBtn = CreateButton("PrimaryButton", resultCard, "NEXT LEVEL", font, new Color(0.16f, 0.68f, 0.40f, 1f), 32);
            var primaryRect = primaryBtn.GetComponent<RectTransform>();
            primaryRect.anchorMin = new Vector2(0.5f, 0f);
            primaryRect.anchorMax = new Vector2(0.5f, 0f);
            primaryRect.pivot = new Vector2(0.5f, 0f);
            primaryRect.anchoredPosition = new Vector2(0f, 150f);
            primaryRect.sizeDelta = new Vector2(460f, 100f);

            Button secondaryBtn = CreateButton("SecondaryButton", resultCard, "REPLAY", font, new Color(0.24f, 0.31f, 0.42f, 1f), 28);
            var secondaryRect = secondaryBtn.GetComponent<RectTransform>();
            secondaryRect.anchorMin = new Vector2(0.5f, 0f);
            secondaryRect.anchorMax = new Vector2(0.5f, 0f);
            secondaryRect.pivot = new Vector2(0.5f, 0f);
            secondaryRect.anchoredPosition = new Vector2(0f, 36f);
            secondaryRect.sizeDelta = new Vector2(360f, 84f);

            resultOverlay.gameObject.SetActive(false);

            // 10. Controllers & Wiring
            var controllersGo = new GameObject("GameControllers");
            var boardView = controllersGo.AddComponent<BoardView>();
            boardView.ConfigureReferences(boardViewport);

            var trayView = controllersGo.AddComponent<TrayView>();
            trayView.ConfigureReferences(trayPanel, slotsContainer, dangerBorderImg);

            var hud = controllersGo.AddComponent<GameHUD>();
            hud.ConfigureReferences(
                levelTitleText,
                remainingCarsText,
                levelsBtn,
                restartBtn,
                resultOverlay.gameObject,
                resultTitle,
                resultSubtitle,
                primaryBtn,
                primaryBtn.GetComponentInChildren<Text>(),
                secondaryBtn,
                secondaryBtn.GetComponentInChildren<Text>(),
                levelSelectOverlay.gameObject,
                listRect,
                closeLsBtn);

            var gameManager = controllersGo.AddComponent<GameManager>();
            gameManager.ConfigureReferences(boardView, trayView, hud, animLayer);

            EditorSceneManager.SaveScene(scene, MainScenePath);

            // Register Main.unity as Scene 0 in Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            AssetDatabase.Refresh();
            Debug.Log($"[CarMatch] Built and saved '{MainScenePath}' and registered it in Build Settings.");
        }

        private static RectTransform CreatePanel(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);

            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rect;
        }

        private static Text CreateText(string name, Transform parent, string content, Font font, int fontSize, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = color;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateButton(string name, Transform parent, string label, Font font, Color bgColor, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateText("Text", go.transform, label, font, fontSize, Color.white);
            Stretch(txt.rectTransform, 6f);
            return btn;
        }

        private static void Stretch(RectTransform rect, float padding)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }
    }
}
