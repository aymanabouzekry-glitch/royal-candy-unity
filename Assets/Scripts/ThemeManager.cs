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
            public Color ButtonText; // dark text on the gold buttons
        }

        public static readonly ThemeDef[] Themes =
        {
            // 0 — Royal Palace (dark palace + gold) — default
            new ThemeDef
            {
                Name = "القصر الملكي",
                Background = new Color(0.07f, 0.05f, 0.10f),
                Panel = new Color(0.14f, 0.10f, 0.26f),
                Accent = new Color(0.85f, 0.68f, 0.25f),
                Text = Color.white,
                ButtonText = new Color(0.14f, 0.10f, 0.03f)
            },
            // 1 — Ivory and Gold (light)
            new ThemeDef
            {
                Name = "العاج والذهب",
                Background = new Color(0.96f, 0.93f, 0.86f),
                Panel = new Color(1.00f, 0.98f, 0.92f),
                Accent = new Color(0.72f, 0.55f, 0.12f),
                Text = new Color(0.20f, 0.16f, 0.10f),
                ButtonText = new Color(0.20f, 0.16f, 0.10f)
            },
            // 2 — Royal Emerald (dark green + gold)
            new ThemeDef
            {
                Name = "الزمرد الملكي",
                Background = new Color(0.04f, 0.14f, 0.10f),
                Panel = new Color(0.08f, 0.22f, 0.16f),
                Accent = new Color(0.85f, 0.68f, 0.25f),
                Text = Color.white,
                ButtonText = new Color(0.14f, 0.10f, 0.03f)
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
                else if (img.gameObject.name.StartsWith("GoldFrame"))
                    img.color = theme.Accent;
            }
            foreach (Text txt in root.GetComponentsInChildren<Text>(true))
            {
                // Button labels keep dark text on the gold buttons; every
                // other label uses the theme text colour.
                if (txt.GetComponentInParent<Button>() != null)
                    txt.color = theme.ButtonText;
                else
                    txt.color = theme.Text;
            }
            foreach (Button btn in root.GetComponentsInChildren<Button>(true))
            {
                // The button Image already carries the accent colour; the
                // Button tint must stay neutral or the gold gets darkened
                // twice (Image colour x tint colour).
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.00f, 0.95f, 0.80f);
                colors.pressedColor = new Color(0.85f, 0.80f, 0.70f);
                colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
                btn.colors = colors;
            }
        }
    }
}
