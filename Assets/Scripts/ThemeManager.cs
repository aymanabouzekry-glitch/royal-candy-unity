// Royal Candy — the three royal themes, deepened.
// Default is a near-black palace with a golden glow: the board and the
// jewels are the brightest thing on screen. Gold frames on every panel
// and button, dark text on gold buttons.
using UnityEngine;
using UnityEngine.UI;

namespace RoyalCandy
{
    public static class ThemeManager
    {
        public struct ThemeDef
        {
            public string Name;
            public Color Background;   // near-black palace
            public Color Panel;
            public Color Accent;       // gold
            public Color AccentLight;  // bright gold highlight
            public Color Text;
            public Color ButtonText;   // dark text on the gold buttons
            public Color CellLight;    // board cell, light square
            public Color CellDark;     // board cell, dark square
            public Color BoardFrame;   // gold frame around the board
            public Color Glow;         // golden glow behind the board
        }

        public static readonly ThemeDef[] Themes =
        {
            // 0 — Royal Palace (near-black palace + gold) — default
            new ThemeDef
            {
                Name = "القصر الملكي",
                Background = new Color(0.05f, 0.03f, 0.09f),
                Panel = new Color(0.10f, 0.07f, 0.20f),
                Accent = new Color(0.85f, 0.68f, 0.25f),
                AccentLight = new Color(1.00f, 0.85f, 0.35f),
                Text = Color.white,
                ButtonText = new Color(0.14f, 0.10f, 0.03f),
                CellLight = new Color(0.23f, 0.17f, 0.38f),
                CellDark = new Color(0.16f, 0.11f, 0.29f),
                BoardFrame = new Color(0.85f, 0.68f, 0.25f),
                Glow = new Color(0.85f, 0.68f, 0.25f, 0.14f)
            },
            // 1 — Ivory and Gold (light)
            new ThemeDef
            {
                Name = "العاج والذهب",
                Background = new Color(0.96f, 0.93f, 0.86f),
                Panel = new Color(1.00f, 0.98f, 0.92f),
                Accent = new Color(0.72f, 0.55f, 0.12f),
                AccentLight = new Color(0.95f, 0.78f, 0.30f),
                Text = new Color(0.20f, 0.16f, 0.10f),
                ButtonText = new Color(0.20f, 0.16f, 0.10f),
                CellLight = new Color(0.88f, 0.80f, 0.60f),
                CellDark = new Color(0.78f, 0.68f, 0.45f),
                BoardFrame = new Color(0.72f, 0.55f, 0.12f),
                Glow = new Color(0.72f, 0.55f, 0.12f, 0.12f)
            },
            // 2 — Royal Emerald (dark green + gold)
            new ThemeDef
            {
                Name = "الزمرد الملكي",
                Background = new Color(0.03f, 0.10f, 0.07f),
                Panel = new Color(0.06f, 0.18f, 0.13f),
                Accent = new Color(0.85f, 0.68f, 0.25f),
                AccentLight = new Color(1.00f, 0.85f, 0.35f),
                Text = Color.white,
                ButtonText = new Color(0.14f, 0.10f, 0.03f),
                CellLight = new Color(0.10f, 0.30f, 0.22f),
                CellDark = new Color(0.07f, 0.22f, 0.16f),
                BoardFrame = new Color(0.85f, 0.68f, 0.25f),
                Glow = new Color(0.85f, 0.68f, 0.25f, 0.14f)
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
                else if (img.gameObject.name == "BoardGlow")
                    img.color = theme.Glow;
                else if (img.gameObject.name.EndsWith("Panel"))
                    img.color = theme.Panel;
                else if (img.gameObject.name.StartsWith("GoldFrame"))
                    img.color = theme.Accent;
                else if (img.gameObject.name == "BoardFrame")
                    img.color = theme.BoardFrame;
                else if (img.gameObject.name.StartsWith("CellBg_"))
                    img.color = theme.CellDark;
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
