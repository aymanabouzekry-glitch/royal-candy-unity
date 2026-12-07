// Royal Candy — all UI is built at runtime under the scene Canvas.
// Arabic UI: legacy Text has no Arabic shaping, so every string goes
// through ArabicText.Fix() (presentation forms + RTL reorder). For a
// nicer Arabic font, drop a Cairo TTF into Assets/Fonts and assign it to
// the `arabicFont` field in the inspector; otherwise the shared
// FontHelper (Unity 6 safe built-in font) is used.
// HUD: huge moves number, goal pill, live star meter, lives heart with
// "next life in mm:ss". Win: banner -> conversion -> stars one by one ->
// score count-up -> confetti. Lose: +5 moves offer, retry costs 1 life.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class UIManager : MonoBehaviour
    {
        public Font arabicFont;

        private Canvas _canvas;
        private GameObject _menuPanel, _mapPanel, _gamePanel, _introPanel,
            _winPanel, _losePanel, _settingsPanel, _shopPanel, _howToPanel, _wheelPanel;
        private Text _menuCoinsText, _menuLivesText, _mapLivesText,
            _hudLevelText, _hudScoreText, _hudMovesText, _hudGoalText, _hudCoinsText,
            _hudLivesText, _winText, _winScoreText, _winCoinsText, _loseText, _loseLivesText,
            _toastText, _mapChapterText, _bannerText, _praiseText,
            _introTitleText, _introGoalText, _introMovesText, _introTipText, _introDiffText,
            _wheelResultText, _shopCoinsText;
        private Text _musicToggleText, _sfxToggleText, _voiceToggleText, _vibToggleText,
            _animToggleText;
        private Text[] _winStarTexts = new Text[3];
        private Text[] _meterStarTexts = new Text[3];
        private RectTransform _starFillRt;
        private Transform _levelContent;
        private RectTransform _boardRoot;
        private Button _introColourBombButton;
        private Text _introColourBombLabel;
        private GameObject _introSkipButton;
        private Button _wheelSpinButton;
        private Coroutine _toastRoutine;
        private Coroutine _bannerRoutine;
        private Coroutine _praiseRoutine;
        private Action _introPlayAction;
        private readonly Dictionary<string, Text> _boosterLabels = new Dictionary<string, Text>();
        private readonly Dictionary<string, Button> _boosterButtons = new Dictionary<string, Button>();

        private GameManager _game;
        private AudioManager _audio;

        private void Awake()
        {
            EnsureCanvas();
            _game = FindAnyObjectByType<GameManager>();
            _audio = FindAnyObjectByType<AudioManager>();
            // BuildUI must never take the whole game down: if any panel
            // fails, log it and still show whatever was built.
            try { BuildUI(); }
            catch (System.Exception e) { Debug.LogWarning("[UIManager] BuildUI failed partway: " + e.Message); }
            try { ApplyTheme(); } catch (System.Exception) { }
            try { ShowMenu(); } catch (System.Exception e) { Debug.LogWarning("[UIManager] ShowMenu failed: " + e.Message); }
            StartCoroutine(LivesTicker());
        }

        // The scene ships with only a camera and GameRoot: the Canvas and
        // EventSystem are created here at runtime if they do not exist yet.
        private void EnsureCanvas()
        {
            _canvas = FindAnyObjectByType<Canvas>();
            if (_canvas == null)
            {
                var canvasObj = new GameObject("Canvas");
                _canvas = canvasObj.AddComponent<Canvas>();
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(720, 1280);
                scaler.matchWidthOrHeight = 0.5f;
                canvasObj.AddComponent<GraphicRaycaster>();
            }
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
            }
        }

        public RectTransform BoardRoot => _boardRoot;

        // ---------------- UI construction helpers ----------------

        private GameObject CreatePanel(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = ThemeManager.Current.Panel;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            AddGoldFrame(go);
            return go;
        }

        // Thin gold frame around a panel: four edge bars, royal-golden look.
        private void AddGoldFrame(GameObject panel)
        {
            Color gold = ThemeManager.Current.Accent;
            float t = 6f;
            AddFrameBar(panel, "GoldFrameTop", gold,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -t), new Vector2(0, 0));
            AddFrameBar(panel, "GoldFrameBottom", gold,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(0, 0), new Vector2(0, t));
            AddFrameBar(panel, "GoldFrameLeft", gold,
                new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(0, 0), new Vector2(t, 0));
            AddFrameBar(panel, "GoldFrameRight", gold,
                new Vector2(1, 0), new Vector2(1, 1),
                new Vector2(-t, 0), new Vector2(0, 0));
        }

        private void AddFrameBar(GameObject parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var bar = new GameObject(name);
            bar.transform.SetParent(parent.transform, false);
            var img = bar.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            var rt = bar.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static Font ResolveFont(Font arabicFont)
        {
            // Unity 6: the old built-in font name THROWS instead of
            // returning null. Only FontHelper (try/catch) may resolve
            // a built-in font.
            if (arabicFont != null) return arabicFont;
            return FontHelper.DefaultFont;
        }

        private Text CreateText(string name, Transform parent, string content,
            int fontSize, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.text = ArabicText.Fix(content);
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = anchor;
            try { txt.font = ResolveFont(arabicFont); } catch (System.Exception) { }
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(600, 80);
            return txt;
        }

        private Button CreateButton(string name, Transform parent, string label,
            Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = ThemeManager.Current.Accent;
            // Dark-gold edge around the gold button (Outline on a filled
            // rect draws a slightly larger copy behind it = a border).
            var outline = go.AddComponent<Outline>();
            outline.effectColor = JewelData.GoldDark;
            outline.effectDistance = new Vector2(3f, -3f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            // Dark text on gold buttons, so labels stay readable.
            var labelTxt = CreateText(name + "Label", go.transform, label, 30,
                ThemeManager.Current.ButtonText);
            labelTxt.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            labelTxt.GetComponent<RectTransform>().anchorMax = Vector2.one;
            labelTxt.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
            return btn;
        }

        private void BuildUI()
        {
            // Background: near-black palace.
            var bg = new GameObject("Background");
            bg.transform.SetParent(_canvas.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = ThemeManager.Current.Background;
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bg.transform.SetAsFirstSibling();

            _menuPanel = CreatePanel("MainMenuPanel", _canvas.transform);
            _mapPanel = CreatePanel("LevelMapPanel", _canvas.transform);
            _gamePanel = CreatePanel("GamePanel", _canvas.transform);
            _introPanel = CreatePanel("LevelIntroPanel", _canvas.transform);
            _winPanel = CreatePanel("WinPanel", _canvas.transform);
            _losePanel = CreatePanel("LosePanel", _canvas.transform);
            _settingsPanel = CreatePanel("SettingsPanel", _canvas.transform);
            _shopPanel = CreatePanel("ShopPanel", _canvas.transform);
            _howToPanel = CreatePanel("HowToPanel", _canvas.transform);
            _wheelPanel = CreatePanel("WheelPanel", _canvas.transform);

            BuildMenu();
            BuildMap();
            BuildGame();
            BuildIntro();
            BuildWinLose();
            BuildSettings();
            BuildShop();
            BuildHowTo();
            BuildWheel();

            // Hand the freshly built board container to BoardManager.
            // Its Awake() ran before this UI existed, so it could not find it.
            var board = FindAnyObjectByType<BoardManager>();
            if (board != null) board.SetBoardRoot(_boardRoot);

            // Toast (always on top).
            _toastText = CreateText("ToastText", _canvas.transform, "", 34,
                ThemeManager.Current.Accent);
            _toastText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -420);
            _toastText.gameObject.SetActive(false);

            // Big centre banner (win beats, level announcements).
            _bannerText = CreateText("BannerText", _canvas.transform, "", 56,
                JewelData.GoldLight);
            _bannerText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 100);
            _bannerText.gameObject.SetActive(false);

            // Praise word (big, centre, pops then fades).
            _praiseText = CreateText("PraiseText", _canvas.transform, "", 72,
                JewelData.GoldLight);
            _praiseText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 220);
            _praiseText.gameObject.SetActive(false);
        }

        private void BuildMenu()
        {
            var title = CreateText("TitleText", _menuPanel.transform, "الحلوى الملكية",
                72, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 420);
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = JewelData.GoldDark;
            titleOutline.effectDistance = new Vector2(2f, -2f);
            var sub = CreateText("SubtitleText", _menuPanel.transform,
                "طابق 3 جواهر ملكية واكسب النجوم", 30, Color.white);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 340);

            CreateButton("PlayButton", _menuPanel.transform, "العب",
                new Vector2(0, 180), new Vector2(320, 100),
                () => { _audio?.PlayClick(); ShowMap(); });
            CreateButton("ShopButton", _menuPanel.transform, "المتجر",
                new Vector2(0, 70), new Vector2(320, 90),
                () => { _audio?.PlayClick(); ShowShop(); });
            CreateButton("SettingsButton", _menuPanel.transform, "الإعدادات",
                new Vector2(0, -40), new Vector2(320, 90),
                () => { _audio?.PlayClick(); ShowSettings(); });
            CreateButton("DailyButton", _menuPanel.transform, "المكافأة اليومية +100",
                new Vector2(0, -150), new Vector2(380, 90),
                () => { ClaimDaily(); });
            CreateButton("WheelButton", _menuPanel.transform, "عجلة الحظ اليومية",
                new Vector2(0, -260), new Vector2(380, 90),
                () => { _audio?.PlayClick(); ShowWheel(); });
            CreateButton("HowToButton", _menuPanel.transform, "كيف تلعب؟",
                new Vector2(0, -370), new Vector2(320, 90),
                () => { _audio?.PlayClick(); ShowHowToPlay(); });

            _menuCoinsText = CreateText("MenuCoinsText", _menuPanel.transform, "", 32, Color.white);
            _menuCoinsText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -470);
            _menuLivesText = CreateText("MenuLivesText", _menuPanel.transform, "", 32, Color.white);
            _menuLivesText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -530);
        }

        private void BuildMap()
        {
            var title = CreateText("MapTitle", _mapPanel.transform, "خريطة المستويات",
                48, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 480);
            _mapChapterText = CreateText("ChapterText", _mapPanel.transform, "", 32, Color.white);
            _mapChapterText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 420);
            _mapLivesText = CreateText("MapLivesText", _mapPanel.transform, "", 30, Color.white);
            _mapLivesText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 370);

            // Winding-path scroll view: viewport (masked) + tall content.
            var scrollObj = new GameObject("MapScroll");
            scrollObj.transform.SetParent(_mapPanel.transform, false);
            var scrollRt = scrollObj.AddComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
            scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
            scrollRt.anchoredPosition = new Vector2(0, -30);
            scrollRt.sizeDelta = new Vector2(680, 620);
            var scroll = scrollObj.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            var viewportObj = new GameObject("Viewport");
            viewportObj.transform.SetParent(scrollObj.transform, false);
            var viewportImg = viewportObj.AddComponent<Image>();
            viewportImg.color = new Color(0, 0, 0, 0);
            viewportObj.AddComponent<Mask>().showMaskGraphic = false;
            var viewportRt = viewportObj.GetComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero; viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = Vector2.zero; viewportRt.offsetMax = Vector2.zero;
            scroll.viewport = viewportRt;

            var contentObj = new GameObject("LevelContent");
            contentObj.transform.SetParent(viewportObj.transform, false);
            var contentRt = contentObj.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0.5f, 1f);
            contentRt.anchorMax = new Vector2(0.5f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(680, 2000);
            scroll.content = contentRt;
            _levelContent = contentObj.transform;

            CreateButton("PrevChapterButton", _mapPanel.transform, "السابق",
                new Vector2(-170, -400), new Vector2(180, 80),
                () => FindAnyObjectByType<LevelMapUI>()?.ChangeChapter(-1));
            CreateButton("NextChapterButton", _mapPanel.transform, "التالي",
                new Vector2(170, -400), new Vector2(180, 80),
                () => FindAnyObjectByType<LevelMapUI>()?.ChangeChapter(1));
            CreateButton("JumpButton", _mapPanel.transform, "مستواي الحالي",
                new Vector2(0, -500), new Vector2(320, 80),
                () => FindAnyObjectByType<LevelMapUI>()?.JumpToCurrent());
            CreateButton("MapBackButton", _mapPanel.transform, "رجوع",
                new Vector2(0, -590), new Vector2(240, 70),
                () => { _audio?.PlayClick(); ShowMenu(); });
        }

        private void BuildGame()
        {
            _hudLevelText = CreateText("HudLevelText", _gamePanel.transform, "", 32, Color.white);
            _hudLevelText.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180, 560);
            _hudScoreText = CreateText("HudScoreText", _gamePanel.transform, "", 32, Color.white);
            _hudScoreText.GetComponent<RectTransform>().anchoredPosition = new Vector2(180, 560);
            _hudLivesText = CreateText("HudLivesText", _gamePanel.transform, "", 28, Color.white);
            _hudLivesText.GetComponent<RectTransform>().anchoredPosition = new Vector2(180, 510);
            // Huge moves number.
            _hudMovesText = CreateText("HudMovesText", _gamePanel.transform, "", 64, JewelData.GoldLight);
            _hudMovesText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 500);
            _hudMovesText.GetComponent<RectTransform>().sizeDelta = new Vector2(300, 100);

            // Goal pill.
            var pillObj = new GameObject("GoalPill");
            pillObj.transform.SetParent(_gamePanel.transform, false);
            var pillImg = pillObj.AddComponent<Image>();
            pillImg.color = ThemeManager.Current.Panel;
            var pillOutline = pillObj.AddComponent<Outline>();
            pillOutline.effectColor = ThemeManager.Current.Accent;
            pillOutline.effectDistance = new Vector2(2f, -2f);
            var pillRt = pillObj.GetComponent<RectTransform>();
            pillRt.anchorMin = new Vector2(0.5f, 0.5f);
            pillRt.anchorMax = new Vector2(0.5f, 0.5f);
            pillRt.anchoredPosition = new Vector2(0, 430);
            pillRt.sizeDelta = new Vector2(560, 64);
            _hudGoalText = CreateText("HudGoalText", pillObj.transform, "", 28, Color.white);
            _hudGoalText.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            _hudGoalText.GetComponent<RectTransform>().anchorMax = Vector2.one;
            _hudGoalText.GetComponent<RectTransform>().sizeDelta = Vector2.zero;

            // Live star meter: thin bar + 3 star markers.
            var meterBg = new GameObject("StarMeterBg");
            meterBg.transform.SetParent(_gamePanel.transform, false);
            var meterBgImg = meterBg.AddComponent<Image>();
            meterBgImg.color = new Color(1, 1, 1, 0.2f);
            var meterBgRt = meterBg.GetComponent<RectTransform>();
            meterBgRt.anchorMin = new Vector2(0.5f, 0.5f);
            meterBgRt.anchorMax = new Vector2(0.5f, 0.5f);
            meterBgRt.anchoredPosition = new Vector2(0, 385);
            meterBgRt.sizeDelta = new Vector2(460, 22);
            var fillObj = new GameObject("StarMeterFill");
            fillObj.transform.SetParent(meterBg.transform, false);
            var fillImg = fillObj.AddComponent<Image>();
            fillImg.color = JewelData.GoldLight;
            _starFillRt = fillObj.GetComponent<RectTransform>();
            _starFillRt.anchorMin = new Vector2(0, 0.5f);
            _starFillRt.anchorMax = new Vector2(0, 0.5f);
            _starFillRt.pivot = new Vector2(0, 0.5f);
            _starFillRt.anchoredPosition = Vector2.zero;
            _starFillRt.sizeDelta = new Vector2(0, 22);
            for (int i = 0; i < 3; i++)
            {
                var star = CreateText("MeterStar" + i, _gamePanel.transform, "★", 30,
                    new Color(1, 1, 1, 0.4f));
                star.GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-230 + (i + 1) * 460f / 4f + 40f * (i - 1), 385);
                star.GetComponent<RectTransform>().sizeDelta = new Vector2(50, 50);
                _meterStarTexts[i] = star;
            }

            _hudCoinsText = CreateText("HudCoinsText", _gamePanel.transform, "", 28, Color.white);
            _hudCoinsText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -560);

            // Board container (square, centred).
            var boardObj = new GameObject("BoardRoot");
            boardObj.transform.SetParent(_gamePanel.transform, false);
            _boardRoot = boardObj.AddComponent<RectTransform>();
            _boardRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _boardRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _boardRoot.anchoredPosition = new Vector2(0, -40);
            _boardRoot.sizeDelta = new Vector2(640, 640);

            // Booster buttons (row 1 + row 2). Labels carry the owned count
            // and are disabled when the booster cannot affect this level.
            AddBoosterButton(BoosterManager.HammerId, "مطرقة", new Vector2(-240, -440), new Vector2(140, 70));
            AddBoosterButton(BoosterManager.BombId, "قنبلة", new Vector2(-80, -440), new Vector2(140, 70));
            AddBoosterButton(BoosterManager.ShuffleId, "خلط", new Vector2(80, -440), new Vector2(140, 70));
            AddBoosterButton(BoosterManager.ExtraMovesId, "+5", new Vector2(240, -440), new Vector2(140, 70));
            AddBoosterButton(BoosterManager.StripedBrushId, "فرشاة", new Vector2(-80, -525), new Vector2(200, 70));
            AddBoosterButton(BoosterManager.FreeSwitchId, "تبديل حر", new Vector2(140, -525), new Vector2(200, 70));
            CreateButton("PauseButton", _gamePanel.transform, "خريطة",
                new Vector2(0, 600), new Vector2(200, 60),
                () => { _audio?.PlayClick(); ShowMap(); });
        }

        private void AddBoosterButton(string id, string label, Vector2 pos, Vector2 size)
        {
            string capturedId = id;
            var btn = CreateButton("Booster_" + id, _gamePanel.transform, label,
                pos, size,
                () =>
                {
                    var boosters = FindAnyObjectByType<BoosterManager>();
                    bool ok = boosters != null && boosters.UseBooster(capturedId);
                    if (!ok) ShowToast("لا يمكنك استخدام هذه الأداة الآن");
                    RefreshHUD();
                });
            _boosterButtons[id] = btn;
            _boosterLabels[id] = btn.GetComponentInChildren<Text>();
        }

        private void BuildIntro()
        {
            _introTitleText = CreateText("IntroTitle", _introPanel.transform, "", 56, JewelData.GoldLight);
            _introTitleText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 380);
            _introGoalText = CreateText("IntroGoal", _introPanel.transform, "", 34, Color.white);
            _introGoalText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 260);
            _introMovesText = CreateText("IntroMoves", _introPanel.transform, "", 40, JewelData.GoldLight);
            _introMovesText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 170);
            _introDiffText = CreateText("IntroDifficulty", _introPanel.transform, "", 30, Color.white);
            _introDiffText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 90);
            _introTipText = CreateText("IntroTip", _introPanel.transform, "", 28, Color.white);
            _introTipText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 0);
            _introTipText.GetComponent<RectTransform>().sizeDelta = new Vector2(620, 120);

            CreateButton("IntroPlayButton", _introPanel.transform, "العب",
                new Vector2(0, -120), new Vector2(320, 100),
                () =>
                {
                    _audio?.PlayClick();
                    var action = _introPlayAction;
                    _introPlayAction = null;
                    action?.Invoke();
                });
            _introColourBombButton = CreateButton("IntroColourBombButton", _introPanel.transform,
                "قنبلة ألوان", new Vector2(0, -240), new Vector2(340, 80),
                () =>
                {
                    var boosters = FindAnyObjectByType<BoosterManager>();
                    bool ok = boosters != null && boosters.UseColourBombStart();
                    ShowToast(ok ? "ستبدأ ومعك قنبلة ألوان" : "لا تملك قنبلة ألوان");
                    RefreshIntroBoosterLabel();
                });
            _introColourBombLabel = _introColourBombButton.GetComponentInChildren<Text>();
            _introSkipButton = CreateButton("IntroSkipButton", _introPanel.transform,
                "تخطَّ التعلم", new Vector2(0, -350), new Vector2(320, 80),
                () =>
                {
                    FindAnyObjectByType<TutorialManager>()?.SkipTutorial();
                    var action = _introPlayAction;
                    _introPlayAction = null;
                    action?.Invoke();
                }).gameObject;
            CreateButton("IntroBackButton", _introPanel.transform, "رجوع",
                new Vector2(0, -460), new Vector2(240, 70),
                () => { _audio?.PlayClick(); ShowMap(); });
        }

        private void BuildWinLose()
        {
            _winText = CreateText("WinText", _winPanel.transform, "مبروك! فزت", 56, JewelData.GoldLight);
            _winText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 320);
            for (int i = 0; i < 3; i++)
            {
                var star = CreateText("WinStar" + i, _winPanel.transform, "★", 80,
                    new Color(1, 1, 1, 0.25f));
                star.GetComponent<RectTransform>().anchoredPosition = new Vector2((i - 1) * 130, 200);
                star.GetComponent<RectTransform>().sizeDelta = new Vector2(120, 120);
                _winStarTexts[i] = star;
            }
            _winScoreText = CreateText("WinScoreText", _winPanel.transform, "", 44, Color.white);
            _winScoreText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 90);
            _winCoinsText = CreateText("WinCoinsText", _winPanel.transform, "", 34, Color.white);
            _winCoinsText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 20);
            CreateButton("NextLevelButton", _winPanel.transform, "المستوى التالي",
                new Vector2(0, -80), new Vector2(320, 90),
                () => { _audio?.PlayClick(); _game?.StartLevel(_game.CurrentLevel + 1); });
            CreateButton("WinReplayButton", _winPanel.transform, "إعادة",
                new Vector2(0, -190), new Vector2(320, 80),
                () => { _audio?.PlayClick(); _game?.StartLevel(_game.CurrentLevel); });
            CreateButton("WinMapButton", _winPanel.transform, "الخريطة",
                new Vector2(0, -300), new Vector2(320, 80),
                () => { _audio?.PlayClick(); ShowMap(); });

            _loseText = CreateText("LoseText", _losePanel.transform, "انتهت الحركات، حاول تاني",
                48, Color.white);
            _loseText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 300);
            _loseLivesText = CreateText("LoseLivesText", _losePanel.transform, "", 32, Color.white);
            _loseLivesText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 210);
            CreateButton("ContinueMovesButton", _losePanel.transform, "+5 حركات — 10 ذهب",
                new Vector2(0, 100), new Vector2(380, 90),
                () =>
                {
                    bool ok = _game != null && _game.BuyContinueMoves();
                    if (!ok) ShowToast("ذهبك لا يكفي");
                });
            CreateButton("RetryButton", _losePanel.transform, "حاول مرة أخرى",
                new Vector2(0, -10), new Vector2(320, 90),
                () => { _audio?.PlayClick(); _game?.RetryLevel(); });
            CreateButton("LoseMapButton", _losePanel.transform, "الخريطة",
                new Vector2(0, -120), new Vector2(320, 80),
                () => { _audio?.PlayClick(); ShowMap(); });
        }

        private void BuildSettings()
        {
            var title = CreateText("SettingsTitle", _settingsPanel.transform, "الإعدادات",
                48, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 480);

            _musicToggleText = CreateToggle("MusicToggle", "الموسيقى", new Vector2(0, 380),
                () => { SaveManager.MusicOn = !SaveManager.MusicOn; RefreshSettingsTexts(); ApplyAudio(); });
            _sfxToggleText = CreateToggle("SfxToggle", "المؤثرات", new Vector2(0, 290),
                () => { SaveManager.SfxOn = !SaveManager.SfxOn; RefreshSettingsTexts(); ApplyAudio(); });
            _voiceToggleText = CreateToggle("VoiceToggle", "التعليق الصوتي", new Vector2(0, 200),
                () => { SaveManager.VoiceOn = !SaveManager.VoiceOn; RefreshSettingsTexts(); ApplyAudio(); });
            _vibToggleText = CreateToggle("VibrationToggle", "الاهتزاز", new Vector2(0, 110),
                () => { SaveManager.VibrationOn = !SaveManager.VibrationOn; RefreshSettingsTexts(); });
            _animToggleText = CreateToggle("AnimationsToggle", "الأنيميشن", new Vector2(0, 20),
                () => { SaveManager.AnimationsOn = !SaveManager.AnimationsOn; RefreshSettingsTexts(); });

            CreateSlider("MusicSlider", "صوت الموسيقى", new Vector2(0, -80),
                SaveManager.MusicVolume, v => { SaveManager.MusicVolume = v; ApplyAudio(); });
            CreateSlider("SfxSlider", "صوت المؤثرات", new Vector2(0, -160),
                SaveManager.SfxVolume, v => { SaveManager.SfxVolume = v; ApplyAudio(); });
            CreateSlider("VoiceSlider", "صوت التعليق", new Vector2(0, -240),
                SaveManager.VoiceVolume, v => { SaveManager.VoiceVolume = v; ApplyAudio(); });

            CreateButton("Theme0Button", _settingsPanel.transform, "القصر الملكي",
                new Vector2(-190, -340), new Vector2(200, 70), () => SetTheme(0));
            CreateButton("Theme1Button", _settingsPanel.transform, "العاج والذهب",
                new Vector2(0, -340), new Vector2(200, 70), () => SetTheme(1));
            CreateButton("Theme2Button", _settingsPanel.transform, "الزمرد الملكي",
                new Vector2(190, -340), new Vector2(200, 70), () => SetTheme(2));
            CreateButton("HowToFromSettingsButton", _settingsPanel.transform, "كيف تلعب؟",
                new Vector2(0, -430), new Vector2(320, 70),
                () => { _audio?.PlayClick(); ShowHowToPlay(); });
            CreateButton("SettingsCloseButton", _settingsPanel.transform, "رجوع",
                new Vector2(0, -520), new Vector2(240, 70),
                () => { _audio?.PlayClick(); ShowMenu(); });
            RefreshSettingsTexts();
        }

        private Text CreateToggle(string name, string label, Vector2 pos,
            UnityEngine.Events.UnityAction onClick)
        {
            var btn = CreateButton(name, _settingsPanel.transform, label + ": تشغيل",
                pos, new Vector2(380, 80), onClick);
            return btn.GetComponentInChildren<Text>();
        }

        private void CreateSlider(string name, string label, Vector2 pos,
            float value, System.Action<float> onChanged)
        {
            var labelTxt = CreateText(name + "Label", _settingsPanel.transform, label,
                28, Color.white);
            labelTxt.GetComponent<RectTransform>().anchoredPosition = pos + new Vector2(-190, 0);
            var go = new GameObject(name);
            go.transform.SetParent(_settingsPanel.transform, false);
            var slider = go.AddComponent<Slider>();
            slider.minValue = 0f; slider.maxValue = 1f; slider.value = value;
            slider.onValueChanged.AddListener(v => onChanged(v));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos + new Vector2(110, 0);
            rt.sizeDelta = new Vector2(260, 30);
            var bg = new GameObject("Background");
            bg.transform.SetParent(go.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(1, 1, 1, 0.25f);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var fillRt = fillArea.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = ThemeManager.Current.Accent;
            var fillImgRt = fill.GetComponent<RectTransform>();
            fillImgRt.anchorMin = Vector2.zero; fillImgRt.anchorMax = Vector2.one;
            fillImgRt.offsetMin = Vector2.zero; fillImgRt.offsetMax = Vector2.zero;
            slider.fillRect = fillImgRt;
            var handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            var handleRt = handleArea.AddComponent<RectTransform>();
            handleRt.anchorMin = Vector2.zero; handleRt.anchorMax = Vector2.one;
            handleRt.offsetMin = Vector2.zero; handleRt.offsetMax = Vector2.zero;
            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            handle.AddComponent<Image>().color = Color.white;
            var handleImgRt = handle.GetComponent<RectTransform>();
            handleImgRt.sizeDelta = new Vector2(30, 30);
            slider.handleRect = handleImgRt;
            slider.targetGraphic = fillImg;
        }

        private void BuildShop()
        {
            var title = CreateText("ShopTitle", _shopPanel.transform, "المتجر",
                48, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 480);
            _shopCoinsText = CreateText("ShopCoinsText", _shopPanel.transform, "", 30, Color.white);
            _shopCoinsText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 420);

            string[] ids =
            {
                BoosterManager.HammerId, BoosterManager.BombId, BoosterManager.ShuffleId,
                BoosterManager.ExtraMovesId, BoosterManager.StripedBrushId,
                BoosterManager.FreeSwitchId, BoosterManager.ColourBombStartId
            };
            int y = 330;
            foreach (string id in ids)
            {
                string capturedId = id;
                string label = ShopManager.ArabicNames[capturedId] + " — " +
                    ShopManager.Prices[capturedId] + " عملة";
                CreateButton("Buy_" + capturedId, _shopPanel.transform, label,
                    new Vector2(0, y), new Vector2(460, 64),
                    () =>
                    {
                        var shop = FindAnyObjectByType<ShopManager>();
                        bool ok = shop != null && shop.BuyBooster(capturedId);
                        ShowToast(ok ? "تم الشراء" : "عملاتك لا تكفي");
                        RefreshShopTexts();
                        RefreshHUD();
                    });
                y -= 76;
            }
            CreateButton("BuyLifeButton", _shopPanel.transform, "حياة +1 — 10 ذهب",
                new Vector2(-120, y), new Vector2(220, 70),
                () =>
                {
                    var shop = FindAnyObjectByType<ShopManager>();
                    bool ok = shop != null && shop.BuyLife();
                    ShowToast(ok ? "تم شراء حياة" : "ذهبك لا يكفي");
                    RefreshShopTexts();
                });
            CreateButton("BuyFullLivesButton", _shopPanel.transform, "حياة كاملة — 30 ذهب",
                new Vector2(120, y), new Vector2(220, 70),
                () =>
                {
                    var shop = FindAnyObjectByType<ShopManager>();
                    bool ok = shop != null && shop.BuyFullLives();
                    ShowToast(ok ? "حياتك كاملة الآن" : "ذهبك لا يكفي");
                    RefreshShopTexts();
                });
            y -= 90;
            CreateButton("DailyBonusButton", _shopPanel.transform, "المكافأة اليومية +100",
                new Vector2(0, y), new Vector2(420, 70), () => ClaimDaily());
            CreateButton("ShopCloseButton", _shopPanel.transform, "رجوع",
                new Vector2(0, y - 90), new Vector2(240, 70),
                () => { _audio?.PlayClick(); ShowMenu(); });
            RefreshShopTexts();
        }

        private void BuildHowTo()
        {
            var title = CreateText("HowToTitle", _howToPanel.transform, "كيف تلعب؟",
                48, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 480);
            string glossary =
                "بدّل جوهرتين متجاورتين لتطابق 3 جواهر أو أكثر\n\n" +
                "مطابقة 4 = جوهرة مخططة تنظف صفاً أو عموداً\n" +
                "مطابقة على شكل حرف L أو T = جوهرة متفجرة 3×3\n" +
                "مطابقة 5 = قنبلة ألوان تمسح لوناً كاملاً\n\n" +
                "الجيلي الذهبي: طابق فوقه لإزالته\n" +
                "الجليد: طابق بجانبه لتكسير طبقاته\n" +
                "الشوكولاتة: تنتشر كل دور إن لم تُزَل\n" +
                "العسل: يحبس الجوهرة — طابق بجانبها\n" +
                "القفل: يثبّت الجوهرة حتى تطابقها\n" +
                "قنبلة الحلوى: طابق لونها قبل انتهاء العد\n\n" +
                "الأدوات: مطرقة، قنبلة، خلط، +5 حركات،\n" +
                "فرشاة مخططة، تبديل حر، قنبلة ألوان\n\n" +
                "لديك 5 حياة — حياة جديدة كل 30 دقيقة";
            var body = CreateText("HowToBody", _howToPanel.transform, glossary,
                26, Color.white, TextAnchor.UpperCenter);
            body.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -40);
            body.GetComponent<RectTransform>().sizeDelta = new Vector2(640, 900);
            CreateButton("HowToCloseButton", _howToPanel.transform, "رجوع",
                new Vector2(0, -540), new Vector2(240, 70),
                () => { _audio?.PlayClick(); ShowMenu(); });
        }

        private void BuildWheel()
        {
            var title = CreateText("WheelTitle", _wheelPanel.transform, "عجلة الحظ اليومية",
                48, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 380);
            var sub = CreateText("WheelSub", _wheelPanel.transform,
                "لفّة مجانية كل يوم — عملات، ذهب، أدوات، حياة", 28, Color.white);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 280);
            _wheelResultText = CreateText("WheelResult", _wheelPanel.transform, "", 36, JewelData.GoldLight);
            _wheelResultText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 120);
            _wheelSpinButton = CreateButton("WheelSpinButton", _wheelPanel.transform, "أدر العجلة",
                new Vector2(0, -20), new Vector2(320, 100),
                () =>
                {
                    var daily = FindAnyObjectByType<DailyRewards>();
                    if (daily == null) return;
                    string prize = daily.SpinWheel();
                    if (string.IsNullOrEmpty(prize))
                    {
                        ShowToast("لقد لففت العجلة اليوم — عُد غداً");
                        return;
                    }
                    _audio?.PlayWin();
                    _wheelResultText.text = ArabicText.Fix("مبروك! " + prize);
                    _wheelSpinButton.interactable = false;
                    RefreshHUD();
                });
            CreateButton("WheelCloseButton", _wheelPanel.transform, "رجوع",
                new Vector2(0, -160), new Vector2(240, 70),
                () => { _audio?.PlayClick(); ShowMenu(); });
        }

        // ---------------- Show / hide ----------------

        private void HideAll()
        {
            // Null-safe: a partial BuildUI must not NRE here.
            if (_menuPanel != null) _menuPanel.SetActive(false);
            if (_mapPanel != null) _mapPanel.SetActive(false);
            if (_gamePanel != null) _gamePanel.SetActive(false);
            if (_introPanel != null) _introPanel.SetActive(false);
            if (_winPanel != null) _winPanel.SetActive(false);
            if (_losePanel != null) _losePanel.SetActive(false);
            if (_settingsPanel != null) _settingsPanel.SetActive(false);
            if (_shopPanel != null) _shopPanel.SetActive(false);
            if (_howToPanel != null) _howToPanel.SetActive(false);
            if (_wheelPanel != null) _wheelPanel.SetActive(false);
        }

        public void ShowMenu()
        {
            HideAll();
            if (_menuPanel == null) return;
            _menuPanel.SetActive(true);
            if (_menuCoinsText != null)
                _menuCoinsText.text = ArabicText.Fix("عملاتك: " + SaveManager.Coins +
                    "   ذهب: " + SaveManager.GoldBars);
            RefreshLivesTexts();
        }

        public void ShowMap()
        {
            HideAll();
            _mapPanel.SetActive(true);
            FindAnyObjectByType<LevelMapUI>()?.Refresh();
            RefreshLivesTexts();
        }

        public void ShowGame()
        {
            HideAll();
            _gamePanel.SetActive(true);
        }

        // Level intro: goal, moves, 1-line tip, difficulty, Play.
        public void ShowLevelIntro(LevelDef def, Action onPlay)
        {
            HideAll();
            _introPanel.SetActive(true);
            _introPlayAction = onPlay;
            if (_introTitleText != null)
                _introTitleText.text = ArabicText.Fix("المستوى " + def.Level + " — " + def.EpisodeName);
            if (_introGoalText != null)
                _introGoalText.text = ArabicText.Fix(_game != null ? _game.GoalText : "");
            if (_introMovesText != null)
                _introMovesText.text = ArabicText.Fix("الحركات: " + def.Moves);
            if (_introDiffText != null)
                _introDiffText.text = ArabicText.Fix("الصعوبة: " + def.DifficultyLabel);
            if (_introTipText != null)
                _introTipText.text = ArabicText.Fix(def.Tip);
            if (_introSkipButton != null)
                _introSkipButton.SetActive(def.Level == 1 && !SaveManager.TutorialSeen);
            RefreshIntroBoosterLabel();
        }

        private void RefreshIntroBoosterLabel()
        {
            if (_introColourBombLabel == null) return;
            int count = SaveManager.BoosterCount(BoosterManager.ColourBombStartId);
            _introColourBombLabel.text = ArabicText.Fix("قنبلة ألوان للبداية (" + count + ")");
        }

        // Win beats: banner -> conversion -> stars one by one -> count-up -> confetti.
        public void ShowWin(int stars, int coins)
        {
            HideAll();
            _winPanel.SetActive(true);
            if (_winText != null)
                _winText.text = ArabicText.Fix("مبروك! فزت");
            if (_winCoinsText != null)
                _winCoinsText.text = ArabicText.Fix("+" + coins + " عملة");
            foreach (var star in _winStarTexts)
                if (star != null) star.color = new Color(1, 1, 1, 0.25f);
            if (_winScoreText != null)
                _winScoreText.text = ArabicText.Fix("النقاط: 0");
            StartCoroutine(WinSequence(stars));
        }

        private IEnumerator WinSequence(int stars)
        {
            var juice = FindAnyObjectByType<JuiceEffects>();
            juice?.Confetti();
            yield return new WaitForSeconds(0.3f);
            for (int i = 0; i < stars && i < 3; i++)
            {
                var star = _winStarTexts[i];
                if (star != null)
                {
                    star.color = JewelData.GoldLight;
                    StartCoroutine(PopScale(star.GetComponent<RectTransform>()));
                    _audio?.PlaySpecial();
                }
                yield return new WaitForSeconds(0.4f);
            }
            // Score count-up.
            int finalScore = _game != null ? _game.Score : 0;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 1f;
                int shown = (int)(finalScore * Mathf.Min(1f, t));
                if (_winScoreText != null)
                    _winScoreText.text = ArabicText.Fix("النقاط: " + shown);
                yield return null;
            }
            if (_winScoreText != null)
                _winScoreText.text = ArabicText.Fix("النقاط: " + finalScore);
        }

        private IEnumerator PopScale(RectTransform rt)
        {
            if (rt == null) yield break;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.3f;
                float s = 1f + 0.4f * Mathf.Sin(Mathf.Min(1f, t) * Mathf.PI);
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            rt.localScale = Vector3.one;
        }

        public void ShowLose()
        {
            HideAll();
            _losePanel.SetActive(true);
            RefreshLivesTexts();
        }

        public void ShowSettings()
        {
            HideAll();
            _settingsPanel.SetActive(true);
            RefreshSettingsTexts();
        }

        public void ShowShop()
        {
            HideAll();
            _shopPanel.SetActive(true);
            RefreshShopTexts();
        }

        public void ShowHowToPlay()
        {
            HideAll();
            _howToPanel.SetActive(true);
        }

        public void ShowWheel()
        {
            HideAll();
            _wheelPanel.SetActive(true);
            var daily = FindAnyObjectByType<DailyRewards>();
            bool canSpin = daily != null && daily.CanSpinWheel();
            if (_wheelSpinButton != null) _wheelSpinButton.interactable = canSpin;
            if (_wheelResultText != null)
                _wheelResultText.text = ArabicText.Fix(canSpin ? "" : "لقد لففت العجلة اليوم — عُد غداً");
        }

        // ---------------- HUD / banners / praise ----------------

        public void RefreshHUD()
        {
            if (_game == null) return;
            if (_hudLevelText != null) _hudLevelText.text = ArabicText.Fix("المستوى " + _game.CurrentLevel);
            if (_hudScoreText != null)
                _hudScoreText.text = ArabicText.Fix("النقاط: " + _game.Score);
            if (_hudMovesText != null) _hudMovesText.text = ArabicText.Fix("" + _game.MovesLeft);
            if (_hudGoalText != null) _hudGoalText.text = ArabicText.Fix(_game.GoalText);
            if (_hudCoinsText != null)
                _hudCoinsText.text = ArabicText.Fix("عملاتك: " + SaveManager.Coins +
                    "   ذهب: " + SaveManager.GoldBars);
            UpdateStarMeter();
            RefreshBoosterButtons();
            RefreshLivesTexts();
        }

        private void UpdateStarMeter()
        {
            var score = FindAnyObjectByType<ScoreManager>();
            if (score == null || _starFillRt == null) return;
            float progress = score.StarProgress();
            int stars = score.StarsEarned();
            _starFillRt.sizeDelta = new Vector2(460f * progress, 22f);
            for (int i = 0; i < 3; i++)
            {
                if (_meterStarTexts[i] == null) continue;
                _meterStarTexts[i].color = i < stars
                    ? JewelData.GoldLight : new Color(1, 1, 1, 0.4f);
                // Star markers sit at their threshold fractions of the bar.
                float frac = (float)score.ThresholdForStar(i) /
                    Mathf.Max(1, score.ThresholdForStar(2));
                _meterStarTexts[i].GetComponent<RectTransform>().anchoredPosition =
                    new Vector2(-230f + frac * 460f, 385f);
            }
        }

        private void RefreshBoosterButtons()
        {
            var boosters = FindAnyObjectByType<BoosterManager>();
            if (boosters == null) return;
            string[] ids =
            {
                BoosterManager.HammerId, BoosterManager.BombId, BoosterManager.ShuffleId,
                BoosterManager.ExtraMovesId, BoosterManager.StripedBrushId,
                BoosterManager.FreeSwitchId
            };
            string[] labels = { "مطرقة", "قنبلة", "خلط", "+5", "فرشاة", "تبديل حر" };
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                if (!_boosterLabels.TryGetValue(id, out Text label)) continue;
                if (label == null) continue;
                label.text = ArabicText.Fix(labels[i] + " (" + SaveManager.BoosterCount(id) + ")");
                if (_boosterButtons.TryGetValue(id, out Button btn))
                    btn.interactable = boosters.CanUseNow(id);
            }
        }

        private void RefreshLivesTexts()
        {
            var lives = FindAnyObjectByType<LivesManager>();
            if (lives == null) return;
            string text = "الحياة: " + lives.Lives + "/" + LivesManager.MaxLives;
            string next = lives.NextLifeText();
            if (!string.IsNullOrEmpty(next)) text += " — التالية خلال " + next;
            if (_menuLivesText != null) _menuLivesText.text = ArabicText.Fix(text);
            if (_mapLivesText != null) _mapLivesText.text = ArabicText.Fix(text);
            if (_hudLivesText != null) _hudLivesText.text = ArabicText.Fix("♥ " + lives.Lives);
            if (_loseLivesText != null) _loseLivesText.text = ArabicText.Fix(text);
        }

        private IEnumerator LivesTicker()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);
                RefreshLivesTexts();
            }
        }

        public void SetChapterText(string text)
        {
            if (_mapChapterText != null) _mapChapterText.text = ArabicText.Fix(text);
        }

        public Transform LevelGrid => _levelContent;

        public void ShowToast(string msg)
        {
            if (_toastText == null) return;
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(msg));
        }

        private IEnumerator ToastRoutine(string msg)
        {
            if (_toastText == null) yield break;
            _toastText.text = ArabicText.Fix(msg);
            _toastText.gameObject.SetActive(true);
            yield return new WaitForSeconds(1.6f);
            if (_toastText == null) yield break;
            _toastText.gameObject.SetActive(false);
        }

        public void ShowWinBanner(string msg)
        {
            if (_bannerText == null) return;
            if (_bannerRoutine != null) StopCoroutine(_bannerRoutine);
            _bannerRoutine = StartCoroutine(BannerRoutine(msg));
        }

        private IEnumerator BannerRoutine(string msg)
        {
            if (_bannerText == null) yield break;
            _bannerText.text = ArabicText.Fix(msg);
            _bannerText.gameObject.SetActive(true);
            yield return new WaitForSeconds(1f);
            if (_bannerText == null) yield break;
            _bannerText.gameObject.SetActive(false);
        }

        public void ShowPraise(string word)
        {
            if (_praiseText == null) return;
            if (_praiseRoutine != null) StopCoroutine(_praiseRoutine);
            _praiseRoutine = StartCoroutine(PraiseRoutine(word));
        }

        private IEnumerator PraiseRoutine(string word)
        {
            if (_praiseText == null) yield break;
            _praiseText.text = ArabicText.Fix(word);
            _praiseText.gameObject.SetActive(true);
            var rt = _praiseText.GetComponent<RectTransform>();
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 1f;
                float k = Mathf.Min(1f, t);
                float s = 1f + 0.3f * Mathf.Sin(k * Mathf.PI);
                rt.localScale = new Vector3(s, s, 1f);
                Color c = _praiseText.color;
                c.a = 1f - k * k;
                _praiseText.color = c;
                yield return null;
            }
            if (_praiseText == null) yield break;
            _praiseText.gameObject.SetActive(false);
            _praiseText.color = JewelData.GoldLight;
            rt.localScale = Vector3.one;
        }

        private void ClaimDaily()
        {
            var shop = FindAnyObjectByType<ShopManager>();
            bool ok = shop != null && shop.ClaimDailyBonus();
            ShowToast(ok ? "مبروك! +100 عملة" : "المكافأة اليومية تم أخذها اليوم");
            if (_menuCoinsText != null)
                _menuCoinsText.text = ArabicText.Fix("عملاتك: " + SaveManager.Coins +
                    "   ذهب: " + SaveManager.GoldBars);
        }

        private void RefreshShopTexts()
        {
            if (_shopCoinsText != null)
                _shopCoinsText.text = ArabicText.Fix("عملاتك: " + SaveManager.Coins +
                    "   ذهب: " + SaveManager.GoldBars);
        }

        private void RefreshSettingsTexts()
        {
            if (_musicToggleText != null)
                _musicToggleText.text = ArabicText.Fix("الموسيقى: " + (SaveManager.MusicOn ? "تشغيل" : "إيقاف"));
            if (_sfxToggleText != null)
                _sfxToggleText.text = ArabicText.Fix("المؤثرات: " + (SaveManager.SfxOn ? "تشغيل" : "إيقاف"));
            if (_voiceToggleText != null)
                _voiceToggleText.text = ArabicText.Fix("التعليق الصوتي: " + (SaveManager.VoiceOn ? "تشغيل" : "إيقاف"));
            if (_vibToggleText != null)
                _vibToggleText.text = ArabicText.Fix("الاهتزاز: " + (SaveManager.VibrationOn ? "تشغيل" : "إيقاف"));
            if (_animToggleText != null)
                _animToggleText.text = ArabicText.Fix("الأنيميشن: " + (SaveManager.AnimationsOn ? "تشغيل" : "إيقاف"));
        }

        private void ApplyAudio()
        {
            if (_audio == null) return;
            _audio.ApplyVolumes();
            if (SaveManager.MusicOn) _audio.StartMusic();
            else _audio.StopMusic();
        }

        private void SetTheme(int index)
        {
            SaveManager.Theme = index;
            PlayerPrefs.Save();
            ApplyTheme();
            ShowToast("تم تغيير المظهر: " + ThemeManager.Current.Name);
        }

        public void ApplyTheme()
        {
            if (_canvas == null) return;
            ThemeManager.ApplyTo(_canvas.transform);
        }
    }
}
