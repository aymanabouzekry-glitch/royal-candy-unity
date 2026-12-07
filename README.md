# Royal Candy — الحلوى الملكية (Unity)

A complete original match-3 puzzle game for Unity **6000.6.7f1** (2D, built-in
render pipeline). Royal luxurious golden style: dark palace background,
gold-framed faceted jewel candies, golden-crown colour bomb, gold UI.

> Original name only: **Royal Candy / الحلوى الملكية**.
> This project does NOT use the name, art, or assets of Candy Crush or any
> other game. All candy art is drawn procedurally at runtime
> (`JewelSpriteFactory.cs`) and all sounds are generated tones
> (`AudioManager.cs`).

---

## ما في اللعبة / What's in the game

- **Match-3 core** (`BoardManager.cs`): 8×8 board, click a tile then an
  adjacent tile to swap, match 3+, cascades/falling, no starting matches,
  automatic shuffle when no moves are left.
- **Specials**: match 4 = striped (clears a row/column), L/T match = explosive
  (3×3), match 5 = colour bomb (clears all of one colour). Combos multiply
  points.
- **Goals per level** (`LevelGenerator.cs`): points only, golden jelly,
  collect jewels, or combined. **Levels 1–24 are hand-tuned. After that the
  levels are endless**: a deterministic generator (seeded by level number)
  makes every next level — moves 31–42, collect counts capped at 45, jelly
  capped at 56 — so difficulty rises slowly but stays winnable forever.
- **Systems**: score, moves, 1–3 stars, coins, 4 boosters (hammer, bomb,
  shuffle, +5 moves), shop, daily bonus **+100 coins**, level map in endless
  chapters of 24 levels, progress saved with PlayerPrefs
  (level, stars, coins, settings).
- **UI in Arabic**: main menu, level map, game HUD (score / moves / goal),
  win/lose screens, settings (music/SFX on-off + volume, vibration,
  animations, 3 themes: **Royal Palace / القصر الملكي**,
  **Ivory and Gold / العاج والذهب**, **Royal Emerald / الزمرد الملكي**).
- **Sounds**: procedural tones only — no audio files, no broken references.
- **AdMob**: placeholder only — see the AdMob section below. No real ad
  unit IDs or keys are in this repo.

## الملفات / Project layout

```
Assets/
  Scenes/Main.unity            # Main Camera + GameRoot (all managers)
  Scripts/
    BoardManager.cs            # 8x8 board, matching, cascades, specials
    Tile.cs                    # one tile (UI Image + Button)
    JewelType.cs               # jewel types + royal colours
    JewelSpriteFactory.cs      # draws jewel sprites at runtime (no PNGs)
    LevelGenerator.cs          # 24 hand-tuned + endless procedural levels
    GameManager.cs             # level flow, win/lose
    ScoreManager.cs            # score, combos, stars, coins
    SaveManager.cs             # PlayerPrefs save data
    UIManager.cs               # builds ALL UI at runtime (menu/map/HUD/…)
    LevelMapUI.cs              # endless chapters of 24 levels
    BoosterManager.cs          # hammer / bomb / shuffle / +5 moves
    ShopManager.cs             # shop prices + daily bonus
    AudioManager.cs            # procedural tones + music arpeggio
    ThemeManager.cs            # the 3 royal themes
    AdMobManager.cs            # AdMob PLACEHOLDER (no real IDs)
  Audio/README.txt             # why there are no audio files
  Sprites/README.txt           # why there are no image files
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
   **Play** ▶ فوق في النص. اللعبة هتشتغل: القائمة الرئيسية > العب >
   اختر مستوى > بدّل الحلويات بالماوس.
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

1. `File > Build Settings`، اختر **Windows, Mac, Linux** (أو PC Standalone)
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
  السكربتات رُوجعت منطقيًا (أسماء الكلاسات والمتداخلات متطابقة، لا توجد
  مراجع ناقصة في المشهد)، لكن أول فتح في Unity هو الاختبار الحقيقي.
  لو ظهر أي خطأ أحمر في Console، خذ سكرين شوت وأرسله وسيتم إصلاحه.
- الحفظ على الجهاز فقط (PlayerPrefs) — لا يوجد سيرفر.
- الإصدار: 1.0.0 — Unity 6000.6.7f1 — Windows 64-bit + Android.
