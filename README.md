# Royal Candy — الحلوى الملكية (Unity)

A complete original match-3 puzzle game for Unity **6000.6.7f1** (2D, built-in
render pipeline). Royal luxurious golden style: near-black palace background
with a golden glow, gold-framed faceted jewel candies, golden-crown colour
bomb, gold UI.

> Original name only: **Royal Candy / الحلوى الملكية**.
> This project does NOT use the name, art, or assets of Candy Crush or any
> other game. All jewel art is original PNG art in `Assets/Resources/Sprites/`
> and all sounds are generated tones (`AudioManager.cs`).

---

## ما في اللعبة / What's in the game

- **Match-3 core** (`BoardManager.cs`): 9×9 board with per-level shape masks
  (full / corners / cross / diamond), click a tile then an adjacent tile to
  swap, match 3+, cascades/falling, no starting matches, automatic shuffle
  when no moves are left. Strict state machine
  Idle → Swapping → Resolving → Falling → Spawning → Checking → Idle;
  input is locked outside Idle.
- **Specials**: match 4 = striped (clears a row/column with a beam),
  L/T match = explosive (3×3 shockwave), match 5 = colour bomb (clears all
  of one colour with sequential zaps, 0.03s apart). Combos multiply points.
- **Goals per level** (`LevelGenerator.cs` + `LevelData.cs`): points,
  golden jelly (multi-layer), collect orders, deliver-to-exit, or mixed
  (2 goals at once). **Levels 1–24 are hand-tuned. After that the levels
  are endless**: a deterministic generator (seeded by level number) makes
  every next level — difficulty rises slowly but stays winnable forever.
- **Blockers**: frosting (1–5 layers), spreading chocolate (spreads 1 tile
  per turn if none was cleared), honey, licorice lock, candy-bomb countdown.
- **Juice** (`JuiceEffects.cs`): pooled per-jewel pop particles, floating
  +score text, special-creation flash + ring, striped beams, explosive
  shockwave, screen shake on specials, win confetti, idle hint pulse
  after 5s, shuffle animation.
- **Audio** (`AudioManager.cs`): original procedural cheerful
  orchestral/xylophone-like music loop (~2.5 min, cross-faded map ↔ level,
  ducked under win fanfares), SFX pool with a cascade pitch ladder
  (1 + 0.08 × cascade), and an original 4-step praise ladder
  (رائع! / مذهل! / أسطوري! / ملكي!) — always shown as text, Voice toggle
  respected. Separate Music / SFX / Voice volumes, persisted.
- **Meta**: 5 lives (1 per 30 min, persisted timestamp, "next life in
  mm:ss" on the heart), daily wheel spin + 7-day login calendar
  (day 7 = gold bars), shop with two currencies (coins + gold bars),
  7 boosters as `ScriptableObject`s with `CanUse(level)` gating and
  3 free on first unlock, level intro screen (goal, moves, 1-line tip),
  win sequence (banner → move conversion → stars one by one → score
  count-up → confetti), lose screen (+5 moves for gold, retry costs 1 life).
- **Map** (`LevelMapUI.cs`): winding royal path (sine-curved, vertical
  scroll), episodes of 15 levels with their own theme names, hard /
  super-hard labels, current-node highlight, replay of completed levels.
- **FTUE** (`TutorialManager.cs`): no login; level 1 has 3 colours only,
  a 1-line instruction, a gold arrow showing the exact first swap, and a
  board seeded with a guaranteed first match. Every tutorial card has Skip.
- **UI in Arabic**: main menu, level map, game HUD (huge moves number,
  goal pill, live star meter), win/lose screens, settings (Music / SFX /
  Voice / Haptics toggles AND sliders, 3 themes: **Royal Palace /
  القصر الملكي**, **Ivory and Gold / العاج والذهب**, **Royal Emerald /
  الزمرد الملكي**), How-to-Play glossary, shop, daily wheel.
- **Sounds**: procedural tones only — no audio files, no broken references.
- **AdMob**: placeholder only — see the AdMob section below. No real ad
  unit IDs or keys are in this repo.

## الملفات / Project layout

```
Assets/
  Scenes/Main.unity            # Main Camera + GameRoot (all managers)
  Scripts/
    BoardManager.cs            # 9x9 board, state machine, matching, cascades, specials, blockers
    Tile.cs                    # one tile (UI Image + Button) + blocker overlays
    JewelType.cs               # jewel types + royal colours
    JewelSpriteFactory.cs      # Resources.Load PNG sprites, runtime-drawn fallback
    LevelData.cs               # ScriptableObject level data (mask, goals, thresholds, blockers)
    LevelGenerator.cs          # 24 hand-tuned + endless procedural levels
    GameManager.cs             # level flow, intro, win/lose, lives cost
    ScoreManager.cs            # score, combos, per-level star thresholds
    SaveManager.cs             # PlayerPrefs save data (coins, gold, lives, settings)
    UIManager.cs               # builds ALL UI at runtime (menu/map/HUD/intro/win/lose/…)
    LevelMapUI.cs              # winding path map, episodes of 15
    BoosterManager.cs          # 7 boosters
    BoosterDef.cs              # ScriptableObject booster definitions + CanUse gating
    ShopManager.cs             # shop prices (coins + gold) + daily bonus
    AudioManager.cs            # procedural music + SFX pool + praise ladder
    ThemeManager.cs            # the 3 royal themes (near-black palace + gold)
    JuiceEffects.cs            # particles, floating text, beams, confetti, shake
    LivesManager.cs            # 5 lives, 1 per 30 min, persisted timestamp
    DailyRewards.cs            # daily wheel + 7-day login calendar
    TutorialManager.cs         # FTUE: level 1, gold arrow, guaranteed first match
    AdMobManager.cs            # AdMob PLACEHOLDER (no real IDs)
  Audio/README.txt             # why there are no audio files
  Resources/Sprites/           # 36 original PNG jewel/blocker/UI sprites + README
ProjectSettings/               # Unity 6000.6.7f1, product name Royal Candy
Packages/manifest.json         # com.unity.ugui 2.0.0
```

The scene is intentionally minimal: **Main Camera + GameRoot**. The Canvas,
EventSystem, all panels, buttons and board tiles are created at runtime by
`UIManager` and `BoardManager`. That is why the scene file is small — it is
not missing anything.

---

## كيف تفتح المشروع في Unity Hub / How to open it

### بالعربي (خطوة بخطوة)

1. افتح **Unity Hub** على اللابتوب وسجّل دخولك (لو علّق على "Signing in…"
   اقفله خالص من Task Manager وافتحه تاني).
2. لازم يكون عندك إصدار **Unity 6000.6.7f1** مثبّت. لو مش موجود: من Hub
   اختر Installs ثم Install Editor واختار `6000.6.7f1`.
3. نزّل المشروع من GitHub (أو Clone):
   `https://github.com/aymanabouzekry-glitch/royal-candy-unity`
   - أو من GitHub Desktop: Clone Repository والصق الرابط.
   - أو حمّل ZIP من صفحة الريبو (Code > Download ZIP) وفك الضغط.
4. في Unity Hub اضغط **Add** ثم اختر مجلد المشروع `royal-candy-unity`
   (المجلد اللي فيه `Assets` و`ProjectSettings`).
5. اختر المشروع من القائمة وافتحه بإصدار **6000.6.7f1**. أول مرة هياخد
   دقائق يعمل Import — ده طبيعي.
6. افتح المشهد `Assets/Scenes/Main.unity` لو مش مفتوح لوحده، واضغط زر
   **Play** ▶ فوق في النص. اللعبة هتشتغل: القائمة الرئيسية > العب > اختر
   مستوى > شاشة تعريف المستوى > العب > بدّل الجواهر بالماوس.
7. **أين أضع الكود؟** الكود جاهز أصلًا في `Assets/Scripts/` ومربوط
   في المشهد على GameObject اسمه `GameRoot`. لا تنسخ أي كود يدويًا.
   لو عدّلت سكربت في أي محرر، ارجع لـ Unity وهيعيد تجميعه لوحده.
   لو ظهر "Missing script" على GameRoot: اضغط كليك يمين على مجلد
   `Assets/Scripts` ثم Reimport، وتأكد أن ملفات `.meta` موجودة جنب
   كل سكربت (هي موجودة في الريبو).

### In English

1. Open **Unity Hub** and sign in.
2. Install **Unity 6000.6.7f1** if needed (Hub > Installs > Install Editor).
3. Clone or download this repo:
   `https://github.com/aymanabouzekry-glitch/royal-candy-unity`
4. In Hub click **Add** and pick the `royal-candy-unity` folder.
5. Open it with **6000.6.7f1**. First import takes a few minutes.
6. Open `Assets/Scenes/Main.unity` and press **Play** ▶.
7. The code is already in `Assets/Scripts/` and attached to the `GameRoot`
   object in the scene — nothing to paste by hand.

---

## كيف تبني نسخة أندرويد (AAB) وويندوز / How to build

### Android (AAB for Google Play)

1. في Unity: `File > Build Settings`، اختر **Android** واضغط
   **Switch Platform** (أول مرة هينزّل Android Build Support لو مش مثبّت
   من Unity Hub > Installs > Add Modules).
2. علّم على **Build App Bundle (Google Play)**.
3. `Player Settings > Other Settings`: تأكد أن Package Name هو
   `com.royalcandystudio.royalcandy` و Minimum API Level 24.
4. اضغط **Build** واختار مكان الحفظ — هيطلع ملف `.aab` جاهز للرفع على
   Google Play.
5. للرفع على Google Play تحتاج أيضًا: أيقونة أصلية 512×512، واسم أصلي
   (Royal Candy)، وسياسة خصوصية. لا ترفعها باسم Candy Crush.

### Windows

1. في Unity: `File > Build Settings`، اختر **Windows, Mac, Linux** (أو PC Standalone)
   واضغط **Switch Platform**.
2. اضغط **Build and Run** — هتطلع لعبة `.exe` تشتغل على ويندوز.

---

## AdMob (إعلانات جوجل) — Placeholder

الإعلانات **ليست مفعّلة** في هذه النسخة — اللعبة تشتغل كاملة من غير
إعلانات. ملف `Assets/Scripts/AdMobManager.cs` فيه نقطة التكامل واضحة
ومكتوب فيها الخطوات:

1. من Unity: `Window > Package Manager` وثبّت **Google Mobile Ads**
   (`com.google.ads.mobile`).
2. اعمل حساب AdMob حقيقي واعمل Ad Units، وحط الـ Ad Unit IDs الحقيقية
   في الثوابت داخل `AdMobManager.cs` بدل القيم الوهمية.
3. استدعِ `Initialise()` مرة عند البدء، ثم `ShowBanner()` /
   `ShowInterstitial()` / `ShowRewarded(...)`.

لا تضع مفاتيح حسابك في أي مكان عام، ولا تستخدم Test IDs في نسخة النشر.

---

## الخط العربي / Arabic font

الواجهة عربية بالكامل. الخط الافتراضي في Unity يعرض العربية، لكن لشكل
أجمل نزّل خط **Cairo** (مجاني) بصيغة TTF، حطه في `Assets/Fonts/`،
واختاره في خانة `arabicFont` على `UIManager` في الـ Inspector.

---

## ملاحظات مهمة / Notes

- **لم يتم اختبار المشروع داخل Unity Editor نفسه** في هذه النسخة —
  السكربتات رُوجعت منطقيًا (توازن الأقواس، لا FindObjectOfType، كل
  `.text =` يمر عبر `ArabicText.Fix()`، كل مسارات `Resources.Load`
  مطابقة لملفات PNG موجودة)، لكن أول فتح في Unity هو الاختبار الحقيقي.
  لو ظهر أي خطأ أحمر في Console، خذ سكرين شوت وأرسله وسيتم إصلاحه.
- الحفظ على الجهاز فقط (PlayerPrefs) — لا يوجد سيرفر.
- الإصدار: 1.0.0 — Unity 6000.6.7f1 — Windows 64-bit + Android.
