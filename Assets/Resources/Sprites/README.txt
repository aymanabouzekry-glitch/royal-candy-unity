# Sprites — real PNG jewel art (original, drawn for Royal Candy)

36 PNGs (256px, transparent), generated with PIL — NOT Candy Crush art:
- `jewel_<ruby|topaz|amber|amethyst|emerald|sapphire>.png` — 6 jewels, each a
  distinct colour AND shape (round / diamond / teardrop / hexagon /
  emerald-cut / octagon), faceted, glossy, gold-framed.
- `jewel_<type>_striped_h.png` / `_striped_v.png` — white stripes.
- `jewel_<type>_wrapped.png` — explosive: gold ribbon + glow.
- `colour_bomb.png` — dark sprinkle orb with a gold crown.
- Blockers: `jelly.png`, `frosting.png`, `chocolate.png`, `honey.png`,
  `licorice.png`, `candy_bomb.png`.
- UI: `star_gold.png`, `star_empty.png`, `heart.png`, `coin_gold.png`,
  `gold_bar.png`.

These files live under `Assets/Resources/Sprites/` so the game loads them
at runtime with `Resources.Load<Sprite>("Sprites/...")`
(`JewelSpriteFactory.cs`). If a PNG is ever missing, the factory falls
back to a runtime-drawn sprite — but the PNGs are the real art.
Each PNG has a matching `.meta` (Sprite importer, pivot 0.5/0.5, 100 px/unit).
