# SpriteData — base64 twins of the PNG jewel art (UTF-8 text)

Each `<name>.txt` is the base64 encoding of the matching original PNG in
`Assets/Resources/Sprites/<name>.png` (same 36 files: 6 jewels x base /
striped H / striped V / wrapped, colour bomb, 6 blockers, 5 UI icons).

Why text? The GitHub snapshot-push tool rejects binary files, so the PNGs
cannot be pushed through it. These text twins CAN be pushed, which keeps a
ZIP downloaded from GitHub fully self-contained: `JewelSpriteFactory`
tries the PNG sprite first, then decodes the matching TextAsset here into
a Sprite, and only then falls back to a runtime-drawn shape.

To regenerate after changing a PNG, re-run the base64 export from the PNG
folder (one .txt per .png, wrapped at 76 columns, same base name).
