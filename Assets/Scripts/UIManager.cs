// Royal Candy — all UI is built at runtime under the scene Canvas.
// Arabic UI: legacy Text has no Arabic shaping, so every string goes
// through ArabicText.Fix() (presentation forms + RTL reorder). For a
// nicer Arabic font, drop a Cairo TTF into Assets/Fonts and assign it to
// the `arabicFont` field in the inspector; otherwise Arial (built-in) is
// used, falling back to Unity's LegacyRuntime font.
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class UIManager : MonoBehaviour
    {
        public Font arabicFont;

        private Canvas _canvas;
        private GameObject _menuPanel, _mapPanel, _gamePanel, _winPanel, _losePanel,
            _settingsPanel, _shopPanel;
        private Text _menuCoinsText, _hudLevelText, _hudScoreText, _hudMovesText,
            _hudGoalText, _hudCoinsText, _winText, _loseText, _toastText, _mapChapterText;
        private Text _musicToggleText, _sfxToggleText, _vibToggleText, _animToggleText;
        private Transform _levelGrid;
        private RectTransform _boardRoot;
        private Coroutine _toastRoutine;

        private GameManager _game;
        private AudioManager _audio;

        private void Awake()
        {
            EnsureCanvas();
            _game = FindAnyObjectByType<GameManager>();
            _audio = FindAnyObjectByType<AudioManager>();
            BuildUI();
            ApplyTheme();
            ShowMenu();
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
            if (arabicFont != null) return arabicFont;
            // Arial (built-in) has Arabic glyphs including presentation forms.
            var arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (arial != null) return arial;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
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
            txt.font = ResolveFont(arabicFont);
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
            // Background.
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
            _winPanel = CreatePanel("WinPanel", _canvas.transform);
            _losePanel = CreatePanel("LosePanel", _canvas.transform);
            _settingsPanel = CreatePanel("SettingsPanel", _canvas.transform);
            _shopPanel = CreatePanel("ShopPanel", _canvas.transform);

            BuildMenu();
            BuildMap();
            BuildGame();
            BuildWinLose();
            BuildSettings();
            BuildShop();

            // Hand the freshly built board container to BoardManager.
            // Its Awake() ran before this UI existed, so it could not find it.
            var board = FindAnyObjectByType<BoardManager>();
            if (board != null) board.SetBoardRoot(_boardRoot);

            // Toast (always on top).
            _toastText = CreateText("ToastText", _canvas.transform, "", 34,
                ThemeManager.Current.Accent);
            _toastText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -420);
            _toastText.gameObject.SetActive(false);
        }

        private void BuildMenu()
        {
            var title = CreateText("TitleText", _menuPanel.transform, "الحلوى الملكية",
                72, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 380);
            var titleOutline = title.gameObject.AddComponent<Outline>();
            titleOutline.effectColor = JewelData.GoldDark;
            titleOutline.effectDistance = new Vector2(2f, -2f);
            var sub = CreateText("SubtitleText", _menuPanel.transform,
                "طابق 3 جواهر ملكية واكسب النجوم", 30, Color.white);
            sub.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 300);

            CreateButton("PlayButton", _menuPanel.transform, "العب",
                new Vector2(0, 120), new Vector2(320, 100),
                () => { _audio?.PlayClick(); ShowMap(); });
            CreateButton("ShopButton", _menuPanel.transform, "المتجر",
                new Vector2(0, -10), new Vector2(320, 90),
                () => { _audio?.PlayClick(); ShowShop(); });
            CreateButton("SettingsButton", _menuPanel.transform, "الإعدادات",
                new Vector2(0, -120), new Vector2(320, 90),
                () => { _audio?.PlayClick(); ShowSettings(); });
            CreateButton("DailyButton", _menuPanel.transform, "المكافأة اليومية +100",
                new Vector2(0, -230), new Vector2(380, 90),
                () => { ClaimDaily(); });

            _menuCoinsText = CreateText("MenuCoinsText", _menuPanel.transform, "", 32, Color.white);
            _menuCoinsText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -340);
        }

        private void BuildMap()
        {
            var title = CreateText("MapTitle", _mapPanel.transform, "خريطة المستويات",
                48, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 480);
            _mapChapterText = CreateText("ChapterText", _mapPanel.transform, "", 32, Color.white);
            _mapChapterText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 410);

            var gridObj = new GameObject("LevelGrid");
            gridObj.transform.SetParent(_mapPanel.transform, false);
            var grid = gridObj.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(100, 100);
            grid.spacing = new Vector2(14, 14);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            var gridRt = gridObj.GetComponent<RectTransform>();
            gridRt.anchorMin = new Vector2(0.5f, 0.5f);
            gridRt.anchorMax = new Vector2(0.5f, 0.5f);
            gridRt.anchoredPosition = new Vector2(0, 40);
            gridRt.sizeDelta = new Vector2(480, 640);
            _levelGrid = gridObj.transform;

            CreateButton("PrevChapterButton", _mapPanel.transform, "السابق",
                new Vector2(-170, -330), new Vector2(180, 80),
                () => FindAnyObjectByType<LevelMapUI>()?.ChangeChapter(-1));
            CreateButton("NextChapterButton", _mapPanel.transform, "التالي",
                new Vector2(170, -330), new Vector2(180, 80),
                () => FindAnyObjectByType<LevelMapUI>()?.ChangeChapter(1));
            CreateButton("JumpButton", _mapPanel.transform, "مستواي الحالي",
                new Vector2(0, -440), new Vector2(320, 80),
                () => FindAnyObjectByType<LevelMapUI>()?.JumpToCurrent());
            CreateButton("MapBackButton", _mapPanel.transform, "رجوع",
                new Vector2(0, -540), new Vector2(240, 70),
                () => { _audio?.PlayClick(); ShowMenu(); });
        }

        private void BuildGame()
        {
            _hudLevelText = CreateText("HudLevelText", _gamePanel.transform, "", 32, Color.white);
            _hudLevelText.GetComponent<RectTransform>().anchoredPosition = new Vector2(-180, 560);
            _hudScoreText = CreateText("HudScoreText", _gamePanel.transform, "", 32, Color.white);
            _hudScoreText.GetComponent<RectTransform>().anchoredPosition = new Vector2(180, 560);
            _hudMovesText = CreateText("HudMovesText", _gamePanel.transform, "", 36, JewelData.GoldLight);
            _hudMovesText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 500);
            _hudGoalText = CreateText("HudGoalText", _gamePanel.transform, "", 30, Color.white);
            _hudGoalText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 440);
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

            // Booster buttons.
            CreateButton("HammerButton", _gamePanel.transform, "مطرقة",
                new Vector2(-240, -440), new Vector2(140, 70),
                () => { FindAnyObjectByType<BoosterManager>()?.UseHammer(); RefreshHUD(); });
            CreateButton("BombButton", _gamePanel.transform, "قنبلة",
                new Vector2(-80, -440), new Vector2(140, 70),
                () => { FindAnyObjectByType<BoosterManager>()?.UseBomb(); RefreshHUD(); });
            CreateButton("ShuffleButton", _gamePanel.transform, "خلط",
                new Vector2(80, -440), new Vector2(140, 70),
                () => { FindAnyObjectByType<BoosterManager>()?.UseShuffle(); RefreshHUD(); });
            CreateButton("ExtraMovesButton", _gamePanel.transform, "+5",
                new Vector2(240, -440), new Vector2(140, 70),
                () => { FindAnyObjectByType<BoosterManager>()?.UseExtraMoves(); RefreshHUD(); });
            CreateButton("PauseButton", _gamePanel.transform, "خريطة",
                new Vector2(0, 600), new Vector2(200, 60),
                () => { _audio?.PlayClick(); ShowMap(); });
        }

        private void BuildWinLose()
        {
            _winText = CreateText("WinText", _winPanel.transform, "مبروك! فزت", 56, JewelData.GoldLight);
            _winText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 200);
            CreateButton("NextLevelButton", _winPanel.transform, "المستوى التالي",
                new Vector2(0, 40), new Vector2(320, 90),
                () => { _audio?.PlayClick(); _game?.StartLevel(_game.CurrentLevel + 1); });
            CreateButton("WinReplayButton", _winPanel.transform, "إعادة",
                new Vector2(0, -70), new Vector2(320, 80),
                () => { _audio?.PlayClick(); _game?.StartLevel(_game.CurrentLevel); });
            CreateButton("WinMapButton", _winPanel.transform, "الخريطة",
                new Vector2(0, -180), new Vector2(320, 80),
                () => { _audio?.PlayClick(); ShowMap(); });

            _loseText = CreateText("LoseText", _losePanel.transform, "انتهت الحركات، حاول تاني",
                48, Color.white);
            _loseText.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 200);
            CreateButton("RetryButton", _losePanel.transform, "حاول مرة أخرى",
                new Vector2(0, 40), new Vector2(320, 90),
                () => { _audio?.PlayClick(); _game?.StartLevel(_game.CurrentLevel); });
            CreateButton("LoseMapButton", _losePanel.transform, "الخريطة",
                new Vector2(0, -70), new Vector2(320, 80),
                () => { _audio?.PlayClick(); ShowMap(); });
        }

        private void BuildSettings()
        {
            var title = CreateText("SettingsTitle", _settingsPanel.transform, "الإعدادات",
                48, JewelData.GoldLight);
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 420);

            _musicToggleText = CreateToggle("MusicToggle", "الموسيقى", new Vector2(0, 280),
                () => { SaveManager.MusicOn = !SaveManager.MusicOn; RefreshSettingsTexts(); ApplyAudio(); });
            _sfxToggleText = CreateToggle("SfxToggle", "المؤثرات", new Vector2(0, 180),
                () => { SaveManager.SfxOn = !SaveManager.SfxOn; RefreshSettingsTexts(); ApplyAudio(); });
            _vibToggleText = CreateToggle("VibrationToggle", "الاهتزاز", new Vector2(0, 80),
                () => { SaveManager.VibrationOn = !SaveManager.VibrationOn; RefreshSettingsTexts(); });
            _animToggleText = CreateToggle("AnimationsToggle", "الأنيميشن", new Vector2(0, -20),
                () => { SaveManager.AnimationsOn = !SaveManager.AnimationsOn; RefreshSettingsTexts(); });

            CreateSlider("MusicSlider", "صوت الموسيقى", new Vector2(0, -140),
                SaveManager.MusicVolume, v => { SaveManager.MusicVolume = v; ApplyAudio(); });
            CreateSlider("SfxSlider", "صوت المؤثرات", new Vector2(0, -240),
                SaveManager.SfxVolume, v => { SaveManager.SfxVolume = v; ApplyAudio(); });

            CreateButton("Theme0Button", _settingsPanel.transform, "القصر الملكي",
                new Vector2(-190, -350), new Vector2(200, 70), () => SetTheme(0));
            CreateButton("Theme1Button", _settingsPanel.transform, "العاج والذهب",
                new Vector2(0, -350), new Vector2(200, 70), () => SetTheme(1));
            CreateButton("Theme2Button", _settingsPanel.transform, "الزمرد الملكي",
                new Vector2(190, -350), new Vector2(200, 70), () => SetTheme(2));
            CreateButton("SettingsCloseButton", _settingsPanel.transform, "رجوع",
                new Vector2(0, -460), new Vector2(240, 70),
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
            title.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 420);

            int y = 300;
            foreach (var kv in ShopManager.Prices)
            {
                string id = kv.Key;
                string label = ShopManager.ArabicNames[id] + " — " + kv.Value + " عملة";
                CreateButton("Buy_" + id, _shopPanel.transform, label,
                    new Vector2(0, y), new Vector2(420, 80),
                    () =>
                    {
                        var shop = FindAnyObjectByType<ShopManager>();
                        bool ok = shop != null && shop.BuyBooster(id);
                        ShowToast(ok ? "تم الشراء" : "عملاتك لا تكفي");
                        RefreshHUD();
                    });
                y -= 110;
            }
            CreateButton("DailyBonusButton", _shopPanel.transform, "المكافأة اليومية +100",
                new Vector2(0, y), new Vector2(420, 80), () => ClaimDaily());
            CreateButton("ShopCloseButton", _shopPanel.transform, "رجوع",
                new Vector2(0, y - 110), new Vector2(240, 70),
                () => { _audio?.PlayClick(); ShowMenu(); });
        }

        // ---------------- Show / hide ----------------

        private void HideAll()
        {
            _menuPanel.SetActive(false);
            _mapPanel.SetActive(false);
            _gamePanel.SetActive(false);
            _winPanel.SetActive(false);
            _losePanel.SetActive(false);
            _settingsPanel.SetActive(false);
            _shopPanel.SetActive(false);
        }

        public void ShowMenu()
        {
            HideAll();
            _menuPanel.SetActive(true);
            if (_menuCoinsText != null)
                _menuCoinsText.text = ArabicText.Fix("عملاتك: " + SaveManager.Coins);
        }

        public void ShowMap()
        {
            HideAll();
            _mapPanel.SetActive(true);
            FindAnyObjectByType<LevelMapUI>()?.Refresh();
        }

        public void ShowGame()
        {
            HideAll();
            _gamePanel.SetActive(true);
        }

        public void ShowWin(int stars, int coins)
        {
            HideAll();
            _winPanel.SetActive(true);
            if (_winText != null)
                _winText.text = ArabicText.Fix("مبروك! فزت — " + stars + " نجوم، +" + coins + " عملة");
        }

        public void ShowLose()
        {
            HideAll();
            _losePanel.SetActive(true);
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
        }

        // ---------------- HUD / settings / theme ----------------

        public void RefreshHUD()
        {
            if (_game == null) return;
            if (_hudLevelText != null) _hudLevelText.text = ArabicText.Fix("المستوى " + _game.CurrentLevel);
            if (_hudScoreText != null)
                _hudScoreText.text = ArabicText.Fix("النقاط: " + _game.Score);
            if (_hudMovesText != null) _hudMovesText.text = ArabicText.Fix("الحركات: " + _game.MovesLeft);
            if (_hudGoalText != null) _hudGoalText.text = ArabicText.Fix(_game.GoalText);
            if (_hudCoinsText != null) _hudCoinsText.text = ArabicText.Fix("عملاتك: " + SaveManager.Coins);
        }

        public void SetChapterText(string text)
        {
            if (_mapChapterText != null) _mapChapterText.text = ArabicText.Fix(text);
        }

        public Transform LevelGrid => _levelGrid;

        public void ShowToast(string msg)
        {
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(ToastRoutine(msg));
        }

        private IEnumerator ToastRoutine(string msg)
        {
            _toastText.text = ArabicText.Fix(msg);
            _toastText.gameObject.SetActive(true);
            yield return new WaitForSeconds(1.6f);
            _toastText.gameObject.SetActive(false);
        }

        private void ClaimDaily()
        {
            var shop = FindAnyObjectByType<ShopManager>();
            bool ok = shop != null && shop.ClaimDailyBonus();
            ShowToast(ok ? "مبروك! +100 عملة" : "المكافأة اليومية تم أخذها اليوم");
            if (_menuCoinsText != null)
                _menuCoinsText.text = ArabicText.Fix("عملاتك: " + SaveManager.Coins);
        }

        private void RefreshSettingsTexts()
        {
            if (_musicToggleText != null)
                _musicToggleText.text = ArabicText.Fix("الموسيقى: " + (SaveManager.MusicOn ? "تشغيل" : "إيقاف"));
            if (_sfxToggleText != null)
                _sfxToggleText.text = ArabicText.Fix("المؤثرات: " + (SaveManager.SfxOn ? "تشغيل" : "إيقاف"));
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
