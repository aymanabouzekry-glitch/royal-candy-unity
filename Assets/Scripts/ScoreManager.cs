// Royal Candy — score, combos and stars.
using UnityEngine;

namespace RoyalCandy
{
    public class ScoreManager : MonoBehaviour
    {
        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int CoinsEarned { get; private set; }

        private int _targetScore;

        public void BeginLevel(int targetScore)
        {
            Score = 0;
            Combo = 0;
            CoinsEarned = 0;
            _targetScore = targetScore;
        }

        // Called for every cleared batch; combo grows inside one cascade chain.
        public void AddCleared(int tileCount, int comboStep)
        {
            Combo = comboStep;
            int points = tileCount * 60 * Mathf.Max(1, comboStep);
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
            if (Score < _targetScore) return 0;
            if (Score >= _targetScore * 22 / 10) return 3;
            if (Score >= _targetScore * 15 / 10) return 2;
            return 1;
        }

        public int CoinsForWin(int stars)
        {
            int coins = 20 + stars * 10;
            CoinsEarned = coins;
            return coins;
        }
    }
}
