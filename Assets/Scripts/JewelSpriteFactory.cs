// Royal Candy — procedural jewel sprites.
// No binary image assets are shipped: every candy is drawn at runtime as a
// gold-framed faceted jewel (diamond shape, facet shading, gold border).
// This keeps the repository text-only and the art 100% original.
using System.Collections.Generic;
using UnityEngine;

namespace RoyalCandy
{
    public static class JewelSpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache =
            new Dictionary<string, Sprite>();

        private const int Size = 128;

        public static Sprite GetSprite(JewelType type, SpecialType special)
        {
            string key = type + "_" + special;
            if (Cache.TryGetValue(key, out Sprite s)) return s;

            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color[] px = new Color[Size * Size];
            for (int i = 0; i < px.Length; i++) px[i] = new Color(0, 0, 0, 0);

            if (special == SpecialType.ColourBomb)
                DrawColourBomb(px);
            else
                DrawJewel(px, JewelData.GetColor(type), special);

            tex.SetPixels(px);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size),
                new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = sprite;
            return sprite;
        }

        public static Sprite GetJellySprite()
        {
            const string key = "jelly";
            if (Cache.TryGetValue(key, out Sprite s)) return s;
            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            Color[] px = new Color[Size * Size];
            Color gold = new Color(0.83f, 0.68f, 0.22f, 0.38f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    px[y * Size + x] = gold;
            tex.SetPixels(px);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size),
                new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = sprite;
            return sprite;
        }

        // Diamond (rotated square) centred in the texture.
        private static bool InDiamond(float x, float y, float r)
        {
            return Mathf.Abs(x) + Mathf.Abs(y) <= r;
        }

        private static void DrawJewel(Color[] px, Color baseColor, SpecialType special)
        {
            float c = Size / 2f;
            float r = Size * 0.44f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float d = Mathf.Abs(dx) + Mathf.Abs(dy);
                    if (d > r) continue;

                    // Vertical gradient: lighter at top, deeper at bottom.
                    float t = 1f - (y / (float)Size);
                    Color col = Color.Lerp(baseColor * 0.55f, baseColor * 1.25f, t);

                    // Facets: four triangles get slightly different brightness.
                    float facet = 1f;
                    if (dx >= 0 && dy >= 0) facet = 0.92f;
                    else if (dx < 0 && dy >= 0) facet = 1.06f;
                    else if (dx < 0 && dy < 0) facet = 0.98f;
                    else facet = 1.12f;
                    col *= facet;

                    // Top-left sparkle highlight.
                    float hx = x - c * 0.62f, hy = y - c * 0.62f;
                    if (hx * hx + hy * hy < 260f)
                        col = Color.Lerp(col, Color.white, 0.75f);

                    // Gold frame: outer band of the diamond.
                    if (d > r - 7f)
                        col = Color.Lerp(JewelData.GoldDark, JewelData.GoldLight,
                            (d - (r - 7f)) / 7f);

                    // Striped special: white band across the middle.
                    if ((special == SpecialType.StripedHorizontal && Mathf.Abs(dy) < 5f) ||
                        (special == SpecialType.StripedVertical && Mathf.Abs(dx) < 5f))
                        col = Color.Lerp(col, Color.white, 0.8f);

                    // Explosive special: gold star dot in the centre.
                    if (special == SpecialType.Explosive && dx * dx + dy * dy < 320f)
                        col = JewelData.GoldLight;

                    px[y * Size + x] = new Color(col.r, col.g, col.b, 1f);
                }
            }
        }

        private static void DrawColourBomb(Color[] px)
        {
            float c = Size / 2f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - c, dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > Size * 0.40f) continue;
                    // Dark orb with rainbow-ish shimmer.
                    float t = (Mathf.Sin((x + y) * 0.18f) + 1f) * 0.5f;
                    Color col = Color.Lerp(new Color(0.10f, 0.08f, 0.20f),
                        new Color(0.35f, 0.20f, 0.55f), t);
                    if (dist > Size * 0.40f - 6f) col = JewelData.GoldLight; // gold rim
                    // Crown spikes on top (gold triangles).
                    if (y > c + 26f && y < c + 46f)
                    {
                        float spike = Mathf.Abs(Mathf.Sin(x * 0.22f));
                        if (spike > 0.55f) col = JewelData.GoldLight;
                    }
                    px[y * Size + x] = new Color(col.r, col.g, col.b, 1f);
                }
            }
        }
    }
}
