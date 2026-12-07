// Royal Candy — 9x9 match-3 board with per-level shape masks.
// BoardController state machine: Idle / Swapping / Resolving / Falling /
// Spawning / Checking. Input is locked outside Idle. Swap slide 0.15-0.2s,
// invalid swap springs back, match pop + per-jewel particles, floating
// score, cascade pitch ladder, special creation flash + ring, striped
// beam, explosive shockwave, colour-bomb sequential zaps (0.03s apart),
// idle hint pulse after 5s, shuffle animation when no moves are left.
// At least one possible move is guaranteed after every refill.
// Blockers live as cell data: golden jelly (multi-layer), frosting
// (1-5 layers), spreading chocolate, honey, licorice lock, candy-bomb
// countdown. Deliver goal: deliverable jewels collected at bottom exits.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class BoardManager : MonoBehaviour
    {
        public const int Rows = 9;
        public const int Cols = 9;

        public enum BoardState
        {
            Idle = 0,
            Swapping = 1,
            Resolving = 2,
            Falling = 3,
            Spawning = 4,
            Checking = 5
        }

        [SerializeField] private RectTransform _boardRoot;

        [System.NonSerialized]
        public Tile[,] Grid = new Tile[Rows, Cols];
        public BoardState State { get; private set; } = BoardState.Idle;
        public bool IsBusy => State != BoardState.Idle;
        public int JellyRemaining { get; private set; }
        public int DeliverRemaining { get; private set; }
        public int DeliverCollected { get; private set; }
        [System.NonSerialized]
        public Dictionary<JewelType, int> ClearedCounts = new Dictionary<JewelType, int>();

        public event System.Action OnBoardSettled;
        public event System.Action OnCandyBombExploded;

        private LevelDef _level;
        private LevelData _levelData;
        private Tile _selected;
        private float _tileSize;
        private bool[,] _playable = new bool[Rows, Cols];
        private int[,] _jellyLayers = new int[Rows, Cols];
        private int[,] _frosting = new int[Rows, Cols];
        private bool[,] _chocolate = new bool[Rows, Cols];
        private readonly Dictionary<Vector2Int, GameObject> _cellOverlays =
            new Dictionary<Vector2Int, GameObject>();
        private int _deliverToSpawn;
        private int _pendingDeliverSpawn;

        public enum TargetMode { None, Hammer, Bomb, StripedBrush, FreeSwitch }
        public TargetMode CurrentTargetMode { get; set; } = TargetMode.None;
        public bool FreeSwitchArmed { get; set; }

        private ScoreManager _score;
        private AudioManager _audio;
        private GameManager _game;
        private JuiceEffects _juice;
        private TutorialManager _tutorial;
        private float _idleTimer;
        private Tile _hintA;
        private Tile _hintB;
        private bool _chocolateClearedThisTurn;

        private void Awake()
        {
            _score = FindAnyObjectByType<ScoreManager>();
            _audio = FindAnyObjectByType<AudioManager>();
            _game = FindAnyObjectByType<GameManager>();
            _tutorial = FindAnyObjectByType<TutorialManager>();
            _juice = gameObject.GetComponent<JuiceEffects>();
            if (_juice == null) _juice = gameObject.AddComponent<JuiceEffects>();
            foreach (JewelType t in System.Enum.GetValues(typeof(JewelType)))
                ClearedCounts[t] = 0;
        }

        private void Update()
        {
            if (State != BoardState.Idle || _game == null || !_game.IsPlaying) return;
            _idleTimer += Time.deltaTime;
            if (_idleTimer >= 5f)
            {
                _idleTimer = 0f;
                ShowHint();
            }
        }

        public void SetBoardRoot(RectTransform rt)
        {
            if (rt != null)
            {
                _boardRoot = rt;
                if (_juice != null) _juice.SetBoardRoot(rt);
            }
        }

        // BoardRoot is created at runtime by UIManager.BuildGame(), which runs
        // after BoardManager.Awake(), so the Awake-time lookup can never find
        // it. Resolve it lazily here, every time a level is set up.
        private bool ResolveBoardRoot()
        {
            if (_boardRoot != null) return true;
            var ui = FindAnyObjectByType<UIManager>();
            if (ui != null && ui.BoardRoot != null)
            {
                _boardRoot = ui.BoardRoot;
                if (_juice != null) _juice.SetBoardRoot(_boardRoot);
                return true;
            }
            var rootObj = GameObject.Find("BoardRoot");
            if (rootObj != null)
            {
                _boardRoot = rootObj.GetComponent<RectTransform>();
                if (_juice != null) _juice.SetBoardRoot(_boardRoot);
                return _boardRoot != null;
            }
            return false;
        }

        public void SetupLevel(LevelDef level)
        {
            _level = level;
            _levelData = LevelData.FromDef(level);
            if (!ResolveBoardRoot())
            {
                Debug.LogError("[BoardManager] BoardRoot is missing — UIManager has not " +
                    "built the board yet. Level was not started.");
                return;
            }
            State = BoardState.Spawning;
            ClearBoardObjects();
            _playable = new bool[Rows, Cols];
            _jellyLayers = new int[Rows, Cols];
            _frosting = new int[Rows, Cols];
            _chocolate = new bool[Rows, Cols];
            JellyRemaining = 0;
            DeliverRemaining = level.DeliverCount;
            DeliverCollected = 0;
            _deliverToSpawn = level.DeliverCount;
            _pendingDeliverSpawn = 0;
            _idleTimer = 0f;
            foreach (JewelType t in System.Enum.GetValues(typeof(JewelType)))
                ClearedCounts[t] = 0;

            float boardPx = Mathf.Min(_boardRoot.rect.width, _boardRoot.rect.height);
            _tileSize = boardPx / Cols;

            BuildCellBackgrounds();

            // Jelly cells (multi-layer).
            var jellyCells = LevelGenerator.GetJellyCells(level, level.JellyCount);
            foreach (var cell in jellyCells)
            {
                _jellyLayers[cell.x, cell.y] = level.JellyLayers;
                JellyRemaining++;
                CreateCellOverlay(cell, JewelSpriteFactory.GetJellySprite(),
                    new Color(1f, 1f, 1f, 0.55f));
            }

            // Blockers from the level data.
            foreach (var b in level.Blockers)
            {
                if (!level.IsPlayable(b.Row, b.Col)) continue;
                switch (b.Kind)
                {
                    case BlockerKind.Frosting:
                        _frosting[b.Row, b.Col] = b.Layers;
                        CreateCellOverlay(new Vector2Int(b.Row, b.Col),
                            JewelSpriteFactory.GetBlockerSprite(BlockerKind.Frosting),
                            Color.white);
                        break;
                    case BlockerKind.Chocolate:
                        _chocolate[b.Row, b.Col] = true;
                        CreateCellOverlay(new Vector2Int(b.Row, b.Col),
                            JewelSpriteFactory.GetBlockerSprite(BlockerKind.Chocolate),
                            Color.white);
                        break;
                    case BlockerKind.Honey:
                    case BlockerKind.LicoriceLock:
                    case BlockerKind.CandyBomb:
                        break; // applied to the tile itself below
                }
            }

            // Tiles, avoiding any starting match. Level 1 is seeded so the
            // first swap is a guaranteed match (FTUE).
            bool isFirstLevel = level.Level == 1 && !SaveManager.TutorialSeen;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (!level.IsPlayable(r, c)) { _playable[r, c] = false; continue; }
                    _playable[r, c] = true;
                    Tile tile = CreateTile(r, c);
                    JewelType type;
                    do
                    {
                        type = RandomJewelType();
                    } while (CreatesMatch(r, c, type));
                    tile.SetType(type, SpecialType.None);
                    Grid[r, c] = tile;
                }
            }
            ApplyTileBlockers(level);
            if (isFirstLevel) SeedFirstMatch();
            else EnsurePossibleMove();

            // Pre-game colour bomb booster: start with one on the board.
            if (_game != null && _game.ColourBombStartArmed)
            {
                _game.ColourBombStartArmed = false;
                Tile spot = FindRandomTile();
                if (spot != null) spot.SetType(spot.Type, SpecialType.ColourBomb);
            }
            if (_tutorial != null && isFirstLevel)
            {
                _tutorial.BeginLevelOne();
                Vector2 a = CellPosition(_tutorial.FirstSwapA.x, _tutorial.FirstSwapA.y);
                Vector2 b = CellPosition(_tutorial.FirstSwapB.x, _tutorial.FirstSwapB.y);
                _tutorial.ShowGoldArrow(_boardRoot, _tileSize, a, b);
            }
            State = BoardState.Idle;
        }

        private void BuildCellBackgrounds()
        {
            // Dark palace board: gold glow behind, gold frame, checker cells.
            var glowObj = new GameObject("BoardGlow");
            glowObj.transform.SetParent(_boardRoot, false);
            var glowImg = glowObj.AddComponent<Image>();
            glowImg.color = ThemeManager.Current.Glow;
            glowImg.raycastTarget = false;
            var glowRt = glowObj.GetComponent<RectTransform>();
            glowRt.anchorMin = new Vector2(0.5f, 0.5f);
            glowRt.anchorMax = new Vector2(0.5f, 0.5f);
            glowRt.sizeDelta = new Vector2(_tileSize * Cols + 36, _tileSize * Rows + 36);
            glowRt.anchoredPosition = Vector2.zero;

            var frameObj = new GameObject("BoardFrame");
            frameObj.transform.SetParent(_boardRoot, false);
            var frameImg = frameObj.AddComponent<Image>();
            frameImg.color = ThemeManager.Current.BoardFrame;
            frameImg.raycastTarget = false;
            var frameRt = frameObj.GetComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0.5f, 0.5f);
            frameRt.anchorMax = new Vector2(0.5f, 0.5f);
            frameRt.sizeDelta = new Vector2(_tileSize * Cols + 14, _tileSize * Rows + 14);
            frameRt.anchoredPosition = Vector2.zero;
            var frameOutline = frameObj.AddComponent<Outline>();
            frameOutline.effectColor = JewelData.GoldDark;
            frameOutline.effectDistance = new Vector2(2f, -2f);

            var bgObj = new GameObject("BoardBackground");
            bgObj.transform.SetParent(_boardRoot, false);
            var bgImg = bgObj.AddComponent<Image>();
            bgImg.color = new Color(0.08f, 0.05f, 0.16f);
            bgImg.raycastTarget = false;
            var bgRt = bgObj.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0.5f, 0.5f);
            bgRt.anchorMax = new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = new Vector2(_tileSize * Cols, _tileSize * Rows);
            bgRt.anchoredPosition = Vector2.zero;

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (!_level.IsPlayable(r, c)) continue;
                    var cellObj = new GameObject("CellBg_" + r + "_" + c);
                    cellObj.transform.SetParent(_boardRoot, false);
                    var img = cellObj.AddComponent<Image>();
                    img.color = (r + c) % 2 == 0
                        ? ThemeManager.Current.CellLight
                        : ThemeManager.Current.CellDark;
                    img.raycastTarget = false;
                    var rt = cellObj.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(_tileSize * 0.96f, _tileSize * 0.96f);
                    rt.anchoredPosition = CellPosition(r, c);
                }
            }
        }

        private void CreateCellOverlay(Vector2Int cell, Sprite sprite, Color color)
        {
            var overlay = new GameObject("Overlay_" + cell.x + "_" + cell.y);
            overlay.transform.SetParent(_boardRoot, false);
            var img = overlay.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            var rt = overlay.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(_tileSize, _tileSize);
            rt.anchoredPosition = CellPosition(cell.x, cell.y);
            _cellOverlays[cell] = overlay;
        }

        private void ApplyTileBlockers(LevelDef level)
        {
            foreach (var b in level.Blockers)
            {
                if (!level.IsPlayable(b.Row, b.Col)) continue;
                Tile tile = Grid[b.Row, b.Col];
                if (tile == null) continue;
                if (b.Kind == BlockerKind.Honey || b.Kind == BlockerKind.LicoriceLock ||
                    b.Kind == BlockerKind.CandyBomb)
                {
                    tile.SetBlocker(b.Kind, b.Layers, b.Kind == BlockerKind.CandyBomb ? b.Layers : 0);
                }
            }
        }

        // Level 1: force a guaranteed first match. Put two of one colour
        // next to a pair of the same colour, one swap away.
        private void SeedFirstMatch()
        {
            // Row 1: R R [X] ... ; Row 2 col 2 = R, so swapping (1,2)<->(2,2) matches.
            JewelType a = JewelType.Ruby;
            JewelType b = JewelType.Topaz;
            SetSeedTile(1, 0, a);
            SetSeedTile(1, 1, a);
            SetSeedTile(1, 2, b);
            SetSeedTile(2, 2, a);
            if (_tutorial != null) _tutorial.RecordFirstSwap(1, 2, 2, 2);
            // Make sure the seed did not accidentally create a match already.
            if (FindMatches(out _, out _).Count > 0)
            {
                SetSeedTile(2, 2, JewelType.Emerald);
                SetSeedTile(2, 1, a);
                if (_tutorial != null) _tutorial.RecordFirstSwap(1, 2, 2, 1);
            }
        }

        private void SetSeedTile(int r, int c, JewelType type)
        {
            Tile t = Grid[r, c];
            if (t != null && _playable[r, c]) t.SetType(type, SpecialType.None);
        }

        private JewelType RandomJewelType()
        {
            int count = _level != null ? _level.ColorCount : 5;
            if (_level != null && _level.SpawnWeights != null)
            {
                float total = 0f;
                for (int i = 0; i < count; i++) total += _level.SpawnWeights[i];
                float roll = Random.Range(0f, total);
                float acc = 0f;
                for (int i = 0; i < count; i++)
                {
                    acc += _level.SpawnWeights[i];
                    if (roll <= acc) return (JewelType)i;
                }
            }
            return (JewelType)Random.Range(0, count);
        }

        private Tile FindRandomTile()
        {
            var options = new List<Tile>();
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    if (Grid[r, c] != null && _playable[r, c]) options.Add(Grid[r, c]);
            if (options.Count == 0) return null;
            return options[Random.Range(0, options.Count)];
        }

        private void ClearBoardObjects()
        {
            if (_boardRoot == null) return;
            foreach (Transform child in _boardRoot) Destroy(child.gameObject);
            _cellOverlays.Clear();
            _selected = null;
            StopHint();
        }

        private Tile CreateTile(int row, int col)
        {
            var go = new GameObject("Tile_" + row + "_" + col);
            go.transform.SetParent(_boardRoot, false);
            var img = go.AddComponent<Image>();
            img.raycastTarget = true;
            go.AddComponent<Button>();
            var tile = go.AddComponent<Tile>();
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(_tileSize * 0.92f, _tileSize * 0.92f);
            rt.anchoredPosition = CellPosition(row, col);
            tile.Setup(this, row, col);
            return tile;
        }

        public Vector2 CellPosition(int row, int col)
        {
            float x = (col - (Cols - 1) / 2f) * _tileSize;
            float y = ((Rows - 1) / 2f - row) * _tileSize;
            return new Vector2(x, y);
        }

        private bool CreatesMatch(int row, int col, JewelType type)
        {
            if (col >= 2 && Grid[row, col - 1] != null && Grid[row, col - 2] != null &&
                Grid[row, col - 1].Type == type && Grid[row, col - 2].Type == type)
                return true;
            if (row >= 2 && Grid[row - 1, col] != null && Grid[row - 2, col] != null &&
                Grid[row - 1, col].Type == type && Grid[row - 2, col].Type == type)
                return true;
            return false;
        }

        // ---------- Input ----------

        public void OnTileClicked(Tile tile)
        {
            if (State != BoardState.Idle || _game == null || !_game.IsPlaying) return;
            if (tile == null || !_playable[tile.Row, tile.Col]) return;
            ResetIdleTimer();

            if (CurrentTargetMode == TargetMode.Hammer)
            {
                CurrentTargetMode = TargetMode.None;
                StartCoroutine(ApplyHammer(tile));
                return;
            }
            if (CurrentTargetMode == TargetMode.Bomb)
            {
                CurrentTargetMode = TargetMode.None;
                StartCoroutine(ApplyBomb(tile));
                return;
            }
            if (CurrentTargetMode == TargetMode.StripedBrush)
            {
                CurrentTargetMode = TargetMode.None;
                tile.SetType(tile.Type, SpecialType.StripedHorizontal);
                _audio?.PlayShimmer();
                _juice?.SpecialFlash(CellPosition(tile.Row, tile.Col), JewelData.GoldLight);
                return;
            }

            if (_selected == null)
            {
                if (tile.IsLocked) { _game.ShowToast("هذه الجوهرة مقفلة"); return; }
                _selected = tile;
                tile.SetSelected(true);
                _audio?.PlayClick();
                return;
            }
            if (_selected == tile)
            {
                _selected.SetSelected(false);
                _selected = null;
                return;
            }
            if (Mathf.Abs(_selected.Row - tile.Row) + Mathf.Abs(_selected.Col - tile.Col) == 1)
            {
                Tile first = _selected;
                _selected.SetSelected(false);
                _selected = null;
                if (tile.IsLocked || first.IsLocked)
                {
                    _game.ShowToast("هذه الجوهرة مقفلة");
                    return;
                }
                if (FreeSwitchArmed)
                {
                    FreeSwitchArmed = false;
                    StartCoroutine(TryFreeSwitch(first, tile));
                }
                else
                {
                    StartCoroutine(TrySwap(first, tile));
                }
            }
            else
            {
                _selected.SetSelected(false);
                if (tile.IsLocked) { _selected = null; return; }
                _selected = tile;
                tile.SetSelected(true);
            }
        }

        private void ResetIdleTimer()
        {
            _idleTimer = 0f;
            StopHint();
        }

        private void StopHint()
        {
            if (_hintA != null) _hintA.StopHintPulse();
            if (_hintB != null) _hintB.StopHintPulse();
            _hintA = null;
            _hintB = null;
        }

        private void ShowHint()
        {
            if (!FindPossibleMove(out Tile a, out Tile b)) return;
            _hintA = a;
            _hintB = b;
            a.StartHintPulse();
            b.StartHintPulse();
        }

        private IEnumerator TrySwap(Tile a, Tile b)
        {
            State = BoardState.Swapping;
            _audio?.PlaySwapSwish();
            SwapTiles(a, b);
            yield return AnimateSwap(a, b);
            var matches = FindMatches(out Tile specialTile, out SpecialType special);
            if (matches.Count == 0)
            {
                // Invalid swap springs back; no move is lost.
                SwapTiles(a, b);
                yield return AnimateSwap(a, b);
                State = BoardState.Idle;
                yield break;
            }
            _game?.ConsumeMove();
            TickCandyBombs();
            _chocolateClearedThisTurn = false;
            if (_tutorial != null && _tutorial.IsFirstLevel)
                _tutorial.MarkTutorialDone();
            if (_audio != null) _audio.PlaySwap();
            if (specialTile != null) matches.Remove(specialTile);
            yield return ResolveBoard(matches, specialTile, special);
            State = BoardState.Idle;
            OnBoardSettled?.Invoke();
        }

        private IEnumerator TryFreeSwitch(Tile a, Tile b)
        {
            State = BoardState.Swapping;
            SwapTiles(a, b);
            yield return AnimateSwap(a, b);
            var matches = FindMatches(out Tile specialTile, out SpecialType special);
            if (matches.Count > 0)
            {
                if (specialTile != null) matches.Remove(specialTile);
                yield return ResolveBoard(matches, specialTile, special);
            }
            State = BoardState.Idle;
            OnBoardSettled?.Invoke();
        }

        private void SwapTiles(Tile a, Tile b)
        {
            Grid[a.Row, a.Col] = b;
            Grid[b.Row, b.Col] = a;
            int r = a.Row, c = a.Col;
            a.Row = b.Row; a.Col = b.Col;
            b.Row = r; b.Col = c;
        }

        private IEnumerator AnimateSwap(Tile a, Tile b)
        {
            float dur = SaveManager.AnimationsOn ? 0.18f : 0f;
            if (dur <= 0f)
            {
                a.Rect.anchoredPosition = CellPosition(a.Row, a.Col);
                b.Rect.anchoredPosition = CellPosition(b.Row, b.Col);
                yield break;
            }
            Coroutine ca = StartCoroutine(a.MoveTo(CellPosition(a.Row, a.Col), dur));
            Coroutine cb = StartCoroutine(b.MoveTo(CellPosition(b.Row, b.Col), dur));
            yield return ca;
            yield return cb;
        }

        // ---------- Matching ----------

        // Returns matched tiles; also reports a special to create.
        // Specials are decided BEFORE deleting, so the special spawns at the
        // correct cell (last-swapped cell for striped/colour bomb,
        // intersection for explosive).
        private HashSet<Tile> FindMatches(out Tile specialTile, out SpecialType special)
        {
            var matched = new HashSet<Tile>();
            specialTile = null;
            special = SpecialType.None;
            var horizontalRuns = new List<List<Tile>>();
            var verticalRuns = new List<List<Tile>>();

            for (int r = 0; r < Rows; r++)
            {
                int c = 0;
                while (c < Cols)
                {
                    Tile t = Grid[r, c];
                    if (t == null || t.Type == JewelType.None || !_playable[r, c]) { c++; continue; }
                    int len = 1;
                    while (c + len < Cols && Grid[r, c + len] != null &&
                           _playable[r, c + len] &&
                           Grid[r, c + len].Type == t.Type) len++;
                    if (len >= 3)
                    {
                        var run = new List<Tile>();
                        for (int i = 0; i < len; i++) run.Add(Grid[r, c + i]);
                        horizontalRuns.Add(run);
                        foreach (Tile x in run) matched.Add(x);
                    }
                    c += len;
                }
            }
            for (int c = 0; c < Cols; c++)
            {
                int r = 0;
                while (r < Rows)
                {
                    Tile t = Grid[r, c];
                    if (t == null || t.Type == JewelType.None || !_playable[r, c]) { r++; continue; }
                    int len = 1;
                    while (r + len < Rows && Grid[r + len, c] != null &&
                           _playable[r + len, c] &&
                           Grid[r + len, c].Type == t.Type) len++;
                    if (len >= 3)
                    {
                        var run = new List<Tile>();
                        for (int i = 0; i < len; i++) run.Add(Grid[r + i, c]);
                        verticalRuns.Add(run);
                        foreach (Tile x in run) matched.Add(x);
                    }
                    r += len;
                }
            }

            // L/T intersection -> explosive.
            foreach (Tile t in matched)
            {
                bool inH = false, inV = false;
                foreach (var run in horizontalRuns) if (run.Contains(t)) inH = true;
                foreach (var run in verticalRuns) if (run.Contains(t)) inV = true;
                if (inH && inV) { specialTile = t; special = SpecialType.Explosive; return matched; }
            }
            // Longest run decides the special.
            List<Tile> best = null;
            bool bestHorizontal = true;
            foreach (var run in horizontalRuns)
                if (run.Count >= 4 && (best == null || run.Count > best.Count)) { best = run; bestHorizontal = true; }
            foreach (var run in verticalRuns)
                if (run.Count >= 4 && (best == null || run.Count > best.Count)) { best = run; bestHorizontal = false; }
            if (best != null)
            {
                specialTile = best[best.Count / 2];
                special = best.Count >= 5 ? SpecialType.ColourBomb :
                    (bestHorizontal ? SpecialType.StripedHorizontal : SpecialType.StripedVertical);
            }
            return matched;
        }

        private IEnumerator ResolveBoard(HashSet<Tile> firstMatches, Tile specialTile, SpecialType special)
        {
            int combo = 0;
            int clearedThisMove = 0;
            var matches = firstMatches;
            Tile pendingSpecialTile = specialTile;
            SpecialType pendingSpecial = special;

            while (matches != null && matches.Count > 0)
            {
                State = BoardState.Resolving;
                combo++;
                var expanded = new HashSet<Tile>(matches);
                foreach (Tile t in matches)
                {
                    if (t == null) continue;
                    if (t.Special == SpecialType.StripedHorizontal)
                    {
                        for (int colIdx = 0; colIdx < Cols; colIdx++)
                            if (Grid[t.Row, colIdx] != null)
                            {
                                expanded.Add(Grid[t.Row, colIdx]);
                                _juice?.Beam(CellPosition(t.Row, t.Col),
                                    CellPosition(t.Row, colIdx), JewelData.GetColor(t.Type));
                            }
                    }
                    else if (t.Special == SpecialType.StripedVertical)
                    {
                        for (int rowIdx = 0; rowIdx < Rows; rowIdx++)
                            if (Grid[rowIdx, t.Col] != null)
                            {
                                expanded.Add(Grid[rowIdx, t.Col]);
                                _juice?.Beam(CellPosition(t.Row, t.Col),
                                    CellPosition(rowIdx, t.Col), JewelData.GetColor(t.Type));
                            }
                    }
                    else if (t.Special == SpecialType.Explosive)
                    {
                        _juice?.Shockwave(CellPosition(t.Row, t.Col));
                        _audio?.PlayBoom();
                        for (int er = t.Row - 1; er <= t.Row + 1; er++)
                            for (int ec = t.Col - 1; ec <= t.Col + 1; ec++)
                                if (er >= 0 && er < Rows && ec >= 0 && ec < Cols && Grid[er, ec] != null)
                                    expanded.Add(Grid[er, ec]);
                    }
                    else if (t.Special == SpecialType.ColourBomb)
                    {
                        JewelType target = MostCommonColour(matches);
                        _audio?.PlayZap();
                        yield return ZapColourBomb(t, target, expanded);
                    }
                }
                expanded.RemoveWhere(t => t == null);

                // Create the pending special on its tile instead of clearing it.
                if (pendingSpecialTile != null && pendingSpecial != SpecialType.None &&
                    expanded.Contains(pendingSpecialTile))
                {
                    JewelType keepType = pendingSpecialTile.Type;
                    expanded.Remove(pendingSpecialTile);
                    pendingSpecialTile.SetType(keepType, pendingSpecial);
                    _score?.AddSpecialBonus(200);
                    _audio?.PlayShimmer();
                    _juice?.SpecialFlash(CellPosition(pendingSpecialTile.Row, pendingSpecialTile.Col),
                        JewelData.GoldLight);
                }
                pendingSpecialTile = null;
                pendingSpecial = SpecialType.None;

                clearedThisMove += expanded.Count;
                _score?.AddCleared(expanded.Count, combo);
                _audio?.PlayMatch(combo);
                if (SaveManager.HapticsOn) Handheld.Vibrate();

                // Pop juice: particles + floating score per match position.
                // Pop first, THEN clear (destroying the tile kills its pop).
                foreach (Tile t in expanded)
                {
                    if (t == null) continue;
                    Vector2 pos = CellPosition(t.Row, t.Col);
                    _juice?.PopBurst(pos, JewelSpriteFactory.GetSprite(t.Type, SpecialType.None),
                        JewelData.GetColor(t.Type), 5);
                    StartCoroutine(t.PlayPop());
                }
                if (expanded.Count > 0)
                {
                    Tile first = null;
                    foreach (Tile t in expanded) { first = t; break; }
                    if (first != null)
                        _juice?.FloatingText(CellPosition(first.Row, first.Col),
                            "+" + (expanded.Count * 60), JewelData.GoldLight);
                }

                yield return new WaitForSeconds(SaveManager.AnimationsOn ? 0.12f : 0.02f);
                foreach (Tile t in expanded) ClearTile(t);
                yield return DropAndRefill();
                State = BoardState.Checking;
                matches = FindMatches(out Tile nextSpecial, out SpecialType nextType);
                pendingSpecialTile = nextSpecial;
                pendingSpecial = nextType;
                if (matches.Count > 0 && pendingSpecialTile != null) matches.Remove(pendingSpecialTile);
            }

            // Praise ladder for this move (own original words).
            if (clearedThisMove > 0 && _audio != null)
            {
                string praise = _audio.PraiseForCleared(clearedThisMove);
                if (!string.IsNullOrEmpty(praise))
                {
                    _audio.PlayPraise(praise);
                    FindAnyObjectByType<UIManager>()?.ShowPraise(praise);
                }
            }
            _score?.ResetCombo();
            SpreadChocolate();
            CollectDeliveries();
            if (!HasPossibleMoves()) yield return ShuffleBoard();
            State = BoardState.Idle;
        }

        // Colour bomb: zap every jewel of the target colour, one by one,
        // 0.03s apart — not all at once.
        private IEnumerator ZapColourBomb(Tile bomb, JewelType target, HashSet<Tile> expanded)
        {
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    Tile t = Grid[r, c];
                    if (t != null && t.Type == target)
                    {
                        expanded.Add(t);
                        _juice?.Beam(CellPosition(bomb.Row, bomb.Col),
                            CellPosition(r, c), JewelData.GoldLight);
                        yield return new WaitForSeconds(0.03f);
                    }
                }
            }
        }

        private JewelType MostCommonColour(HashSet<Tile> tiles)
        {
            var counts = new Dictionary<JewelType, int>();
            foreach (Tile t in tiles)
            {
                if (t == null || t.Type == JewelType.None) continue;
                if (!counts.ContainsKey(t.Type)) counts[t.Type] = 0;
                counts[t.Type]++;
            }
            JewelType best = JewelType.Ruby;
            int bestCount = -1;
            foreach (var kv in counts)
                if (kv.Value > bestCount) { bestCount = kv.Value; best = kv.Key; }
            return best;
        }

        private void ClearTile(Tile t)
        {
            if (t == null) return;
            if (t.Type != JewelType.None && ClearedCounts.ContainsKey(t.Type))
                ClearedCounts[t.Type]++;
            int r = t.Row, c = t.Col;
            // Jelly under the cleared jewel: 1 layer per match on the cell.
            if (_jellyLayers[r, c] > 0)
            {
                _jellyLayers[r, c]--;
                if (_jellyLayers[r, c] <= 0)
                {
                    JellyRemaining--;
                    var key = new Vector2Int(r, c);
                    if (_cellOverlays.TryGetValue(key, out GameObject overlay) &&
                        overlay != null && overlay.name.StartsWith("Overlay_"))
                    {
                        // Only remove the jelly overlay if no frosting shares the cell.
                        if (_frosting[r, c] <= 0)
                        {
                            Destroy(overlay);
                            _cellOverlays.Remove(key);
                        }
                    }
                }
                _score?.AddSpecialBonus(100);
            }
            // Adjacent blockers take 1 hit from this clear.
            DamageAdjacentBlockers(r, c);
            Grid[r, c] = null;
            Destroy(t.gameObject);
        }

        private void DamageAdjacentBlockers(int r, int c)
        {
            int[] dr = { -1, 1, 0, 0 };
            int[] dc = { 0, 0, -1, 1 };
            for (int i = 0; i < 4; i++)
            {
                int nr = r + dr[i], nc = c + dc[i];
                if (nr < 0 || nr >= Rows || nc < 0 || nc >= Cols) continue;
                if (_frosting[nr, nc] > 0)
                {
                    _frosting[nr, nc]--;
                    _chocolateClearedThisTurn = true;
                    _audio?.PlayBlockerThud();
                    if (_frosting[nr, nc] <= 0)
                    {
                        var key = new Vector2Int(nr, nc);
                        if (_cellOverlays.TryGetValue(key, out GameObject overlay) && overlay != null)
                        {
                            Destroy(overlay);
                            _cellOverlays.Remove(key);
                        }
                    }
                }
                if (_chocolate[nr, nc])
                {
                    _chocolate[nr, nc] = false;
                    _chocolateClearedThisTurn = true;
                    var key = new Vector2Int(nr, nc);
                    if (_cellOverlays.TryGetValue(key, out GameObject overlay) && overlay != null)
                    {
                        Destroy(overlay);
                        _cellOverlays.Remove(key);
                    }
                }
                Tile neighbour = Grid[nr, nc];
                if (neighbour != null && neighbour.HoneyLayers > 0)
                {
                    neighbour.HoneyLayers--;
                    if (neighbour.HoneyLayers <= 0)
                    {
                        neighbour.IsLocked = false;
                        neighbour.SetBlocker(BlockerKind.None, 0, 0);
                    }
                }
                if (neighbour != null && neighbour.IsLocked && neighbour.HoneyLayers <= 0 &&
                    neighbour.BombCountdown <= 0)
                {
                    neighbour.IsLocked = false;
                    neighbour.SetBlocker(BlockerKind.None, 0, 0);
                }
            }
        }

        private void TickCandyBombs()
        {
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    Tile t = Grid[r, c];
                    if (t != null && t.BombCountdown > 0)
                    {
                        t.BombCountdown--;
                        t.SetBlocker(BlockerKind.CandyBomb, 0, t.BombCountdown);
                        if (t.BombCountdown <= 0)
                        {
                            OnCandyBombExploded?.Invoke();
                            return;
                        }
                    }
                }
            }
        }

        // Chocolate spreads 1 tile per turn if none was cleared that turn.
        private void SpreadChocolate()
        {
            if (_chocolateClearedThisTurn) return;
            var spreads = new List<Vector2Int>();
            int[] dr = { -1, 1, 0, 0 };
            int[] dc = { 0, 0, -1, 1 };
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (!_chocolate[r, c]) continue;
                    for (int i = 0; i < 4; i++)
                    {
                        int nr = r + dr[i], nc = c + dc[i];
                        if (nr < 0 || nr >= Rows || nc < 0 || nc >= Cols) continue;
                        if (!_playable[nr, nc] || _chocolate[nr, nc]) continue;
                        if (Grid[nr, nc] != null)
                        {
                            spreads.Add(new Vector2Int(nr, nc));
                            break;
                        }
                    }
                }
            }
            foreach (var cell in spreads)
            {
                _chocolate[cell.x, cell.y] = true;
                CreateCellOverlay(cell, JewelSpriteFactory.GetBlockerSprite(BlockerKind.Chocolate),
                    Color.white);
            }
        }

        // Deliverable jewels that reached the bottom row leave the board.
        private void CollectDeliveries()
        {
            if (_level == null || _level.Goal != GoalType.Deliver) return;
            for (int c = 0; c < Cols; c++)
            {
                Tile t = Grid[Rows - 1, c];
                if (t != null && t.IsDeliverable)
                {
                    DeliverCollected++;
                    DeliverRemaining = Mathf.Max(0, DeliverRemaining - 1);
                    _juice?.PopBurst(CellPosition(Rows - 1, c),
                        JewelSpriteFactory.GetSprite(t.Type, SpecialType.None),
                        JewelData.GoldLight, 8);
                    Grid[Rows - 1, c] = null;
                    Destroy(t.gameObject);
                }
            }
        }

        private IEnumerator DropAndRefill()
        {
            State = BoardState.Falling;
            var moveCoroutines = new List<Coroutine>();
            for (int c = 0; c < Cols; c++)
            {
                int writeRow = Rows - 1;
                for (int r = Rows - 1; r >= 0; r--)
                {
                    if (!_playable[r, c]) continue;
                    if (Grid[r, c] != null)
                    {
                        // Skip holes: fall to the lowest playable cell.
                        while (writeRow >= 0 && !_playable[writeRow, c]) writeRow--;
                        if (writeRow < 0) break;
                        if (writeRow != r)
                        {
                            Tile t = Grid[r, c];
                            Grid[writeRow, c] = t;
                            Grid[r, c] = null;
                            t.Row = writeRow;
                            moveCoroutines.Add(StartCoroutine(
                                t.MoveTo(CellPosition(writeRow, c),
                                SaveManager.AnimationsOn ? 0.18f : 0f)));
                        }
                        writeRow--;
                    }
                }
                State = BoardState.Spawning;
                for (int r = writeRow; r >= 0; r--)
                {
                    if (!_playable[r, c]) continue;
                    Tile tile = CreateTile(r, c);
                    JewelType type = RandomJewelType();
                    tile.SetType(type, SpecialType.None);
                    // Deliver goal: some fresh jewels are deliverable.
                    if (_level != null && _level.Goal == GoalType.Deliver &&
                        _deliverToSpawn > 0 && type == _level.CollectType &&
                        Random.Range(0, 3) == 0)
                    {
                        tile.IsDeliverable = true;
                        _deliverToSpawn--;
                    }
                    Grid[r, c] = tile;
                    Vector2 target = CellPosition(r, c);
                    tile.Rect.anchoredPosition = target + new Vector2(0, _tileSize * (writeRow - r + 2));
                    moveCoroutines.Add(StartCoroutine(
                        tile.MoveTo(target, SaveManager.AnimationsOn ? 0.22f : 0f)));
                }
            }
            foreach (var co in moveCoroutines) yield return co;
            State = BoardState.Checking;
        }

        private bool HasPossibleMoves()
        {
            return FindPossibleMove(out _, out _);
        }

        private bool FindPossibleMove(out Tile a, out Tile b)
        {
            a = null;
            b = null;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (!_playable[r, c] || Grid[r, c] == null) continue;
                    if (c + 1 < Cols && SwapCreatesMatch(r, c, r, c + 1))
                    {
                        a = Grid[r, c]; b = Grid[r, c + 1];
                        return true;
                    }
                    if (r + 1 < Rows && SwapCreatesMatch(r, c, r + 1, c))
                    {
                        a = Grid[r, c]; b = Grid[r + 1, c];
                        return true;
                    }
                }
            }
            return false;
        }

        private void EnsurePossibleMove()
        {
            if (HasPossibleMoves() && FindMatches(out _, out _).Count == 0) return;
            // Re-seed types until a move exists and no match is pre-placed.
            for (int attempt = 0; attempt < 40; attempt++)
            {
                for (int r = 0; r < Rows; r++)
                    for (int c = 0; c < Cols; c++)
                        if (Grid[r, c] != null)
                            Grid[r, c].SetType(RandomJewelType(), SpecialType.None);
                if (HasPossibleMoves() && FindMatches(out _, out _).Count == 0) return;
            }
        }

        private bool SwapCreatesMatch(int r1, int c1, int r2, int c2)
        {
            Tile a = Grid[r1, c1], b = Grid[r2, c2];
            if (a == null || b == null) return false;
            if (a.IsLocked || b.IsLocked) return false;
            if (!_playable[r1, c1] || !_playable[r2, c2]) return false;
            if (_frosting[r1, c1] > 0 || _frosting[r2, c2] > 0) return false;
            if (_chocolate[r1, c1] || _chocolate[r2, c2]) return false;
            Grid[r1, c1] = b; Grid[r2, c2] = a;
            bool result = FindMatches(out _, out _).Count > 0;
            Grid[r1, c1] = a; Grid[r2, c2] = b;
            return result;
        }

        private IEnumerator ShuffleBoard()
        {
            State = BoardState.Checking;
            _audio?.PlayShuffle();
            _game?.ShowToast("لا توجد حركات — يتم الخلط");
            // Animate: shrink all tiles, then re-deal.
            var tiles = new List<Tile>();
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    if (Grid[r, c] != null) tiles.Add(Grid[r, c]);
            foreach (Tile t in tiles)
                StartCoroutine(t.PlayPop());
            yield return new WaitForSeconds(SaveManager.AnimationsOn ? 0.25f : 0.02f);

            var types = new List<JewelType>();
            var specials = new List<SpecialType>();
            foreach (Tile t in tiles)
            {
                types.Add(t.Type);
                specials.Add(t.Special);
            }
            for (int attempt = 0; attempt < 30; attempt++)
            {
                for (int i = types.Count - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (types[i], types[j]) = (types[j], types[i]);
                    (specials[i], specials[j]) = (specials[j], specials[i]);
                }
                int idx = 0;
                foreach (Tile t in tiles)
                {
                    t.SetType(types[idx], specials[idx]);
                    idx++;
                }
                if (FindMatches(out _, out _).Count == 0 && HasPossibleMoves()) break;
            }
            foreach (Tile t in tiles) t.transform.localScale = Vector3.one;
            State = BoardState.Idle;
            yield break;
        }

        // ---------- Boosters ----------

        private IEnumerator ApplyHammer(Tile tile)
        {
            State = BoardState.Resolving;
            _audio?.PlayBlockerThud();
            _juice?.Shockwave(CellPosition(tile.Row, tile.Col));
            int r = tile.Row, c = tile.Col;
            if (_frosting[r, c] > 0)
            {
                _frosting[r, c] = 0;
                var key = new Vector2Int(r, c);
                if (_cellOverlays.TryGetValue(key, out GameObject overlay) && overlay != null)
                {
                    Destroy(overlay);
                    _cellOverlays.Remove(key);
                }
            }
            else if (_chocolate[r, c])
            {
                _chocolate[r, c] = false;
                var key = new Vector2Int(r, c);
                if (_cellOverlays.TryGetValue(key, out GameObject overlay) && overlay != null)
                {
                    Destroy(overlay);
                    _cellOverlays.Remove(key);
                }
            }
            else
            {
                _score?.AddCleared(1, 1);
                ClearTile(tile);
                yield return DropAndRefill();
            }
            State = BoardState.Idle;
            OnBoardSettled?.Invoke();
        }

        private IEnumerator ApplyBomb(Tile tile)
        {
            State = BoardState.Resolving;
            var set = new HashSet<Tile>();
            for (int r = tile.Row - 1; r <= tile.Row + 1; r++)
                for (int c = tile.Col - 1; c <= tile.Col + 1; c++)
                    if (r >= 0 && r < Rows && c >= 0 && c < Cols && Grid[r, c] != null)
                        set.Add(Grid[r, c]);
            _juice?.Shockwave(CellPosition(tile.Row, tile.Col));
            _audio?.PlayBoom();
            _score?.AddCleared(set.Count, 1);
            foreach (Tile t in set) ClearTile(t);
            yield return new WaitForSeconds(0.15f);
            yield return DropAndRefill();
            State = BoardState.Idle;
            OnBoardSettled?.Invoke();
        }

        public void ShuffleByBooster()
        {
            if (State != BoardState.Idle) return;
            StartCoroutine(ShuffleBoard());
        }
    }
}
