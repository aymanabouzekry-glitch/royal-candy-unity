// Royal Candy — jewel types and shared data.
// Original game: "Royal Candy" / "الحلوى الملكية". No third-party art or names.
using UnityEngine;

namespace RoyalCandy
{
    public enum JewelType
    {
        None = -1,
        Ruby = 0,      // red
        Topaz = 1,     // yellow
        Amber = 2,     // orange
        Amethyst = 3,  // purple
        Emerald = 4,   // green
        Sapphire = 5   // blue
    }

    public enum SpecialType
    {
        None = 0,
        StripedHorizontal = 1, // clears a row
        StripedVertical = 2,   // clears a column
        Explosive = 3,         // clears 3x3
        ColourBomb = 4         // clears all of one colour
    }

    public static class JewelData
    {
        public static readonly Color[] BaseColors =
        {
            new Color(0.85f, 0.12f, 0.22f), // Ruby red
            new Color(0.98f, 0.80f, 0.15f), // Topaz yellow
            new Color(0.98f, 0.50f, 0.08f), // Amber orange
            new Color(0.62f, 0.25f, 0.85f), // Amethyst purple
            new Color(0.10f, 0.75f, 0.35f), // Emerald green
            new Color(0.12f, 0.45f, 0.95f)  // Sapphire blue
        };

        public static readonly string[] ArabicNames =
        {
            "ياقوتة", "توباز", "كهرمان", "جمشت", "زمردة", "ياقوت أزرق"
        };

        public static readonly Color Gold = new Color(0.83f, 0.68f, 0.22f);
        public static readonly Color GoldLight = new Color(1.00f, 0.85f, 0.35f);
        public static readonly Color GoldDark = new Color(0.55f, 0.42f, 0.10f);
        public static readonly Color PalaceDark = new Color(0.09f, 0.06f, 0.18f);
        public static readonly Color PalacePanel = new Color(0.16f, 0.11f, 0.30f);

        public static Color GetColor(JewelType type)
        {
            int i = (int)type;
            if (i < 0 || i >= BaseColors.Length) return Color.white;
            return BaseColors[i];
        }
    }
}
