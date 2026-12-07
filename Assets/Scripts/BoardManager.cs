// Royal Candy — 8x8 match-3 board.
// Swap by clicking a tile then an adjacent tile. Matches of 3+ clear,
// cascades fall and refill, specials trigger, jelly/collect goals tracked.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class BoardManager : MonoBehaviour
    {
        public const int Rows = 8;
        public const int Cols = 8;

        [SerializeField] private RectTransform _boardRoot;

        [System.NonSerialized]
        public Tile[,] Grid = new Tile[Rows, Cols];
        public bool IsBusy { get; private set; }
        public int JellyRemaining { get; private set; }
        [System.NonSerialized]
        public Dictionary<JewelType, int> ClearedCounts = new Dictionary<JewelType, int>();

        public event System.Action OnBoardSettled;

        private LevelDef _level;
        private Tile _selected;
        private float _tileSize;
        private bool[,] _jelly = new bool[Rows, Cols];
        private readonly Dictionary<Vector2Int, GameObject> _jellyOverlays =
            new Dictionary<Vector2Int, GameObject>();

        public enum TargetMode { None, Hammer, Bomb }
        public TargetMode CurrentTargetMode { get; set; } = TargetMode.None;

        private ScoreManager _score;
        private AudioManager _audio;
        private GameManager _game;

        private void Awake()
        {
            _score = FindAnyObjectByType<ScoreManager>();
            _audio = FindAnyObjectByType<AudioManager>();
            _game = FindAnyObjectByType<GameManager>();
            // BoardRoot is built later by UIManager; see ResolveBoardRoot().
            foreach (JewelType t in System.Enum.GetValues(typeof(JewelType)))
                ClearedCounts[t] = 0;
        }

        public void SetBoardRoot(RectTransform rt)
        {
            if (rt != null) _boardRoot = rt;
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
                return true;
            }
            var rootObj = GameObject.Find("BoardRoot");
            if (rootObj != null)
            {
                _boardRoot = rootObj.GetComponent<RectTransform>();
                return _boardRoot != null;
            }
            return false;
        }

        public void SetupLevel(LevelDef level)
        {
            _level = level;
            if (!ResolveBoardRoot())
            {
                Debug.LogError("[BoardManager] BoardRoot is missing — UIManager has not " +
                    "built the board yet. Level was not started.");
                return;
            }
            ClearBoardObjects();
            _jelly = new bool[Rows, Cols];
            JellyRemaining = 0;
            foreach (JewelType t in System.Enum.GetValues(typeof(JewelType)))
                ClearedCounts[t] = 0;

            float boardPx = Mathf.Min(_boardRoot.rect.width, _boardRoot.rect.height);
            _tileSize = boardPx / Cols;

            // Jelly cells.
            var jellyCells = LevelGenerator.GetJellyCells(level.Level, level.JellyCount);
            foreach (var cell in jellyCells)
            {
                _jelly[cell.x, cell.y] = true;
                JellyRemaining++;
                var overlay = new GameObject("Jelly_" + cell.x + "_" + cell.y);
                overlay.transform.SetParent(_boardRoot, false);
                var img = overlay.AddComponent<Image>();
                img.sprite = JewelSpriteFactory.GetJellySprite();
                img.raycastTarget = false;
                var rt = overlay.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(_tileSize, _tileSize);
                rt.anchoredPosition = CellPosition(cell.x, cell.y);
                _jellyOverlays[cell] = overlay;
            }

            // Tiles, avoiding any starting match.
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    Tile tile = CreateTile(r, c);
                    JewelType type;
                    do
                    {
                        type = (JewelType)Random.Range(0, _level.ColorCount);
                    } while (CreatesMatch(r, c, type));
                    tile.SetType(type, SpecialType.None);
                    Grid[r, c] = tile;
                }
            }
        }

        private void ClearBoardObjects()
        {
            if (_boardRoot == null) return;
            foreach (Transform child in _boardRoot) Destroy(child.gameObject);
            _jellyOverlays.Clear();
            _selected = null;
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
            rt.sizeDelta = new Vector2(_tileSize * 0.96f, _tileSize * 0.96f);
            rt.anchoredPosition = CellPosition(row, col);
            tile.Setup(this, row, col);
            return tile;
        }

        private Vector2 CellPosition(int row, int col)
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
            if (IsBusy || _game == null || !_game.IsPlaying) return;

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

            if (_selected == null)
            {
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
                StartCoroutine(TrySwap(first, tile));
            }
            else
            {
                _selected.SetSelected(false);
                _selected = tile;
                tile.SetSelected(true);
            }
        }

        private IEnumerator TrySwap(Tile a, Tile b)
        {
            IsBusy = true;
            SwapTiles(a, b);
            yield return AnimateSwap(a, b);
            var matches = FindMatches(out Tile specialTile, out SpecialType special);
            if (matches.Count == 0)
            {
                SwapTiles(a, b);
                yield return AnimateSwap(a, b);
                IsBusy = false;
                yield break;
            }
            _game?.ConsumeMove();
            if (_audio != null) _audio.PlaySwap();
            if (specialTile != null) matches.Remove(specialTile);
            yield return ResolveBoard(matches, specialTile, special);
            IsBusy = false;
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
            float dur = SaveManager.AnimationsOn ? 0.15f : 0f;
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
                    if (t == null || t.Type == JewelType.None) { c++; continue; }
                    int len = 1;
                    while (c + len < Cols && Grid[r, c + len] != null &&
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
                    if (t == null || t.Type == JewelType.None) { r++; continue; }
                    int len = 1;
                    while (r + len < Rows && Grid[r + len, c] != null &&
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
            var matches = firstMatches;
            Tile pendingSpecialTile = specialTile;
            SpecialType pendingSpecial = special;

            while (matches != null && matches.Count > 0)
            {
                combo++;
                // Expand matches through triggered specials on the board.
                var expanded = new HashSet<Tile>(matches);
                foreach (Tile t in matches)
                {
                    if (t.Special == SpecialType.StripedHorizontal)
                    {
                        for (int colIdx = 0; colIdx < Cols; colIdx++) expanded.Add(Grid[t.Row, colIdx]);
                    }
                    else if (t.Special == SpecialType.StripedVertical)
                    {
                        for (int rowIdx = 0; rowIdx < Rows; rowIdx++) expanded.Add(Grid[rowIdx, t.Col]);
                    }
                    else if (t.Special == SpecialType.Explosive)
                    {
                        for (int er = t.Row - 1; er <= t.Row + 1; er++)
                        {
                            for (int ec = t.Col - 1; ec <= t.Col + 1; ec++)
                            {
                                if (er >= 0 && er < Rows && ec >= 0 && ec < Cols) expanded.Add(Grid[er, ec]);
                            }
                        }
                    }
                    else if (t.Special == SpecialType.ColourBomb)
                    {
                        JewelType target = MostCommonColour(matches);
                        for (int br = 0; br < Rows; br++)
                        {
                            for (int bc = 0; bc < Cols; bc++)
                            {
                                if (Grid[br, bc] != null && Grid[br, bc].Type == target) expanded.Add(Grid[br, bc]);
                            }
                        }
                    }
                }
                expanded.RemoveWhere(t => t == null);

                _score?.AddCleared(expanded.Count, combo);
                _audio?.PlayMatch(combo);

                // Create the pending special on its tile instead of clearing it.
                if (pendingSpecialTile != null && pendingSpecial != SpecialType.None &&
                    expanded.Contains(pendingSpecialTile))
                {
                    JewelType keepType = pendingSpecialTile.Type;
                    expanded.Remove(pendingSpecialTile);
                    pendingSpecialTile.SetType(keepType, pendingSpecial);
                    _score?.AddSpecialBonus(200);
                }
                pendingSpecialTile = null;
                pendingSpecial = SpecialType.None;

                foreach (Tile t in expanded) ClearTile(t);
                yield return new WaitForSeconds(SaveManager.AnimationsOn ? 0.18f : 0.02f);
                yield return DropAndRefill();
                matches = FindMatches(out Tile nextSpecial, out SpecialType nextType);
                pendingSpecialTile = nextSpecial;
                pendingSpecial = nextType;
                if (matches.Count > 0) matches.Remove(pendingSpecialTile);
            }
            _score?.ResetCombo();
            if (!HasPossibleMoves()) yield return ShuffleBoard();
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
            if (_jelly[t.Row, t.Col])
            {
                _jelly[t.Row, t.Col] = false;
                JellyRemaining--;
                var key = new Vector2Int(t.Row, t.Col);
                if (_jellyOverlays.TryGetValue(key, out GameObject overlay))
                {
                    Destroy(overlay);
                    _jellyOverlays.Remove(key);
                }
            }
            Grid[t.Row, t.Col] = null;
            Destroy(t.gameObject);
        }

        private IEnumerator DropAndRefill()
        {
            var moveCoroutines = new List<Coroutine>();
            for (int c = 0; c < Cols; c++)
            {
                int writeRow = Rows - 1;
                for (int r = Rows - 1; r >= 0; r--)
                {
                    if (Grid[r, c] != null)
                    {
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
                for (int r = writeRow; r >= 0; r--)
                {
                    Tile tile = CreateTile(r, c);
                    tile.SetType((JewelType)Random.Range(0, _level.ColorCount), SpecialType.None);
                    Grid[r, c] = tile;
                    Vector2 target = CellPosition(r, c);
                    tile.Rect.anchoredPosition = target + new Vector2(0, _tileSize * (writeRow - r + 2));
                    moveCoroutines.Add(StartCoroutine(
                        tile.MoveTo(target, SaveManager.AnimationsOn ? 0.22f : 0f)));
                }
            }
            foreach (var co in moveCoroutines) yield return co;
        }

        private bool HasPossibleMoves()
        {
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (c + 1 < Cols && SwapCreatesMatch(r, c, r, c + 1)) return true;
                    if (r + 1 < Rows && SwapCreatesMatch(r, c, r + 1, c)) return true;
                }
            }
            return false;
        }

        private bool SwapCreatesMatch(int r1, int c1, int r2, int c2)
        {
            Tile a = Grid[r1, c1], b = Grid[r2, c2];
            if (a == null || b == null) return false;
            Grid[r1, c1] = b; Grid[r2, c2] = a;
            bool result = FindMatches(out _, out _) .Count > 0;
            Grid[r1, c1] = a; Grid[r2, c2] = b;
            return result;
        }

        private IEnumerator ShuffleBoard()
        {
            var types = new List<JewelType>();
            var specials = new List<SpecialType>();
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    if (Grid[r, c] != null)
                    {
                        types.Add(Grid[r, c].Type);
                        specials.Add(Grid[r, c].Special);
                    }
            // Fisher-Yates shuffle of the collected types.
            for (int i = types.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (types[i], types[j]) = (types[j], types[i]);
                (specials[i], specials[j]) = (specials[j], specials[i]);
            }
            int idx = 0;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    if (Grid[r, c] != null)
                    {
                        Grid[r, c].SetType(types[idx], specials[idx]);
                        idx++;
                    }
            // Avoid leaving an instant match after shuffle; retry once if needed.
            if (FindMatches(out _, out _).Count > 0)
            {
                yield return ShuffleBoard();
                yield break;
            }
            _game?.ShowToast("!تم الخلط");
            yield break;
        }

        // ---------- Boosters ----------

        private IEnumerator ApplyHammer(Tile tile)
        {
            IsBusy = true;
            var set = new HashSet<Tile> { tile };
            _score?.AddCleared(1, 1);
            ClearTile(tile);
            yield return DropAndRefill();
            IsBusy = false;
            OnBoardSettled?.Invoke();
        }

        private IEnumerator ApplyBomb(Tile tile)
        {
            IsBusy = true;
            var set = new HashSet<Tile>();
            for (int r = tile.Row - 1; r <= tile.Row + 1; r++)
                for (int c = tile.Col - 1; c <= tile.Col + 1; c++)
                    if (r >= 0 && r < Rows && c >= 0 && c < Cols && Grid[r, c] != null)
                        set.Add(Grid[r, c]);
            _score?.AddCleared(set.Count, 1);
            foreach (Tile t in set) ClearTile(t);
            yield return new WaitForSeconds(0.15f);
            yield return DropAndRefill();
            IsBusy = false;
            OnBoardSettled?.Invoke();
        }

        public void ShuffleByBooster()
        {
            if (IsBusy) return;
            StartCoroutine(ShuffleBoard());
        }
    }
}
