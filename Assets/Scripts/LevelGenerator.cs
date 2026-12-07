// Royal Candy — level definitions.
// First 24 levels are hand-tuned (same design as the web game).
// Beyond that, levels are generated procedurally and deterministically
// from the level number: difficulty rises slowly but stays winnable.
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
        Combined = 3 // jelly + collect
    }

    [Serializable]
    public class LevelDef
    {
        public int Level;
        public GoalType Goal;
        public int TargetScore;
        public int Moves;
        public int ColorCount = 5;
        public int JellyCount;
        public JewelType CollectType = JewelType.Ruby;
        public int CollectCount;
    }

    public static class LevelGenerator
    {
        public const int HandTunedCount = 24;

        private static readonly LevelDef[] HandTuned = BuildHandTuned();

        private static LevelDef[] BuildHandTuned()
        {
            // (goal, targetScore, moves, colors, jelly, collectType, collectCount)
            var raw = new (GoalType, int, int, int, int, JewelType, int)[]
            {
                (GoalType.Points, 1500, 25, 5, 0, JewelType.Ruby, 0),
                (GoalType.Points, 2500, 24, 5, 0, JewelType.Ruby, 0),
                (GoalType.Collect, 2000, 26, 5, 0, JewelType.Ruby, 12),
                (GoalType.Jelly, 2500, 28, 5, 9, JewelType.Ruby, 0),
                (GoalType.Points, 4000, 25, 5, 0, JewelType.Ruby, 0),
                (GoalType.Collect, 3000, 27, 5, 0, JewelType.Topaz, 15),
                (GoalType.Jelly, 3500, 30, 5, 12, JewelType.Ruby, 0),
                (GoalType.Combined, 4000, 30, 5, 9, JewelType.Emerald, 12),
                (GoalType.Points, 5500, 26, 6, 0, JewelType.Ruby, 0),
                (GoalType.Collect, 4500, 28, 6, 0, JewelType.Sapphire, 18),
                (GoalType.Jelly, 5000, 30, 5, 16, JewelType.Ruby, 0),
                (GoalType.Combined, 5500, 32, 6, 12, JewelType.Amber, 15),
                (GoalType.Points, 7000, 27, 6, 0, JewelType.Ruby, 0),
                (GoalType.Collect, 6000, 29, 6, 0, JewelType.Amethyst, 20),
                (GoalType.Jelly, 6500, 31, 6, 20, JewelType.Ruby, 0),
                (GoalType.Combined, 7000, 32, 6, 16, JewelType.Ruby, 18),
                (GoalType.Points, 8500, 28, 6, 0, JewelType.Ruby, 0),
                (GoalType.Collect, 7500, 30, 6, 0, JewelType.Topaz, 22),
                (GoalType.Jelly, 8000, 32, 6, 24, JewelType.Ruby, 0),
                (GoalType.Combined, 8500, 33, 6, 20, JewelType.Emerald, 20),
                (GoalType.Points, 10000, 29, 6, 0, JewelType.Ruby, 0),
                (GoalType.Collect, 9000, 31, 6, 0, JewelType.Sapphire, 25),
                (GoalType.Jelly, 9500, 33, 6, 28, JewelType.Ruby, 0),
                (GoalType.Combined, 11000, 35, 6, 24, JewelType.Amber, 25),
            };
            var defs = new LevelDef[raw.Length];
            for (int i = 0; i < raw.Length; i++)
            {
                defs[i] = new LevelDef
                {
                    Level = i + 1,
                    Goal = raw[i].Item1,
                    TargetScore = raw[i].Item2,
                    Moves = raw[i].Item3,
                    ColorCount = raw[i].Item4,
                    JellyCount = raw[i].Item5,
                    CollectType = raw[i].Item6,
                    CollectCount = raw[i].Item7
                };
            }
            return defs;
        }

        public static LevelDef GetLevelDef(int level)
        {
            if (level < 1) level = 1;
            if (level <= HandTunedCount) return HandTuned[level - 1];

            // Procedural endless levels: deterministic per level number.
            var rng = new System.Random(level * 7919 + 13);
            var def = new LevelDef { Level = level };

            int cycle = (level - HandTunedCount - 1) % 4;
            def.Goal = (GoalType)cycle;

            // Moves 31-42, slowly rising target-per-move, capped so it stays winnable.
            def.Moves = 31 + rng.Next(0, 12);
            int pointsPerMove = Math.Min(1350, 952 + (level - HandTunedCount) * 4);
            def.TargetScore = pointsPerMove * def.Moves;
            def.ColorCount = level < 60 ? 6 : 6;

            def.JellyCount = 0;
            def.CollectCount = 0;
            if (def.Goal == GoalType.Jelly || def.Goal == GoalType.Combined)
                def.JellyCount = Math.Min(56, 20 + rng.Next(0, 18) + (level / 40));
            if (def.Goal == GoalType.Collect || def.Goal == GoalType.Combined)
            {
                def.CollectType = (JewelType)rng.Next(0, 6);
                def.CollectCount = Math.Min(45, 15 + rng.Next(0, 16) + (level / 50));
            }
            return def;
        }

        // Deterministic jelly cell positions for a level (row-major, centre-out).
        public static List<Vector2Int> GetJellyCells(int level, int jellyCount)
        {
            var cells = new List<Vector2Int>();
            if (jellyCount <= 0) return cells;
            var rng = new System.Random(level * 104729 + 7);
            var all = new List<Vector2Int>();
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    all.Add(new Vector2Int(r, c));
            // Shuffle deterministically.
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
