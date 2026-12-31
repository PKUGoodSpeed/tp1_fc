using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Tp1Fc.Gameplay;
using Tp1Fc.InputSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Tp1Fc.UI
{
    /// <summary>
    /// M2-01 minimalist dark/pitch-green UI controller:
    /// Main Menu + Pack Picker, Inspecting Decision Bar, Feedback + Overview Toggle, Summary Radar.
    /// </summary>
    public class MinimalHudController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SnapshotGameManager gameManager;
        [SerializeField] private PovCameraRig cameraRig;

        private static readonly Color BgDark = new Color32(11, 18, 32, 232);          // #0B1220
        private static readonly Color CardBg = new Color32(20, 30, 48, 242);          // #141E30
        private static readonly Color PitchGreen = new Color32(16, 185, 129, 255);    // #10B981
        private static readonly Color PitchGreenHover = new Color32(52, 211, 153, 255);
        private static readonly Color WarnAmber = new Color32(245, 158, 11, 255);     // #F59E0B
        private static readonly Color TextPrimary = new Color32(248, 250, 252, 255);    // #F8FAFC
        private static readonly Color TextMuted = new Color32(148, 163, 184, 255);      // #94A3B8

        private Canvas _canvas;
        private GameObject _menuPanel;
        private GameObject _hudRoot;
        private GameObject _decisionBar;
        private GameObject _feedbackPanel;
        private GameObject _summaryPanel;

        private Text _selectedPackLabel;
        private Text _headerText;
        private Text _promptText;
        private Text _feedbackTitle;
        private Text _feedbackDetail;
        private Text _summaryText;
        private RawImage _radarImage;
        private Texture2D _radarTex;

        private readonly List<Button> _optionButtons = new List<Button>();
        private readonly List<Text> _optionLabels = new List<Text>();
        private readonly List<string> _availablePacks = new List<string>();

        private string _selectedPackFile = "mvp_pack_12.json";
        private bool _inMenu = true;
        private bool _overviewToggleState;
        private GamePhase _lastPhase = (GamePhase)(-1);
        private int _lastIndex = -1;

        private void Awake()
        {
            if (gameManager == null) gameManager = FindAnyObjectByType<SnapshotGameManager>();
            if (cameraRig == null) cameraRig = FindAnyObjectByType<PovCameraRig>();

            EnsureEventSystem();
            ScanSnapshotPacks();
            BuildCanvas();
            BuildMainMenu();
            BuildGameplayHud();
            ShowMenu(true);
        }

        private void OnDestroy()
        {
            if (_radarTex != null) Destroy(_radarTex);
        }

        private void Update()
        {
            if (_inMenu || gameManager == null) return;

            var phase = gameManager.CurrentPhase;
            int idx = gameManager.CurrentIndex;
            if (phase != _lastPhase || idx != _lastIndex)
            {
                _lastPhase = phase;
                _lastIndex = idx;
                RefreshPhaseUi();
            }
        }

        private void EnsureEventSystem()
        {
            var existing = FindAnyObjectByType<EventSystem>();
            if (existing == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }
            else if (existing.GetComponent<InputSystemUIInputModule>() == null)
            {
                existing.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }

        private void ScanSnapshotPacks()
        {
            _availablePacks.Clear();
            string dir = Path.Combine(Application.streamingAssetsPath, "Snapshots");
            if (Directory.Exists(dir))
            {
                _availablePacks.AddRange(
                    Directory.GetFiles(dir, "*.json")
                        .Select(Path.GetFileName)
                        .OrderBy(f => f));
            }
            if (_availablePacks.Count > 0 && !_availablePacks.Contains(_selectedPackFile))
            {
                _selectedPackFile = _availablePacks[0];
            }
        }

        private void BuildCanvas()
        {
            var go = new GameObject("T1FC_Canvas");
            go.transform.SetParent(transform, false);

            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
        }

        private void BuildMainMenu()
        {
            _menuPanel = CreatePanel("MainMenuPanel", _canvas.transform, BgDark);
            StretchFull(_menuPanel.GetComponent<RectTransform>());

            var card = CreatePanel("MenuCard", _menuPanel.transform, CardBg);
            var cardRt = card.GetComponent<RectTransform>();
            cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(720, 580);

            var layout = card.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(44, 44, 38, 38);
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CreateText("Title", card.transform, "T+1 FC", 48, FontStyle.Bold, TextPrimary, TextAnchor.MiddleCenter, 62);
            CreateText("Subtitle", card.transform, "First-Person Soccer Scanning & Decision Trainer", 20, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter, 30);
            _selectedPackLabel = CreateText("SelectedPack", card.transform, $"Selected Pack: {_selectedPackFile}", 18, FontStyle.Bold, PitchGreen, TextAnchor.MiddleCenter, 30);

            var listGo = new GameObject("PackList");
            listGo.transform.SetParent(card.transform, false);
            var listLe = listGo.AddComponent<LayoutElement>();
            listLe.preferredHeight = 220;
            listLe.flexibleHeight = 1;

            var listLayout = listGo.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 10;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;

            foreach (var file in _availablePacks)
            {
                string captured = file;
                CreateButton(
                    $"Pack_{captured}",
                    listGo.transform,
                    captured,
                    18,
                    new Color32(30, 41, 59, 255),
                    TextPrimary,
                    50,
                    () =>
                    {
                        _selectedPackFile = captured;
                        _selectedPackLabel.text = $"Selected Pack: {_selectedPackFile}";
                    });
            }

            if (_availablePacks.Count == 0)
            {
                CreateText("EmptyWarn", listGo.transform, "No .json packs in StreamingAssets/Snapshots/", 16, FontStyle.Italic, WarnAmber, TextAnchor.MiddleCenter, 40);
            }

            CreateButton(
                "StartButton",
                card.transform,
                "START SESSION",
                22,
                PitchGreen,
                new Color32(6, 18, 28, 255),
                64,
                StartSelectedPack);
        }

        private void BuildGameplayHud()
        {
            _hudRoot = new GameObject("GameplayHudRoot", typeof(RectTransform));
            _hudRoot.transform.SetParent(_canvas.transform, false);
            StretchFull(_hudRoot.GetComponent<RectTransform>());

            var topBar = CreatePanel("TopBar", _hudRoot.transform, CardBg);
            var topRt = topBar.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0.02f, 0.89f);
            topRt.anchorMax = new Vector2(0.98f, 0.96f);
            topRt.offsetMin = topRt.offsetMax = Vector2.zero;

            var topLayout = topBar.AddComponent<HorizontalLayoutGroup>();
            topLayout.padding = new RectOffset(20, 20, 8, 8);
            topLayout.childAlignment = TextAnchor.MiddleLeft;
            topLayout.childControlWidth = true;
            topLayout.childControlHeight = true;

            _headerText = CreateText("HeaderText", topBar.transform, "", 20, FontStyle.Bold, TextPrimary, TextAnchor.MiddleLeft, 48);
            CreateButton("MenuBtn", topBar.transform, "MENU", 16, new Color32(51, 65, 85, 255), TextPrimary, 44, () => ShowMenu(true))
                .gameObject.AddComponent<LayoutElement>().preferredWidth = 110;

            _decisionBar = CreatePanel("DecisionBar", _hudRoot.transform, CardBg);
            var decRt = _decisionBar.GetComponent<RectTransform>();
            decRt.anchorMin = new Vector2(0.05f, 0.04f);
            decRt.anchorMax = new Vector2(0.95f, 0.28f);
            decRt.offsetMin = decRt.offsetMax = Vector2.zero;

            var decLayout = _decisionBar.AddComponent<VerticalLayoutGroup>();
            decLayout.padding = new RectOffset(24, 24, 16, 16);
            decLayout.spacing = 12;
            decLayout.childAlignment = TextAnchor.UpperCenter;
            decLayout.childControlWidth = true;
            decLayout.childControlHeight = true;
            decLayout.childForceExpandWidth = true;
            decLayout.childForceExpandHeight = false;

            _promptText = CreateText("PromptText", _decisionBar.transform, "Scan shoulders (Drag / Q,E / Left,Right / Z,C) and pick 1-4.", 20, FontStyle.Normal, TextPrimary, TextAnchor.MiddleLeft, 38);

            var gridGo = new GameObject("OptionsGrid", typeof(RectTransform));
            gridGo.transform.SetParent(_decisionBar.transform, false);
            var gridLe = gridGo.AddComponent<LayoutElement>();
            gridLe.preferredHeight = 152;
            gridLe.flexibleHeight = 1;
            var grid = gridGo.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(800, 64);
            grid.spacing = new Vector2(20, 12);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            _optionButtons.Clear();
            _optionLabels.Clear();
            for (int i = 0; i < 4; i++)
            {
                int captured = i;
                var btn = CreateButton(
                    $"Option_{i + 1}",
                    gridGo.transform,
                    "",
                    17,
                    new Color32(30, 41, 59, 255),
                    TextPrimary,
                    62,
                    () => gameManager?.SelectOption(captured));
                _optionButtons.Add(btn);
                _optionLabels.Add(btn.GetComponentInChildren<Text>());
            }

            _feedbackPanel = CreatePanel("FeedbackPanel", _hudRoot.transform, CardBg);
            var fbRt = _feedbackPanel.GetComponent<RectTransform>();
            fbRt.anchorMin = new Vector2(0.22f, 0.16f);
            fbRt.anchorMax = new Vector2(0.78f, 0.80f);
            fbRt.offsetMin = fbRt.offsetMax = Vector2.zero;

            var fbLayout = _feedbackPanel.AddComponent<VerticalLayoutGroup>();
            fbLayout.padding = new RectOffset(32, 32, 28, 28);
            fbLayout.spacing = 16;
            fbLayout.childControlWidth = true;
            fbLayout.childControlHeight = true;
            fbLayout.childForceExpandWidth = true;
            fbLayout.childForceExpandHeight = false;

            _feedbackTitle = CreateText("FeedbackTitle", _feedbackPanel.transform, "", 28, FontStyle.Bold, PitchGreen, TextAnchor.MiddleLeft, 44);
            _feedbackDetail = CreateText("FeedbackDetail", _feedbackPanel.transform, "", 19, FontStyle.Normal, TextPrimary, TextAnchor.UpperLeft, 260);

            var fbBtns = new GameObject("FeedbackActions");
            fbBtns.transform.SetParent(_feedbackPanel.transform, false);
            var fbRow = fbBtns.AddComponent<HorizontalLayoutGroup>();
            fbRow.spacing = 16;
            fbRow.childControlWidth = true;
            fbRow.childControlHeight = true;
            fbRow.childForceExpandWidth = true;

            CreateButton("ToggleOverviewBtn", fbBtns.transform, "TOGGLE OVERVIEW (Tab/V)", 18, new Color32(51, 65, 85, 255), TextPrimary, 56, ToggleCameraView);
            CreateButton("NextBtn", fbBtns.transform, "NEXT SNAPSHOT (Space/Enter)", 18, PitchGreen, new Color32(6, 18, 28, 255), 56, () => gameManager?.NextScenario());

            _summaryPanel = CreatePanel("SummaryPanel", _hudRoot.transform, BgDark);
            StretchFull(_summaryPanel.GetComponent<RectTransform>());

            var sumCard = CreatePanel("SummaryCard", _summaryPanel.transform, CardBg);
            var sumRt = sumCard.GetComponent<RectTransform>();
            sumRt.anchorMin = sumRt.anchorMax = new Vector2(0.5f, 0.5f);
            sumRt.sizeDelta = new Vector2(880, 620);

            var sumLayout = sumCard.AddComponent<VerticalLayoutGroup>();
            sumLayout.padding = new RectOffset(36, 36, 30, 30);
            sumLayout.spacing = 16;
            sumLayout.childControlWidth = true;
            sumLayout.childControlHeight = true;
            sumLayout.childForceExpandWidth = true;
            sumLayout.childForceExpandHeight = false;

            CreateText("SummaryTitle", sumCard.transform, "SESSION RADAR SUMMARY", 34, FontStyle.Bold, PitchGreen, TextAnchor.MiddleCenter, 48);
            _summaryText = CreateText("SummaryText", sumCard.transform, "", 20, FontStyle.Normal, TextPrimary, TextAnchor.MiddleCenter, 90);

            var radarGo = new GameObject("RadarChart");
            radarGo.transform.SetParent(sumCard.transform, false);
            var radarLe = radarGo.AddComponent<LayoutElement>();
            radarLe.preferredHeight = 280;
            _radarImage = radarGo.AddComponent<RawImage>();
            _radarTex = new Texture2D(320, 320, TextureFormat.RGBA32, false);
            _radarImage.texture = _radarTex;

            CreateButton("BackMenuBtn", sumCard.transform, "RETURN TO MENU", 20, PitchGreen, new Color32(6, 18, 28, 255), 58, () => ShowMenu(true));
        }

        public void ShowMenu(bool visible)
        {
            _inMenu = visible;
            if (_menuPanel != null) _menuPanel.SetActive(visible);
            if (_hudRoot != null) _hudRoot.SetActive(!visible);
            if (!visible && gameManager != null)
            {
                _overviewToggleState = false;
                cameraRig?.SetOverviewMode(false);
                _lastPhase = (GamePhase)(-1);
                RefreshPhaseUi();
            }
        }

        private void StartSelectedPack()
        {
            if (gameManager == null) return;
            gameManager.LoadPackFromStreamingAssets(_selectedPackFile);
            gameManager.StartPack();
            ShowMenu(false);
        }

        private void ToggleCameraView()
        {
            if (cameraRig == null) return;
            _overviewToggleState = !_overviewToggleState;
            cameraRig.SetOverviewMode(_overviewToggleState);
        }

        private void RefreshPhaseUi()
        {
            if (gameManager == null || gameManager.LoadedPack == null) return;

            var phase = gameManager.CurrentPhase;
            var scenario = gameManager.CurrentScenario;
            int total = gameManager.LoadedPack.scenarios.Count;
            string packTitle = string.IsNullOrWhiteSpace(gameManager.LoadedPack.title) ? _selectedPackFile : gameManager.LoadedPack.title;

            if (_headerText == null || _decisionBar == null || _feedbackPanel == null || _summaryPanel == null) return;
            _headerText.text = $"{packTitle}   |   [{gameManager.CurrentIndex + 1}/{total}] {phase}";

            _decisionBar.SetActive(phase == GamePhase.Inspecting);
            _feedbackPanel.SetActive(phase == GamePhase.Feedback);
            _summaryPanel.SetActive(phase == GamePhase.Summary);

            if (phase == GamePhase.Inspecting && scenario != null)
            {
                _overviewToggleState = false;
                cameraRig?.SetOverviewMode(false);

                _promptText.text = $"{scenario.title} — {scenario.context}   (Drag / Q,E / Arrows / Z,C to scan, 1-4 to pick)";
                for (int i = 0; i < _optionButtons.Count; i++)
                {
                    bool active = scenario.options != null && i < scenario.options.Count;
                    _optionButtons[i].gameObject.SetActive(active);
                    if (active)
                    {
                        var opt = scenario.options[i];
                        _optionLabels[i].text = $"{i + 1}. {opt.label}  [{opt.touchFoot} | {opt.riskLevel}]";
                    }
                }
            }
            else if (phase == GamePhase.Feedback && scenario != null)
            {
                var b = gameManager.LastBreakdown;
                var sb = new StringBuilder();
                sb.AppendLine($"Scan: {b.scanScore:F1}  |  Decision: {b.decisionScore:F1}  |  Tempo: {b.tempoScore:F1}  |  Total: {b.totalScore:F1}");
                if (b.blindPassPenaltyApplied) sb.AppendLine("Note: Blind-pass penalty applied (<50% scan).");
                if (scenario.options != null && scenario.options.Count > 0)
                {
                    var best = scenario.options.OrderByDescending(o => o.decisionScore).First();
                    sb.AppendLine($"Key Note: {best.explanation}");
                }
                sb.AppendLine("Use Toggle Overview to inspect missed defenders or open lanes.");

                _feedbackTitle.text = $"Review: {scenario.title}  ({b.totalScore:F0} pts)";
                _feedbackTitle.color = b.totalScore >= 80f ? PitchGreen : (b.totalScore >= 55f ? WarnAmber : new Color32(239, 68, 68, 255));
                _feedbackDetail.text = sb.ToString();
            }
            else if (phase == GamePhase.Summary)
            {
                var r = gameManager.RadarSummary;
                _summaryText.text =
                    $"Scan: {r.scanScore:F1}   |   Decision: {r.decisionScore:F1}   |   Tempo: {r.tempoScore:F1}   |   Overall: {r.overallScore:F1}";
                DrawRadarTexture(r.scanScore / 100f, r.decisionScore / 100f, r.tempoScore / 100f);
            }
        }

        private void DrawRadarTexture(float scanNorm, float decNorm, float tempoNorm)
        {
            int w = _radarTex.width;
            int h = _radarTex.height;
            var pixels = new Color32[w * h];
            Color32 bg = new Color32(15, 23, 42, 255);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            Vector2 center = new Vector2(w * 0.5f, h * 0.48f);
            float radius = w * 0.38f;
            float[] angles = { 90f * Mathf.Deg2Rad, 210f * Mathf.Deg2Rad, 330f * Mathf.Deg2Rad };
            float[] vals = { Mathf.Clamp01(scanNorm), Mathf.Clamp01(decNorm), Mathf.Clamp01(tempoNorm) };

            Vector2[] outer = new Vector2[3];
            Vector2[] inner = new Vector2[3];
            for (int i = 0; i < 3; i++)
            {
                Vector2 dir = new Vector2(Mathf.Cos(angles[i]), Mathf.Sin(angles[i]));
                outer[i] = center + dir * radius;
                inner[i] = center + dir * (radius * Mathf.Max(0.08f, vals[i]));
            }

            // Fill inner triangle with translucent PitchGreen
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (PointInTriangle(new Vector2(x, y), inner[0], inner[1], inner[2]))
                    {
                        pixels[y * w + x] = new Color32(16, 185, 129, 95);
                    }
                }
            }

            // Draw concentric grid rings (33%, 66%, 100%)
            float[] rings = { 0.33f, 0.66f, 1.0f };
            Color32 gridCol = new Color32(51, 65, 85, 255);
            foreach (float r in rings)
            {
                for (int i = 0; i < 3; i++)
                {
                    int n = (i + 1) % 3;
                    Vector2 a = Vector2.Lerp(center, outer[i], r);
                    Vector2 b = Vector2.Lerp(center, outer[n], r);
                    DrawLine(pixels, w, h, a, b, gridCol);
                }
            }

            // Spokes
            for (int i = 0; i < 3; i++)
            {
                DrawLine(pixels, w, h, center, outer[i], gridCol);
            }

            // Bold green border for player stats
            for (int i = 0; i < 3; i++)
            {
                int n = (i + 1) % 3;
                DrawLineThick(pixels, w, h, inner[i], inner[n], PitchGreen, 1);
            }

            _radarTex.SetPixels32(pixels);
            _radarTex.Apply();
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(hasNeg && hasPos);
        }

        private static void DrawLineThick(Color32[] px, int w, int h, Vector2 a, Vector2 b, Color32 col, int r)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f);
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : (float)i / steps;
                int cx = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t));
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int x = cx + dx;
                        int y = cy + dy;
                        if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = col;
                    }
                }
            }
        }

        private static void DrawLine(Color32[] px, int w, int h, Vector2 a, Vector2 b, Color32 col)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f);
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : (float)i / steps;
                int x = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t));
                if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = col;
            }
        }

        private static GameObject CreatePanel(string name, Transform parent, Color bg)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bg;
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor align, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;

            var txt = go.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            return txt;
        }

        private static Button CreateButton(string name, Transform parent, string label, int fontSize, Color bg, Color textColor, float height, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;

            var img = go.AddComponent<Image>();
            img.color = bg;

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = bg == PitchGreen ? PitchGreenHover : new Color(1.15f, 1.15f, 1.15f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            var txtGo = new GameObject("Label");
            txtGo.transform.SetParent(go.transform, false);
            var txt = txtGo.AddComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = label;
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.color = textColor;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            StretchFull(txt.rectTransform);

            return btn;
        }
    }
}
