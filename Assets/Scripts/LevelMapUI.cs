// Royal Candy — level map: a winding royal path, not a grid.
// Nodes sit on a sine-curved vertical path inside a scroll view; each
// episode is 15 levels with its own theme name. Nodes show stars earned,
// hard / super-hard labels, and the current node is highlighted with a
// gold ring. Completed levels can be replayed for stars.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class LevelMapUI : MonoBehaviour
    {
        public const int ChapterSize = 15;

        private int _chapter;
        private UIManager _ui;
        private GameManager _game;
        private GameObject _currentNodePulse;

        private void Awake()
        {
            _ui = FindAnyObjectByType<UIManager>();
            _game = FindAnyObjectByType<GameManager>();
            _chapter = Mathf.Max(0, (SaveManager.HighestLevelUnlocked - 1) / ChapterSize);
        }

        public void Refresh()
        {
            if (_ui == null || _ui.LevelGrid == null) return;
            Transform content = _ui.LevelGrid;
            foreach (Transform child in content) Destroy(child.gameObject);
            if (_currentNodePulse != null) { Destroy(_currentNodePulse); _currentNodePulse = null; }

            int startLevel = _chapter * ChapterSize + 1;
            int endLevel = startLevel + ChapterSize - 1;
            string episode = LevelGenerator.EpisodeNameForLevel(startLevel);
            _ui.SetChapterText("الفصل " + (_chapter + 1) + " — " + episode +
                " — المستويات " + startLevel + " إلى " + endLevel);

            // Content height: one node per 120px plus margins.
            var contentRt = content.GetComponent<RectTransform>();
            if (contentRt != null)
                contentRt.sizeDelta = new Vector2(contentRt.sizeDelta.x, ChapterSize * 120 + 200);

            int current = SaveManager.HighestLevelUnlocked;
            for (int i = 0; i < ChapterSize; i++)
            {
                int level = startLevel + i;
                int captured = level;
                bool unlocked = level <= current;
                bool isCurrent = level == current;

                float x = Mathf.Sin(i * 0.55f) * 150f;
                float y = -90f - i * 120f;

                var go = new GameObject("LevelNode_" + level);
                go.transform.SetParent(content, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(x, y);
                rt.sizeDelta = new Vector2(110, 110);

                var img = go.AddComponent<Image>();
                img.color = unlocked ? ThemeManager.Current.Accent
                    : new Color(0.5f, 0.5f, 0.5f, 0.6f);
                var outline = go.AddComponent<Outline>();
                outline.effectColor = JewelData.GoldDark;
                outline.effectDistance = new Vector2(3f, -3f);

                var btn = go.AddComponent<Button>();
                btn.interactable = unlocked;
                btn.onClick.AddListener(() => _game?.StartLevel(captured));

                // Level number + stars.
                var txtObj = new GameObject("Label");
                txtObj.transform.SetParent(go.transform, false);
                var txt = txtObj.AddComponent<Text>();
                int stars = SaveManager.StarsForLevel(level);
                txt.text = ArabicText.Fix(level + (stars > 0 ? "\n" + new string('★', stars) : ""));
                txt.fontSize = 26;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = new Color(0.14f, 0.10f, 0.03f);
                txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf") ??
                    Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var txtRt = txtObj.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero; txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = Vector2.zero; txtRt.offsetMax = Vector2.zero;

                // Difficulty label under hard levels (warning in advance).
                string difficulty = LevelGenerator.DifficultyForLevel(level);
                if (unlocked && (difficulty == "صعب" || difficulty == "صعب جداً"))
                {
                    var diffObj = new GameObject("Difficulty");
                    diffObj.transform.SetParent(go.transform, false);
                    var diffTxt = diffObj.AddComponent<Text>();
                    diffTxt.text = ArabicText.Fix(difficulty);
                    diffTxt.fontSize = 22;
                    diffTxt.alignment = TextAnchor.MiddleCenter;
                    diffTxt.color = difficulty == "صعب جداً"
                        ? new Color(1f, 0.35f, 0.3f) : new Color(1f, 0.75f, 0.3f);
                    diffTxt.font = txt.font;
                    var diffRt = diffObj.GetComponent<RectTransform>();
                    diffRt.anchorMin = new Vector2(0.5f, 0f);
                    diffRt.anchorMax = new Vector2(0.5f, 0f);
                    diffRt.anchoredPosition = new Vector2(0, -38);
                    diffRt.sizeDelta = new Vector2(160, 34);
                }

                // Current node highlight: pulsing gold ring.
                if (isCurrent)
                {
                    var ringObj = new GameObject("CurrentRing");
                    ringObj.transform.SetParent(go.transform, false);
                    var ringImg = ringObj.AddComponent<Image>();
                    ringImg.color = JewelData.GoldLight;
                    ringImg.raycastTarget = false;
                    var ringRt = ringObj.GetComponent<RectTransform>();
                    ringRt.anchorMin = Vector2.zero; ringRt.anchorMax = Vector2.one;
                    ringRt.offsetMin = new Vector2(-10, -10);
                    ringRt.offsetMax = new Vector2(10, 10);
                    _currentNodePulse = ringObj;
                    StartCoroutine(PulseCurrentNode(go));
                }
            }

            // Scroll so the current node is visible.
            var scroll = content.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                int currentIndex = Mathf.Clamp(current - startLevel, 0, ChapterSize - 1);
                scroll.verticalNormalizedPosition =
                    Mathf.Clamp01(1f - (float)currentIndex / ChapterSize);
            }
        }

        private IEnumerator PulseCurrentNode(GameObject node)
        {
            var rt = node.GetComponent<RectTransform>();
            while (node != null)
            {
                float t = 0f;
                while (t < 1f && node != null)
                {
                    t += Time.deltaTime / 0.9f;
                    float s = 1f + 0.08f * Mathf.Sin(Mathf.Min(1f, t) * Mathf.PI);
                    rt.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }
                yield return null;
            }
        }

        public void ChangeChapter(int delta)
        {
            _chapter = Mathf.Max(0, _chapter + delta);
            Refresh();
        }

        public void JumpToCurrent()
        {
            _chapter = Mathf.Max(0, (SaveManager.HighestLevelUnlocked - 1) / ChapterSize);
            Refresh();
        }
    }
}
