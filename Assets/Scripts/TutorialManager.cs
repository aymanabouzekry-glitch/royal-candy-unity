// Royal Candy — first-time user experience.
// No login wall: level 1 starts within seconds, with 3 colours only,
// a 1-line instruction, a gold arrow (pulsing gold rings) showing the
// exact first swap, and a board seeded so that swap is a guaranteed
// match. Every tutorial card has a Skip button.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class TutorialManager : MonoBehaviour
    {
        public bool IsFirstLevel { get; private set; }
        public Vector2Int FirstSwapA { get; private set; }
        public Vector2Int FirstSwapB { get; private set; }

        private GameObject _arrowA;
        private GameObject _arrowB;
        private bool _arrowShown;

        public bool TutorialSeen
        {
            get { return SaveManager.TutorialSeen; }
        }

        public void BeginLevelOne()
        {
            IsFirstLevel = true;
            _arrowShown = false;
        }

        public void SkipTutorial()
        {
            SaveManager.TutorialSeen = true;
            PlayerPrefs.Save();
            HideArrow();
            IsFirstLevel = false;
        }

        public void MarkTutorialDone()
        {
            SaveManager.TutorialSeen = true;
            PlayerPrefs.Save();
            HideArrow();
            IsFirstLevel = false;
        }

        // Seed a guaranteed first match: rows 0..1 are arranged so swapping
        // the two recorded tiles makes 3 in a row. Called by BoardManager
        // while filling level 1 (3 colours only).
        public void RecordFirstSwap(int r1, int c1, int r2, int c2)
        {
            FirstSwapA = new Vector2Int(r1, c1);
            FirstSwapB = new Vector2Int(r2, c2);
        }

        // Pulsing gold rings over the two tiles the player should swap.
        public void ShowGoldArrow(RectTransform boardRoot, float tileSize, Vector2 cellPosA, Vector2 cellPosB)
        {
            if (boardRoot == null || _arrowShown) return;
            _arrowShown = true;
            _arrowA = MakeRing(boardRoot, cellPosA, tileSize);
            _arrowB = MakeRing(boardRoot, cellPosB, tileSize);
            StartCoroutine(PulseRing(_arrowA));
            StartCoroutine(PulseRing(_arrowB));
        }

        private GameObject MakeRing(RectTransform parent, Vector2 pos, float tileSize)
        {
            var go = new GameObject("GoldArrowRing");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = JewelSpriteFactory.GetIconSprite("star_gold");
            img.color = new Color(1f, 0.85f, 0.35f, 0.9f);
            img.raycastTarget = false;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(tileSize * 1.15f, tileSize * 1.15f);
            var outline = go.AddComponent<Outline>();
            outline.effectColor = JewelData.GoldDark;
            outline.effectDistance = new Vector2(2f, -2f);
            return go;
        }

        private IEnumerator PulseRing(GameObject ring)
        {
            if (ring == null) yield break;
            var rt = ring.GetComponent<RectTransform>();
            while (ring != null)
            {
                float t = 0f;
                while (t < 1f && ring != null)
                {
                    t += Time.deltaTime / 0.8f;
                    float s = 1f + 0.18f * Mathf.Sin(Mathf.Min(1f, t) * Mathf.PI);
                    rt.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                yield return null;
            }
        }

        public void HideArrow()
        {
            if (_arrowA != null) Destroy(_arrowA);
            if (_arrowB != null) Destroy(_arrowB);
            _arrowA = null;
            _arrowB = null;
            _arrowShown = false;
        }

        public string FirstInstruction()
        {
            return "بدّل جوهرتين متجاورتين لتطابق 3 جواهر من نفس اللون";
        }
    }
}
