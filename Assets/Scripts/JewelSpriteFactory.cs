// Royal Candy — jewel sprites.
// Real PNG art lives in Assets/Resources/Sprites/ (36 original 256px PNGs)
// and is loaded with Resources.Load<Sprite>("Sprites/...").
// NOTE: the GitHub snapshot-push tool rejects binary files, so the PNGs
// themselves cannot be pushed that way. To keep the ZIP download
// self-contained, every PNG is ALSO shipped as base64 text in
// Assets/Resources/SpriteData/<name>.txt (UTF-8, pushable). LoadResource()
// tries the PNG sprite first, then decodes the base64 TextAsset into a
// Sprite, and only then falls back to the runtime-drawn sprite below.
// Map: Ruby = red round, Topaz = yellow diamond, Amber = orange teardrop,
// Amethyst = purple hexagon, Emerald = green emerald-cut,
// Sapphire = blue octagon (see JewelType.cs enum order).
// Original game: "Royal Candy" / "الحلوى الملكية". No third-party art.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalCandy
{
    public static class JewelSpriteFactory
    {
        private static readonly Dictionary<string, Sprite> Cache =
            new Dictionary<string, Sprite>();

        private const int Size = 128;

        private static readonly string[] BaseNames =
        {
            "jewel_ruby", "jewel_topaz", "jewel_amber",
            "jewel_amethyst", "jewel_emerald", "jewel_sapphire"
        };

        public static Sprite GetSprite(JewelType type, SpecialType special)
        {
            if (type == JewelType.None && special != SpecialType.ColourBomb)
                return null;
            string resourceName;
            if (special == SpecialType.ColourBomb)
            {
                resourceName = "colour_bomb";
            }
            else
            {
                resourceName = BaseNames[(int)type];
                if (special == SpecialType.StripedHorizontal) resourceName += "_striped_h";
                else if (special == SpecialType.StripedVertical) resourceName += "_striped_v";
                else if (special == SpecialType.Explosive) resourceName += "_wrapped";
            }
            Sprite fromResources = LoadResource(resourceName);
            if (fromResources != null) return fromResources;
            return DrawFallback(type, special);
        }

        // Blocker overlays: jelly / frosting / chocolate / honey / licorice / candy_bomb.
        public static Sprite GetBlockerSprite(BlockerKind kind)
        {
            string name = null;
            switch (kind)
            {
                case BlockerKind.Frosting: name = "frosting"; break;
                case BlockerKind.Chocolate: name = "chocolate"; break;
                case BlockerKind.Honey: name = "honey"; break;
                case BlockerKind.LicoriceLock: name = "licorice"; break;
                case BlockerKind.CandyBomb: name = "candy_bomb"; break;
                default: name = "jelly"; break;
            }
            Sprite fromResources = LoadResource(name);
            if (fromResources != null) return fromResources;
            return GetJellySprite();
        }

        // UI icons: star_gold / star_empty / heart / coin_gold / gold_bar.
        public static Sprite GetIconSprite(string iconName)
        {
            return LoadResource(iconName);
        }

        public static Sprite GetJellySprite()
        {
            Sprite fromResources = LoadResource("jelly");
            if (fromResources != null) return fromResources;
            const string key = "jelly";
            if (Cache.TryGetValue(key, out Sprite s)) return s;
            Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            Color[] px = new Color[Size * Size];
            Color gold = new Color(0.83f, 0.68f, 0.22f, 0.38f);
            for (int i = 0; i < px.Length; i++) px[i] = gold;
            tex.SetPixels(px);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size),
                new Vector2(0.5f, 0.5f), 100f);
            Cache[key] = sprite;
            return sprite;
        }

        private static Sprite LoadResource(string resourceName)
        {
            string key = "res:" + resourceName;
            if (Cache.TryGetValue(key, out Sprite cached)) return cached;
            // 1) Real PNG sprite (present when the project was opened from a
            //    full checkout, or after the PNGs were added by git / upload).
            Sprite loaded = Resources.Load<Sprite>("Sprites/" + resourceName);
            if (loaded != null) { Cache[key] = loaded; return loaded; }
            // 2) Base64 TextAsset twin of the same PNG (shipped as UTF-8 text
            //    so it survives the snapshot push). Decode it into a Sprite.
            Sprite decoded = LoadBase64Sprite(resourceName);
            if (decoded != null) { Cache[key] = decoded; return decoded; }
            return null;
        }

        private static Sprite LoadBase64Sprite(string resourceName)
        {
            TextAsset asset = Resources.Load<TextAsset>("SpriteData/" + resourceName);
            if (asset == null) return null;
            try
            {
                byte[] bytes = Convert.FromBase64String(asset.text);
                Color32[] pixels = PngDecoder.Decode(bytes, out int w, out int h);
                if (pixels == null || w <= 0 || h <= 0) return null;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.SetPixels32(pixels);
                tex.Apply();
                return Sprite.Create(tex, new Rect(0, 0, w, h),
                    new Vector2(0.5f, 0.5f), 100f);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ---------- Runtime-drawn fallback (only if a PNG is missing) ----------

        private static Sprite DrawFallback(JewelType type, SpecialType special)
        {
            string key = "draw:" + type + "_" + special;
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
                    float t = 1f - (y / (float)Size);
                    Color col = Color.Lerp(baseColor * 0.55f, baseColor * 1.25f, t);
                    float facet = 1f;
                    if (dx >= 0 && dy >= 0) facet = 0.92f;
                    else if (dx < 0 && dy >= 0) facet = 1.06f;
                    else if (dx < 0 && dy < 0) facet = 0.98f;
                    else facet = 1.12f;
                    col *= facet;
                    float hx = x - c * 0.62f, hy = y - c * 0.62f;
                    if (hx * hx + hy * hy < 260f)
                        col = Color.Lerp(col, Color.white, 0.75f);
                    if (d > r - 7f)
                        col = Color.Lerp(JewelData.GoldDark, JewelData.GoldLight,
                            (d - (r - 7f)) / 7f);
                    if ((special == SpecialType.StripedHorizontal && Mathf.Abs(dy) < 5f) ||
                        (special == SpecialType.StripedVertical && Mathf.Abs(dx) < 5f))
                        col = Color.Lerp(col, Color.white, 0.8f);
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
                    float t = (Mathf.Sin((x + y) * 0.18f) + 1f) * 0.5f;
                    Color col = Color.Lerp(new Color(0.10f, 0.08f, 0.20f),
                        new Color(0.35f, 0.20f, 0.55f), t);
                    if (dist > Size * 0.40f - 6f) col = JewelData.GoldLight;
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
