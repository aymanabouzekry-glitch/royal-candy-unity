// Royal Candy — the three royal themes.
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public static class ThemeManager
    {
        public struct ThemeDef
        {
            public string Name;
            public Color Background;
            public Color Panel;
            public Color Accent;
            public Color Text;
        }

        public static readonly ThemeDef[] Themes =
        {
            // 0 — Royal Palace (dark palace + gold) — default
            new ThemeDef
            {
                Name = "القصر الملكي",
                Background = new Color(0.09f, 0.06f, 0.18f),
                Panel = new Color(0.16f, 0.11f, 0.30f),
                Accent = new Color(0.83f, 0.68f, 0.22f),
                Text = Color.white
            },
            // 1 — Ivory and Gold (light)
            new ThemeDef
            {
                Name = "العاج والذهب",
                Background = new Color(0.96f, 0.93f, 0.86f),
                Panel = new Color(1.00f, 0.98f, 0.92f),
                Accent = new Color(0.72f, 0.55f, 0.12f),
                Text = new Color(0.20f, 0.16f, 0.10f)
            },
            // 2 — Royal Emerald (dark green + gold)
            new ThemeDef
            {
                Name = "الزمرد الملكي",
                Background = new Color(0.04f, 0.14f, 0.10f),
                Panel = new Color(0.08f, 0.22f, 0.16f),
                Accent = new Color(0.83f, 0.68f, 0.22f),
                Text = Color.white
            }
        };

        public static ThemeDef Current
        {
            get
            {
                int i = SaveManager.Theme;
                if (i < 0 || i >= Themes.Length) i = 0;
                return Themes[i];
            }
        }

        // Recolours every Image/Text under root to the current theme.
        public static void ApplyTo(Transform root)
        {
            ThemeDef theme = Current;
            foreach (Image img in root.GetComponentsInChildren<Image>(true))
            {
                if (img.gameObject.name == "Background")
                    img.color = theme.Background;
                else if (img.gameObject.name.EndsWith("Panel"))
                    img.color = theme.Panel;
            }
            foreach (Text txt in root.GetComponentsInChildren<Text>(true))
                txt.color = theme.Text;
            foreach (Button btn in root.GetComponentsInChildren<Button>(true))
            {
                var colors = btn.colors;
                colors.normalColor = theme.Accent;
                colors.highlightedColor = theme.Accent * 1.15f;
                btn.colors = colors;
            }
        }
    }
}
