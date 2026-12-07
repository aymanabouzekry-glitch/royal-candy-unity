// Royal Candy — level map: endless chapters of 24 levels each.
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public class LevelMapUI : MonoBehaviour
    {
        public const int ChapterSize = 24;

        private int _chapter;
        private UIManager _ui;
        private GameManager _game;

        private void Awake()
        {
            _ui = FindAnyObjectByType<UIManager>();
            _game = FindAnyObjectByType<GameManager>();
            _chapter = Mathf.Max(0, (SaveManager.HighestLevelUnlocked - 1) / ChapterSize);
        }

        public void Refresh()
        {
            if (_ui == null || _ui.LevelGrid == null) return;
            Transform grid = _ui.LevelGrid;
            foreach (Transform child in grid) Destroy(child.gameObject);

            int startLevel = _chapter * ChapterSize + 1;
            int endLevel = startLevel + ChapterSize - 1;
            _ui.SetChapterText("الفصل " + (_chapter + 1) +
                " — المستويات " + startLevel + " إلى " + endLevel);

            for (int level = startLevel; level <= endLevel; level++)
            {
                int captured = level;
                var go = new GameObject("LevelButton_" + level);
                go.transform.SetParent(grid, false);
                var img = go.AddComponent<Image>();
                bool unlocked = level <= SaveManager.HighestLevelUnlocked;
                img.color = unlocked ? ThemeManager.Current.Accent
                    : new Color(0.5f, 0.5f, 0.5f, 0.6f);
                var outline = go.AddComponent<Outline>();
                outline.effectColor = JewelData.GoldDark;
                outline.effectDistance = new Vector2(3f, -3f);
                var btn = go.AddComponent<Button>();
                btn.interactable = unlocked;
                btn.onClick.AddListener(() => _game?.StartLevel(captured));
                var txtObj = new GameObject("Label");
                txtObj.transform.SetParent(go.transform, false);
                var txt = txtObj.AddComponent<Text>();
                int stars = SaveManager.StarsForLevel(level);
                txt.text = ArabicText.Fix(level + (stars > 0 ? "\n" + new string('★', stars) : ""));
                txt.fontSize = 26;
                txt.alignment = TextAnchor.MiddleCenter;
                // Dark numbers on the gold level buttons (white was unreadable).
                txt.color = new Color(0.14f, 0.10f, 0.03f);
                txt.font = Resources.GetBuiltinResource<Font>("Arial.ttf") ??
                    Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                var rt = txtObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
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
