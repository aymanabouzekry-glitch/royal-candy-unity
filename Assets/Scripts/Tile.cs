// Royal Candy — one board tile (a UI Image + Button, created at runtime).
// A tile can also carry blocker state: honey / licorice lock / candy-bomb
// countdown / deliverable flag, shown as an overlay + a countdown label.
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class Tile : MonoBehaviour
    {
        public int Row;
        public int Col;
        public JewelType Type = JewelType.None;
        public SpecialType Special = SpecialType.None;
        public bool IsDeliverable;
        public bool IsLocked;          // licorice lock / honey: cannot be swapped
        public int BombCountdown;      // 0 = not a candy bomb
        public int HoneyLayers;        // 0 = not honey-trapped

        public Image Image { get; private set; }
        public Button Button { get; private set; }
        public RectTransform Rect { get; private set; }

        private BoardManager _board;
        private Image _blockerOverlay;
        private Text _bombText;
        private Coroutine _hintRoutine;

        public void Setup(BoardManager board, int row, int col)
        {
            _board = board;
            Row = row;
            Col = col;
            Rect = GetComponent<RectTransform>();
            Image = GetComponent<Image>();
            Button = GetComponent<Button>();
            Button.onClick.AddListener(OnClicked);
            // Blocker overlay (child Image, on top of the jewel).
            var overlayObj = new GameObject("BlockerOverlay");
            overlayObj.transform.SetParent(transform, false);
            _blockerOverlay = overlayObj.AddComponent<Image>();
            _blockerOverlay.raycastTarget = false;
            var overlayRt = overlayObj.GetComponent<RectTransform>();
            overlayRt.anchorMin = Vector2.zero;
            overlayRt.anchorMax = Vector2.one;
            overlayRt.offsetMin = Vector2.zero;
            overlayRt.offsetMax = Vector2.zero;
            _blockerOverlay.gameObject.SetActive(false);
            // Candy-bomb countdown label.
            var bombObj = new GameObject("BombText");
            bombObj.transform.SetParent(transform, false);
            _bombText = bombObj.AddComponent<Text>();
            _bombText.fontSize = 30;
            _bombText.alignment = TextAnchor.MiddleCenter;
            _bombText.color = Color.white;
            _bombText.font = Resources.GetBuiltinResource<Font>("Arial.ttf") ??
                Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var bombRt = bombObj.GetComponent<RectTransform>();
            bombRt.anchorMin = Vector2.zero;
            bombRt.anchorMax = Vector2.one;
            bombRt.offsetMin = Vector2.zero;
            bombRt.offsetMax = Vector2.zero;
            var bombOutline = bombObj.AddComponent<Outline>();
            bombOutline.effectColor = Color.black;
            bombOutline.effectDistance = new Vector2(2f, -2f);
            _bombText.gameObject.SetActive(false);
        }

        public void SetType(JewelType type, SpecialType special)
        {
            Type = type;
            Special = special;
            if (Image != null)
            {
                Image.sprite = JewelSpriteFactory.GetSprite(type, special);
                Image.SetNativeSize();
            }
            RefreshBlockerVisual();
        }

        public void SetBlocker(BlockerKind kind, int layers, int countdown)
        {
            HoneyLayers = kind == BlockerKind.Honey ? layers : 0;
            IsLocked = kind == BlockerKind.LicoriceLock || kind == BlockerKind.Honey;
            BombCountdown = kind == BlockerKind.CandyBomb ? countdown : 0;
            if (_blockerOverlay != null)
            {
                if (kind == BlockerKind.None)
                {
                    _blockerOverlay.gameObject.SetActive(false);
                }
                else
                {
                    _blockerOverlay.sprite = JewelSpriteFactory.GetBlockerSprite(kind);
                    _blockerOverlay.gameObject.SetActive(true);
                }
            }
            RefreshBlockerVisual();
        }

        public void ClearBlocker()
        {
            HoneyLayers = 0;
            IsLocked = false;
            BombCountdown = 0;
            if (_blockerOverlay != null) _blockerOverlay.gameObject.SetActive(false);
            if (_bombText != null) _bombText.gameObject.SetActive(false);
        }

        private void RefreshBlockerVisual()
        {
            if (_bombText == null) return;
            if (BombCountdown > 0)
            {
                _bombText.text = ArabicText.Fix(BombCountdown.ToString());
                _bombText.gameObject.SetActive(true);
            }
            else
            {
                _bombText.gameObject.SetActive(false);
            }
        }

        public void OnClicked()
        {
            if (_board != null) _board.OnTileClicked(this);
        }

        public void SetSelected(bool selected)
        {
            if (Image == null) return;
            transform.localScale = selected ? new Vector3(1.15f, 1.15f, 1f) : Vector3.one;
        }

        public IEnumerator MoveTo(Vector2 anchoredPos, float duration)
        {
            if (duration <= 0f)
            {
                Rect.anchoredPosition = anchoredPos;
                yield break;
            }
            Vector2 start = Rect.anchoredPosition;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float k = Mathf.Min(1f, t);
                // easeOutBounce-lite on landing: slight overshoot at the end.
                float eased = k < 0.9f ? k : 1f + 0.06f * Mathf.Sin((k - 0.9f) / 0.1f * Mathf.PI);
                Rect.anchoredPosition = Vector2.Lerp(start, anchoredPos, Mathf.Min(1f, eased));
                yield return null;
            }
            Rect.anchoredPosition = anchoredPos;
        }

        public IEnumerator PlayPop()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.12f;
                float k = Mathf.Min(1f, t);
                float s = 1.15f * (1f - k);
                transform.localScale = new Vector3(Mathf.Max(0.01f, s), Mathf.Max(0.01f, s), 1f);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }

        // Idle hint: gentle pulse until the player moves.
        public void StartHintPulse()
        {
            if (_hintRoutine == null) _hintRoutine = StartCoroutine(HintPulseRoutine());
        }

        public void StopHintPulse()
        {
            if (_hintRoutine != null) { StopCoroutine(_hintRoutine); _hintRoutine = null; }
            transform.localScale = Vector3.one;
        }

        private IEnumerator HintPulseRoutine()
        {
            while (true)
            {
                float t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / 0.7f;
                    float s = 1f + 0.15f * Mathf.Sin(Mathf.Min(1f, t) * Mathf.PI);
                    transform.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                yield return new WaitForSeconds(0.2f);
            }
        }
    }
}
