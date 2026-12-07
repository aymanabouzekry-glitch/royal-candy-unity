// Royal Candy — level definitions.
// First 24 levels are hand-tuned. Beyond that, levels are generated
// procedurally and deterministically from the level number: difficulty
// rises slowly but stays winnable. Every level is data: a 9x9 shape mask,
// colours, moves, goals, star thresholds, blockers, spawn weights and a
// difficulty label. Episodes are 15 levels with their own theme names.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RoyalCandy
{
    public enum GoalType
    {
        Points = 0,
        Jelly = 1,
        Collect = 2,
        Combined = 3, // jelly + collect (two goals at once)
        Deliver = 4   // deliver jewels to the bottom-row exits
    }

    [Serializable]
    public class LevelDef
    {
        public int Level;
        public GoalType Goal;
        public GoalKind SecondGoal = GoalKind.None;
        public int TargetScore;
        public int Moves;
        public int ColorCount = 5;
        public int JellyCount;
        public int JellyLayers = 1;
        public JewelType CollectType = JewelType.Ruby;
        public int CollectCount;
        public JewelType CollectType2 = JewelType.Ruby;
        public int CollectCount2;
        public int DeliverCount;
        public int[] StarThresholds = new int[3];
        public string[] MaskRows = new string[9];
        public List<BlockerSpawn> Blockers = new List<BlockerSpawn>();
        public float[] SpawnWeights = new float[6];
        public string DifficultyLabel = "";
        public string Tip = "";
        public string EpisodeName = "";

        public bool IsPlayable(int row, int col)
        {
            if (row < 0 || row >= 9 || col < 0 || col >= 9) return false;
            if (MaskRows == null || row >= MaskRows.Length) return true;
            string maskRow = MaskRows[row];
            if (string.IsNullOrEmpty(maskRow) || col >= maskRow.Length) return true;
            return maskRow[col] == '1';
        }

        public int PlayableCellCount()
        {
            int n = 0;
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 9; c++)
                    if (IsPlayable(r, c)) n++;
            return n;
        }
    }

    public static class LevelGenerator
    {
        public const int HandTunedCount = 24;
        public const int EpisodeSize = 15;
        public const int BoardSize = 9;

        private static readonly LevelDef[] HandTuned = BuildHandTuned();

        public static readonly string[] EpisodeNames =
        {
            "قصر الياقوت", "بحيرة التوباز", "حديقة الكهرمان", "برج الجمشت",
            "غابة الزمرد", "كهف الياقوت الأزرق", "قصر الذهب", "ساحة التاج",
            "وادي اللؤلؤ", "قلعة النجوم", "مملكة العقيق", "جنان الملكة"
        };

        public static string EpisodeNameForLevel(int level)
        {
            int episode = (level - 1) / EpisodeSize;
            return EpisodeNames[episode % EpisodeNames.Length];
        }

        public static string DifficultyForLevel(int level)
        {
            LevelDef def = GetLevelDef(level);
            return def.DifficultyLabel;
        }

        private static string[] FullMask()
        {
            return new string[]
            {
                "111111111", "111111111", "111111111",
                "111111111", "111111111", "111111111",
                "111111111", "111111111", "111111111"
            };
        }

        private static string[] CornerMask()
        {
            return new string[]
            {
                "011111110", "111111111", "111111111",
                "111111111", "111111111", "111111111",
                "111111111", "111111111", "011111110"
            };
        }

        private static string[] CrossMask()
        {
            return new string[]
            {
                "111011111", "111011111", "111111111",
                "111111111", "011111110", "111111111",
                "111111111", "111011111", "111011111"
            };
        }

        private static string[] DiamondMask()
        {
            return new string[]
            {
                "000111000", "001111100", "011111110",
                "111111111", "111111111", "111111111",
                "011111110", "001111100", "000111000"
            };
        }

        private static LevelDef Make(int level, GoalType goal, int target, int moves,
            int colors, int jelly, JewelType collectType, int collectCount,
            string difficulty, string tip, string[] mask)
        {
            var def = new LevelDef
            {
                Level = level,
                Goal = goal,
                TargetScore = target,
                Moves = moves,
                ColorCount = colors,
                JellyCount = jelly,
                CollectType = collectType,
                CollectCount = collectCount,
                DifficultyLabel = difficulty,
                Tip = tip,
                MaskRows = mask ?? FullMask(),
                EpisodeName = EpisodeNameForLevel(level)
            };
            def.StarThresholds = new int[] { target, target * 3 / 2, target * 2 };
            for (int i = 0; i < 6; i++) def.SpawnWeights[i] = 1f;
            return def;
        }

        private static LevelDef[] BuildHandTuned()
        {
            var defs = new List<LevelDef>();
            // L1: FTUE — 3 colours only, points, guaranteed first match.
            defs.Add(Make(1, GoalType.Points, 1200, 25, 3, 0, JewelType.Ruby, 0,
                "سهل", "بدّل جوهرتين متجاورتين لتطابق 3 جواهر", FullMask()));
            defs.Add(Make(2, GoalType.Points, 2200, 24, 4, 0, JewelType.Ruby, 0,
                "سهل", "طابق 4 جواهر لتحصل على جوهرة مخططة", FullMask()));
            defs.Add(Make(3, GoalType.Collect, 2000, 26, 5, 0, JewelType.Ruby, 12,
                "سهل", "اجمع الجواهر الحمراء المطلوبة", FullMask()));
            defs.Add(Make(4, GoalType.Jelly, 2500, 28, 5, 9, JewelType.Ruby, 0,
                "سهل", "طابق فوق الجيلي الذهبي لإزالته", FullMask()));
            defs.Add(Make(5, GoalType.Points, 4000, 25, 5, 0, JewelType.Ruby, 0,
                "عادي", "طابق 5 جواهر لتحصل على قنبلة الألوان", FullMask()));
            var l6 = Make(6, GoalType.Collect, 3000, 27, 5, 0, JewelType.Topaz, 15,
                "عادي", "الجليد يغطي الخلايا — طابق بجانبه لتكسيره", FullMask());
            l6.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.Frosting, Row = 3, Col = 4, Layers = 1 });
            l6.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.Frosting, Row = 4, Col = 4, Layers = 1 });
            l6.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.Frosting, Row = 4, Col = 5, Layers = 1 });
            defs.Add(l6);
            defs.Add(Make(7, GoalType.Jelly, 3500, 30, 5, 12, JewelType.Ruby, 0,
                "عادي", "الجيلي بطبقتين يحتاج مطابقتين", FullMask()));
            defs[6].JellyLayers = 2;
            var l8 = Make(8, GoalType.Combined, 4000, 30, 5, 9, JewelType.Emerald, 12,
                "عادي", "هدفان معاً: جيلي + جمع جواهر", FullMask());
            l8.SecondGoal = GoalKind.Collect;
            l8.CollectType2 = JewelType.Emerald;
            l8.CollectCount2 = 12;
            defs.Add(l8);
            defs.Add(Make(9, GoalType.Points, 5500, 26, 6, 0, JewelType.Ruby, 0,
                "عادي", "6 ألوان الآن — خطط لمطابقاتك", CornerMask()));
            var l10 = Make(10, GoalType.Collect, 4500, 28, 6, 0, JewelType.Sapphire, 18,
                "عادي", "الشوكولاتة تنتشر كل دور — أزلها بسرعة", FullMask());
            l10.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.Chocolate, Row = 4, Col = 4, Layers = 1 });
            defs.Add(l10);
            defs.Add(Make(11, GoalType.Jelly, 5000, 30, 5, 16, JewelType.Ruby, 0,
                "عادي", "استخدم الجواهر المخططة لتنظيف صف كامل", FullMask()));
            defs.Add(Make(12, GoalType.Deliver, 5500, 32, 6, 0, JewelType.Amber, 0,
                "صعب", "أوصل الجواهر البرتقالية إلى الصف السفلي", FullMask()));
            defs[11].DeliverCount = 6;
            defs.Add(Make(13, GoalType.Points, 7000, 27, 6, 0, JewelType.Ruby, 0,
                "صعب", "العسل يحبس الجواهر — طابق بجانبها لتحريرها", CrossMask()));
            defs[12].Blockers.Add(new BlockerSpawn { Kind = BlockerKind.Honey, Row = 3, Col = 3, Layers = 1 });
            defs[12].Blockers.Add(new BlockerSpawn { Kind = BlockerKind.Honey, Row = 5, Col = 5, Layers = 1 });
            defs.Add(Make(14, GoalType.Collect, 6000, 29, 6, 0, JewelType.Amethyst, 20,
                "صعب", "طابق الجواهر البنفسجية المطلوبة", FullMask()));
            defs.Add(Make(15, GoalType.Jelly, 6500, 31, 6, 20, JewelType.Ruby, 0,
                "صعب", "جيلي بطبقتين على لوحة ماسية", DiamondMask()));
            defs[14].JellyLayers = 2;
            var l16 = Make(16, GoalType.Combined, 7000, 32, 6, 16, JewelType.Ruby, 18,
                "صعب", "القفل يثبّت الجواهر — طابقها نفسها لتحريرها", FullMask());
            l16.SecondGoal = GoalKind.Collect;
            l16.CollectType2 = JewelType.Ruby;
            l16.CollectCount2 = 18;
            l16.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.LicoriceLock, Row = 2, Col = 2, Layers = 1 });
            l16.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.LicoriceLock, Row = 6, Col = 6, Layers = 1 });
            defs.Add(l16);
            defs.Add(Make(17, GoalType.Points, 8500, 28, 6, 0, JewelType.Ruby, 0,
                "صعب", "لوحة بزوايا مقصوصة — استغل الوسط", CornerMask()));
            defs.Add(Make(18, GoalType.Collect, 7500, 30, 6, 0, JewelType.Topaz, 22,
                "صعب جداً", "اجمع 22 جوهرة صفراء قبل انتهاء الحركات", FullMask()));
            var l19 = Make(19, GoalType.Jelly, 8000, 32, 6, 24, JewelType.Ruby, 0,
                "صعب جداً", "قنبلة الحلوى تنفجر عند انتهاء العد التنازلي", FullMask());
            l19.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.CandyBomb, Row = 1, Col = 4, Layers = 8 });
            defs.Add(l19);
            var l20 = Make(20, GoalType.Combined, 8500, 33, 6, 20, JewelType.Emerald, 20,
                "صعب جداً", "هدفان معاً على لوحة متقاطعة", CrossMask());
            l20.SecondGoal = GoalKind.Collect;
            l20.CollectType2 = JewelType.Emerald;
            l20.CollectCount2 = 20;
            defs.Add(l20);
            defs.Add(Make(21, GoalType.Points, 10000, 29, 6, 0, JewelType.Ruby, 0,
                "صعب جداً", "نقاط عالية — السلاسل هي مفتاحك", DiamondMask()));
            defs.Add(Make(22, GoalType.Collect, 9000, 31, 6, 0, JewelType.Sapphire, 25,
                "صعب جداً", "اجمع 25 جوهرة زرقاء", FullMask()));
            var l23 = Make(23, GoalType.Jelly, 9500, 33, 6, 28, JewelType.Ruby, 0,
                "صعب جداً", "جيلي كثير — وفّر الجواهر الخاصة", FullMask());
            l23.JellyLayers = 2;
            defs.Add(l23);
            var l24 = Make(24, GoalType.Combined, 11000, 35, 6, 24, JewelType.Amber, 25,
                "صعب جداً", "الاختبار الملكي: جيلي + جمع + شوكولاتة", FullMask());
            l24.SecondGoal = GoalKind.Collect;
            l24.CollectType2 = JewelType.Amber;
            l24.CollectCount2 = 25;
            l24.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.Chocolate, Row = 4, Col = 3, Layers = 1 });
            l24.Blockers.Add(new BlockerSpawn { Kind = BlockerKind.Chocolate, Row = 4, Col = 5, Layers = 1 });
            defs.Add(l24);
            return defs.ToArray();
        }

        public static LevelDef GetLevelDef(int level)
        {
            if (level < 1) level = 1;
            if (level <= HandTunedCount) return HandTuned[level - 1];

            // Procedural endless levels: deterministic per level number.
            var rng = new System.Random(level * 7919 + 13);
            var def = new LevelDef { Level = level };

            int cycle = (level - HandTunedCount - 1) % 5;
            def.Goal = (GoalType)cycle;
            if (def.Goal == GoalType.Combined)
            {
                def.SecondGoal = GoalKind.Collect;
                def.CollectType2 = (JewelType)rng.Next(0, 6);
                def.CollectCount2 = Math.Min(45, 15 + rng.Next(0, 16) + (level / 50));
            }

            // Moves 31-42, slowly rising target-per-move, capped so it stays winnable.
            def.Moves = 31 + rng.Next(0, 12);
            int pointsPerMove = Math.Min(1350, 952 + (level - HandTunedCount) * 4);
            def.TargetScore = pointsPerMove * def.Moves;
            def.ColorCount = 6;
            def.StarThresholds = new int[]
            {
                def.TargetScore, def.TargetScore * 3 / 2, def.TargetScore * 2
            };
            for (int i = 0; i < 6; i++) def.SpawnWeights[i] = 1f;
            def.EpisodeName = EpisodeNameForLevel(level);
            def.DifficultyLabel = level % 7 == 0 ? "صعب جداً" : (level % 4 == 0 ? "صعب" : "عادي");
            def.Tip = "طابق بذكاء واستخدم الجواهر الخاصة";

            // Shape mask: mostly full, sometimes corners / cross / diamond.
            int maskRoll = rng.Next(0, 4);
            def.MaskRows = maskRoll == 1 ? CornerMask() : (maskRoll == 2 ? CrossMask() :
                (maskRoll == 3 ? DiamondMask() : FullMask()));

            def.JellyCount = 0;
            def.CollectCount = 0;
            def.JellyLayers = (def.Goal == GoalType.Jelly || def.Goal == GoalType.Combined) &&
                rng.Next(0, 2) == 1 ? 2 : 1;
            if (def.Goal == GoalType.Jelly || def.Goal == GoalType.Combined)
                def.JellyCount = Math.Min(56, 20 + rng.Next(0, 18) + (level / 40));
            if (def.Goal == GoalType.Collect || def.Goal == GoalType.Combined)
            {
                def.CollectType = (JewelType)rng.Next(0, 6);
                def.CollectCount = Math.Min(45, 15 + rng.Next(0, 16) + (level / 50));
            }
            if (def.Goal == GoalType.Deliver)
            {
                def.CollectType = (JewelType)rng.Next(0, 6);
                def.DeliverCount = Math.Min(10, 4 + rng.Next(0, 4) + (level / 100));
            }
            // Deterministic blockers on harder procedural levels.
            if (level >= 30 && rng.Next(0, 2) == 0)
                def.Blockers.Add(new BlockerSpawn
                {
                    Kind = BlockerKind.Frosting,
                    Row = rng.Next(2, 7), Col = rng.Next(2, 7),
                    Layers = 1 + rng.Next(0, 3)
                });
            if (level >= 40 && rng.Next(0, 3) == 0)
                def.Blockers.Add(new BlockerSpawn
                {
                    Kind = BlockerKind.Chocolate,
                    Row = rng.Next(3, 6), Col = rng.Next(3, 6), Layers = 1
                });
            if (level >= 50 && rng.Next(0, 3) == 0)
                def.Blockers.Add(new BlockerSpawn
                {
                    Kind = BlockerKind.CandyBomb,
                    Row = rng.Next(1, 4), Col = rng.Next(2, 7),
                    Layers = 8 + rng.Next(0, 5)
                });
            return def;
        }

        // Deterministic jelly cell positions for a level (centre-out, mask aware).
        public static List<Vector2Int> GetJellyCells(int level, int jellyCount)
        {
            return GetJellyCells(GetLevelDef(level), jellyCount);
        }

        public static List<Vector2Int> GetJellyCells(LevelDef def, int jellyCount)
        {
            var cells = new List<Vector2Int>();
            if (jellyCount <= 0 || def == null) return cells;
            var rng = new System.Random(def.Level * 104729 + 7);
            var all = new List<Vector2Int>();
            for (int r = 0; r < 9; r++)
                for (int c = 0; c < 9; c++)
                    if (def.IsPlayable(r, c)) all.Add(new Vector2Int(r, c));
            for (int i = all.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                var tmp = all[i]; all[i] = all[j]; all[j] = tmp;
            }
            for (int i = 0; i < Math.Min(jellyCount, all.Count); i++)
                cells.Add(all[i]);
            return cells;
        }
    }
}
