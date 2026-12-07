// Royal Candy — one board tile (a UI Image + Button, created at runtime).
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

        public Image Image { get; private set; }
        public Button Button { get; private set; }
        public RectTransform Rect { get; private set; }

        private BoardManager _board;

        public void Setup(BoardManager board, int row, int col)
        {
            _board = board;
            Row = row;
            Col = col;
            Rect = GetComponent<RectTransform>();
            Image = GetComponent<Image>();
            Button = GetComponent<Button>();
            Button.onClick.AddListener(OnClicked);
        }

        public void SetType(JewelType type, SpecialType special)
        {
            Type = type;
            Special = special;
            Image.sprite = JewelSpriteFactory.GetSprite(type, special);
            Image.SetNativeSize();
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
            Vector2 start = Rect.anchoredPosition;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                Rect.anchoredPosition = Vector2.Lerp(start, anchoredPos, Mathf.Min(1f, t));
                yield return null;
            }
            Rect.anchoredPosition = anchoredPos;
        }

        public IEnumerator PlayPop()
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.18f;
                float s = 1f + 0.25f * Mathf.Sin(Mathf.Min(1f, t) * Mathf.PI);
                transform.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            transform.localScale = Vector3.one;
        }
    }
}
