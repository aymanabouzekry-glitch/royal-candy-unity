// Royal Candy — daily rewards: one free wheel spin per day plus a
// 7-day login calendar. Day 7 pays gold bars. Missing a day resets the
// streak visibly but never punishes harshly.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System;
using UnityEngine;

namespace RoyalCandy
{
    public class DailyRewards : MonoBehaviour
    {
        // Wheel segments: (coins, gold, booster id, lives).
        private static readonly (int, int, string, int)[] WheelPrizes =
        {
            (100, 0, "", 0),
            (0, 0, BoosterManager.HammerId, 1),
            (200, 0, "", 0),
            (0, 2, "", 0),
            (0, 0, BoosterManager.BombId, 1),
            (0, 0, "", 1),
            (150, 0, "", 0),
            (0, 5, "", 0)
        };

        public bool CanSpinWheel()
        {
            string last = SaveManager.LastWheelDate;
            return last != DateTime.Today.ToString("yyyy-MM-dd");
        }

        // Spins the wheel once and grants the prize. Returns a description.
        public string SpinWheel()
        {
            if (!CanSpinWheel()) return "";
            var prize = WheelPrizes[UnityEngine.Random.Range(0, WheelPrizes.Length)];
            SaveManager.LastWheelDate = DateTime.Today.ToString("yyyy-MM-dd");
            if (prize.Item1 > 0) SaveManager.Coins += prize.Item1;
            if (prize.Item2 > 0) SaveManager.GoldBars += prize.Item2;
            if (!string.IsNullOrEmpty(prize.Item3)) SaveManager.AddBooster(prize.Item3, 1);
            if (prize.Item4 > 0)
            {
                var lives = FindAnyObjectByType<LivesManager>();
                if (lives != null) lives.AddLives(prize.Item4);
            }
            PlayerPrefs.Save();
            if (prize.Item1 > 0) return "+" + prize.Item1 + " عملة";
            if (prize.Item2 > 0) return "+" + prize.Item2 + " ذهب";
            if (!string.IsNullOrEmpty(prize.Item3)) return "مطرقة مجانية";
            if (prize.Item4 > 0) return "+1 حياة";
            return "";
        }

        // Login calendar: call once when the game opens. Returns today's day (1-7).
        public int ClaimLoginDay()
        {
            string today = DateTime.Today.ToString("yyyy-MM-dd");
            string last = SaveManager.LastLoginDate;
            if (last == today) return SaveManager.LoginStreak;
            DateTime lastDate;
            int streak = SaveManager.LoginStreak;
            if (DateTime.TryParse(last, out lastDate) &&
                (DateTime.Today - lastDate.Date).TotalDays == 1)
            {
                streak = Mathf.Min(7, streak + 1);
            }
            else if (string.IsNullOrEmpty(last))
            {
                streak = 1;
            }
            else
            {
                streak = 1; // missed a day: streak restarts at day 1
            }
            SaveManager.LoginStreak = streak;
            SaveManager.LastLoginDate = today;
            // Day rewards: coins on days 1-6, gold bars on day 7.
            if (streak >= 7)
            {
                SaveManager.GoldBars += 10;
                SaveManager.LoginStreak = 0; // calendar restarts after day 7
            }
            else
            {
                SaveManager.Coins += 50 * streak;
            }
            PlayerPrefs.Save();
            return streak;
        }

        public string LoginRewardText(int day)
        {
            if (day >= 7) return "+10 ذهب — اليوم السابع";
            return "+" + (50 * day) + " عملة — اليوم " + day;
        }
    }
}
