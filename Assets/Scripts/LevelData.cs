// Royal Candy — LevelData: data-driven level definition as a ScriptableObject.
// A level is data, never code: shape mask, colours, moves, goals,
// star thresholds, blockers, spawn weights and a difficulty label.
// Levels are built in code with ScriptableObject.CreateInstance (see
// LevelGenerator) so no hand-written .asset YAML is needed.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System;
using UnityEngine;

namespace RoyalCandy
{
    public enum GoalKind
    {
        Points = 0,
        Jelly = 1,
        Collect = 2,
        Deliver = 3,
        None = 4
    }

    public enum BlockerKind
    {
        None = 0,
        Frosting = 1,     // 1-5 layers, occupies a cell, cleared by adjacent matches
        Chocolate = 2,    // spreads 1 tile per turn if none was cleared
        Honey = 3,        // encases a jewel, cleared by adjacent matches
        LicoriceLock = 4, // locks a jewel in place until matched
        CandyBomb = 5     // countdown in moves; reaching 0 loses the level
    }

    [Serializable]
    public class BlockerSpawn
    {
        public BlockerKind Kind = BlockerKind.None;
        public int Row;
        public int Col;
        public int Layers = 1;
    }

    [Serializable]
    public class GoalDef
    {
        public GoalKind Kind = GoalKind.Points;
        public JewelType CollectType = JewelType.Ruby;
        public int Count;
        public int TargetScore;
    }

    public class LevelData : ScriptableObject
    {
        public int Level;
        // 9 rows of 9 chars: '1' = playable cell, '0' = hole. Row 0 is the top.
        public string[] MaskRows = new string[9];
        public int ColourCount = 5;
        public int Moves = 25;
        public GoalDef[] Goals = new GoalDef[0];
        public int[] StarThresholds = new int[3];
        public BlockerSpawn[] Blockers = new BlockerSpawn[0];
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

        // Build a LevelData from a LevelDef (the hand-tuned / procedural source).
        public static LevelData FromDef(LevelDef def)
        {
            var data = CreateInstance<LevelData>();
            data.Level = def.Level;
            data.MaskRows = (string[])def.MaskRows.Clone();
            data.ColourCount = def.ColorCount;
            data.Moves = def.Moves;
            data.StarThresholds = (int[])def.StarThresholds.Clone();
            data.SpawnWeights = (float[])def.SpawnWeights.Clone();
            data.DifficultyLabel = def.DifficultyLabel;
            data.Tip = def.Tip;
            data.EpisodeName = def.EpisodeName;
            var goals = new System.Collections.Generic.List<GoalDef>();
            if (def.Goal == GoalType.Combined)
            {
                goals.Add(new GoalDef
                {
                    Kind = GoalKind.Jelly,
                    CollectType = def.CollectType,
                    Count = def.JellyCount,
                    TargetScore = def.TargetScore
                });
            }
            else
            {
                GoalKind kind = GoalKind.Points;
                switch (def.Goal)
                {
                    case GoalType.Points: kind = GoalKind.Points; break;
                    case GoalType.Jelly: kind = GoalKind.Jelly; break;
                    case GoalType.Collect: kind = GoalKind.Collect; break;
                    case GoalType.Deliver: kind = GoalKind.Deliver; break;
                }
                goals.Add(new GoalDef
                {
                    Kind = kind,
                    CollectType = def.CollectType,
                    Count = def.CollectCount,
                    TargetScore = def.TargetScore
                });
            }
            if (def.SecondGoal != GoalKind.None)
            {
                goals.Add(new GoalDef
                {
                    Kind = def.SecondGoal,
                    CollectType = def.CollectType2,
                    Count = def.CollectCount2,
                    TargetScore = def.TargetScore
                });
            }
            data.Goals = goals.ToArray();
            var blockers = new System.Collections.Generic.List<BlockerSpawn>();
            foreach (var b in def.Blockers)
                blockers.Add(new BlockerSpawn { Kind = b.Kind, Row = b.Row, Col = b.Col, Layers = b.Layers });
            data.Blockers = blockers.ToArray();
            return data;
        }
    }
}
