// Royal Candy — score, combos and stars.
// Star thresholds are per level (LevelDef.StarThresholds): 1 star = pass,
// 2 and 3 stars = higher scores. Scoring: 3-match = 60 per jewel,
// cascade bonuses grow per cascade step, specials and blockers add more.
using UnityEngine;

namespace RoyalCandy
{
    public class ScoreManager : MonoBehaviour
    {
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int CoinsEarned { get; private set; }
        public int MaxCascadeThisLevel { get; private set; }

        private int _targetScore;
        private int[] _starThresholds = new int[3];

        public void BeginLevel(int targetScore)
        {
            BeginLevel(targetScore, new int[]
            {
                targetScore,
                targetScore * 3 / 2,
                targetScore * 2
            });
        }

        public void BeginLevel(int targetScore, int[] starThresholds)
        {
            Score = 0;
            Combo = 0;
            CoinsEarned = 0;
            MaxCascadeThisLevel = 0;
            _targetScore = targetScore;
            if (starThresholds != null && starThresholds.Length >= 3)
                _starThresholds = (int[])starThresholds.Clone();
            else
                _starThresholds = new int[] { targetScore, targetScore * 3 / 2, targetScore * 2 };
        }

        // Called for every cleared batch; combo grows inside one cascade chain.
        public void AddCleared(int tileCount, int comboStep)
        {
            Combo = comboStep;
            if (comboStep > MaxCascadeThisLevel) MaxCascadeThisLevel = comboStep;
            // Base 60 per jewel, cascade multiplier: +120 / +240 / +360 per step.
            int points = tileCount * 60 + (comboStep - 1) * 120;
            Score += points;
        }

        public void AddSpecialBonus(int points)
        {
            Score += points;
        }

        public void ResetCombo()
        {
            Combo = 0;
        }

        public int StarsEarned()
        {
            if (Score < _starThresholds[0]) return 0;
            if (Score >= _starThresholds[2]) return 3;
            if (Score >= _starThresholds[1]) return 2;
            return 1;
        }

        // 0..1 progress towards the next star, for the live star meter.
        public float StarProgress()
        {
            int stars = StarsEarned();
            if (stars >= 3) return 1f;
            int from = stars == 0 ? 0 : _starThresholds[stars - 1];
            int to = _starThresholds[stars];
            if (to <= from) return 1f;
            return Mathf.Clamp01((float)(Score - from) / (to - from));
        }

        public int ThresholdForStar(int starIndex)
        {
            if (starIndex < 0) starIndex = 0;
            if (starIndex > 2) starIndex = 2;
            return _starThresholds[starIndex];
        }

        public int CoinsForWin(int stars)
        {
            int coins = 20 + stars * 10;
            CoinsEarned = coins;
            return coins;
        }
    }
}
