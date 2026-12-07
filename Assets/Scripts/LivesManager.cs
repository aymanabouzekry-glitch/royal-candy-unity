// Royal Candy — lives: 5 lives, 1 life every 30 minutes.
// The refill timestamp is persisted in PlayerPrefs so lives keep
// refilling while the game is closed. Clock changes are guarded by
// clamping elapsed time to a sane range.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System;
using UnityEngine;

namespace RoyalCandy
{
    public class LivesManager : MonoBehaviour
    {
        public const int MaxLives = 5;
        public const int RegenMinutes = 30;

        public int Lives
        {
            get
            {
                RefillFromTime();
                return SaveManager.LivesCount;
            }
        }

        public bool HasLives()
        {
            return Lives > 0;
        }

        // Lose one life (called on a failed level). Returns false if none left.
        public bool LoseLife()
        {
            RefillFromTime();
            if (SaveManager.LivesCount <= 0) return false;
            SaveManager.LivesCount = SaveManager.LivesCount - 1;
            if (SaveManager.LivesCount < MaxLives && SaveManager.LivesTimestampTicks <= 0)
                SaveManager.LivesTimestampTicks = DateTime.UtcNow.Ticks;
            PlayerPrefs.Save();
            return true;
        }

        public void AddLives(int amount)
        {
            RefillFromTime();
            SaveManager.LivesCount = Mathf.Min(MaxLives + 5, SaveManager.LivesCount + amount);
            if (SaveManager.LivesCount >= MaxLives)
                SaveManager.LivesTimestampTicks = 0;
            PlayerPrefs.Save();
        }

        public void RefillToFull()
        {
            SaveManager.LivesCount = MaxLives;
            SaveManager.LivesTimestampTicks = 0;
            PlayerPrefs.Save();
        }

        // "Next life in mm:ss" — TimeSpan.Zero when full.
        public TimeSpan TimeToNextLife()
        {
            RefillFromTime();
            if (SaveManager.LivesCount >= MaxLives) return TimeSpan.Zero;
            long ticks = SaveManager.LivesTimestampTicks;
            if (ticks <= 0) return TimeSpan.FromMinutes(RegenMinutes);
            DateTime last = new DateTime(ticks, DateTimeKind.Utc);
            TimeSpan elapsed = DateTime.UtcNow - last;
            if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
            TimeSpan period = TimeSpan.FromMinutes(RegenMinutes);
            TimeSpan remaining = period - TimeSpan.FromTicks(elapsed.Ticks % period.Ticks);
            if (remaining <= TimeSpan.Zero) return TimeSpan.Zero;
            return remaining;
        }

        public string NextLifeText()
        {
            if (Lives >= MaxLives) return "";
            TimeSpan t = TimeToNextLife();
            return string.Format("{0:D2}:{1:D2}", (int)t.TotalMinutes, t.Seconds);
        }

        private void RefillFromTime()
        {
            int lives = SaveManager.LivesCount;
            if (lives >= MaxLives)
            {
                if (SaveManager.LivesTimestampTicks != 0)
                    SaveManager.LivesTimestampTicks = 0;
                return;
            }
            long ticks = SaveManager.LivesTimestampTicks;
            if (ticks <= 0)
            {
                SaveManager.LivesTimestampTicks = DateTime.UtcNow.Ticks;
                PlayerPrefs.Save();
                return;
            }
            DateTime last = new DateTime(ticks, DateTimeKind.Utc);
            TimeSpan elapsed = DateTime.UtcNow - last;
            // Guard against clock jumps backwards / absurd values.
            if (elapsed < TimeSpan.Zero) elapsed = TimeSpan.Zero;
            if (elapsed > TimeSpan.FromDays(7)) elapsed = TimeSpan.FromDays(7);
            int gained = (int)(elapsed.TotalMinutes / RegenMinutes);
            if (gained <= 0) return;
            lives = Mathf.Min(MaxLives, lives + gained);
            SaveManager.LivesCount = lives;
            if (lives >= MaxLives)
            {
                SaveManager.LivesTimestampTicks = 0;
            }
            else
            {
                long usedTicks = gained * TimeSpan.FromMinutes(RegenMinutes).Ticks;
                SaveManager.LivesTimestampTicks = last.Ticks + usedTicks;
            }
            PlayerPrefs.Save();
        }
    }
}
