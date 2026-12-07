// Royal Candy — persistent save data via PlayerPrefs.
// Keys are versioned (rc2_) so a future schema change cannot corrupt saves.
// Two currencies: coins (soft) and gold bars (premium). Lives refill on a
// persisted timestamp; settings include Music / SFX / Voice / Haptics
// toggles AND sliders.
using UnityEngine;

namespace RoyalCandy
{
    public static class SaveManager
    {
        private const string Prefix = "rc2_";

        public static int HighestLevelUnlocked
        {
            get => PlayerPrefs.GetInt(Prefix + "highestLevel", 1);
            set => PlayerPrefs.SetInt(Prefix + "highestLevel", Mathf.Max(1, value));
        }

        public static int Coins
        {
            get => PlayerPrefs.GetInt(Prefix + "coins", 300);
            set { PlayerPrefs.SetInt(Prefix + "coins", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int GoldBars
        {
            get => PlayerPrefs.GetInt(Prefix + "gold", 10);
            set { PlayerPrefs.SetInt(Prefix + "gold", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int StarsForLevel(int level)
        {
            return PlayerPrefs.GetInt(Prefix + "stars_" + level, 0);
        }

        public static void SetStarsForLevel(int level, int stars)
        {
            int old = StarsForLevel(level);
            if (stars > old)
            {
                PlayerPrefs.SetInt(Prefix + "stars_" + level, stars);
                PlayerPrefs.Save();
            }
        }

        public static int TotalStars()
        {
            int total = 0;
            for (int l = 1; l <= HighestLevelUnlocked; l++)
                total += StarsForLevel(l);
            return total;
        }

        public static int BoosterCount(string boosterId)
        {
            return PlayerPrefs.GetInt(Prefix + "booster_" + boosterId, 0);
        }

        public static void SetBoosterCount(string boosterId, int count)
        {
            PlayerPrefs.SetInt(Prefix + "booster_" + boosterId, Mathf.Max(0, count));
            PlayerPrefs.Save();
        }

        public static void AddBooster(string boosterId, int amount)
        {
            SetBoosterCount(boosterId, BoosterCount(boosterId) + amount);
        }

        // Was the 3-free grant already given when this booster unlocked?
        public static bool UnlockGrantGiven(string boosterId)
        {
            return PlayerPrefs.GetInt(Prefix + "unlockGiven_" + boosterId, 0) == 1;
        }

        public static void MarkUnlockGrantGiven(string boosterId)
        {
            PlayerPrefs.SetInt(Prefix + "unlockGiven_" + boosterId, 1);
            PlayerPrefs.Save();
        }

        // ---- Lives ----
        public static int LivesCount
        {
            get => PlayerPrefs.GetInt(Prefix + "lives", LivesManager.MaxLives);
            set => PlayerPrefs.SetInt(Prefix + "lives", Mathf.Clamp(value, 0, LivesManager.MaxLives + 5));
        }

        // UTC ticks of the moment the current refill period started (0 = full).
        public static long LivesTimestampTicks
        {
            get => long.TryParse(PlayerPrefs.GetString(Prefix + "livesTs", "0"), out long v) ? v : 0;
            set => PlayerPrefs.SetString(Prefix + "livesTs", value.ToString());
        }

        // ---- Settings ----
        public static bool MusicOn
        {
            get => PlayerPrefs.GetInt(Prefix + "musicOn", 1) == 1;
            set => PlayerPrefs.SetInt(Prefix + "musicOn", value ? 1 : 0);
        }

        public static bool SfxOn
        {
            get => PlayerPrefs.GetInt(Prefix + "sfxOn", 1) == 1;
            set => PlayerPrefs.SetInt(Prefix + "sfxOn", value ? 1 : 0);
        }

        public static bool VoiceOn
        {
            get => PlayerPrefs.GetInt(Prefix + "voiceOn", 1) == 1;
            set => PlayerPrefs.SetInt(Prefix + "voiceOn", value ? 1 : 0);
        }

        public static bool HapticsOn
        {
            get => PlayerPrefs.GetInt(Prefix + "haptics", 1) == 1;
            set => PlayerPrefs.SetInt(Prefix + "haptics", value ? 1 : 0);
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(Prefix + "musicVol", 0.6f);
            set => PlayerPrefs.SetFloat(Prefix + "musicVol", Mathf.Clamp01(value));
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(Prefix + "sfxVol", 0.8f);
            set => PlayerPrefs.SetFloat(Prefix + "sfxVol", Mathf.Clamp01(value));
        }

        public static float VoiceVolume
        {
            get => PlayerPrefs.GetFloat(Prefix + "voiceVol", 0.8f);
            set => PlayerPrefs.SetFloat(Prefix + "voiceVol", Mathf.Clamp01(value));
        }

        public static bool VibrationOn
        {
            get => HapticsOn;
            set => HapticsOn = value;
        }

        public static bool AnimationsOn
        {
            get => PlayerPrefs.GetInt(Prefix + "animations", 1) == 1;
            set => PlayerPrefs.SetInt(Prefix + "animations", value ? 1 : 0);
        }

        public static int Theme
        {
            get => PlayerPrefs.GetInt(Prefix + "theme", 0);
            set => PlayerPrefs.SetInt(Prefix + "theme", Mathf.Clamp(value, 0, 2));
        }

        // ---- Daily bonus / wheel / login calendar ----
        public static bool CanClaimDailyBonus()
        {
            string last = PlayerPrefs.GetString(Prefix + "dailyLast", "");
            return last != System.DateTime.Today.ToString("yyyy-MM-dd");
        }

        public static void ClaimDailyBonus()
        {
            PlayerPrefs.SetString(Prefix + "dailyLast",
                System.DateTime.Today.ToString("yyyy-MM-dd"));
            Coins += 100;
            PlayerPrefs.Save();
        }

        public static string LastWheelDate
        {
            get => PlayerPrefs.GetString(Prefix + "wheelLast", "");
            set => PlayerPrefs.SetString(Prefix + "wheelLast", value);
        }

        public static string LastLoginDate
        {
            get => PlayerPrefs.GetString(Prefix + "loginLast", "");
            set => PlayerPrefs.SetString(Prefix + "loginLast", value);
        }

        public static int LoginStreak
        {
            get => PlayerPrefs.GetInt(Prefix + "loginStreak", 0);
            set => PlayerPrefs.SetInt(Prefix + "loginStreak", Mathf.Clamp(value, 0, 7));
        }

        public static bool TutorialSeen
        {
            get => PlayerPrefs.GetInt(Prefix + "tutorialSeen", 0) == 1;
            set => PlayerPrefs.SetInt(Prefix + "tutorialSeen", value ? 1 : 0);
        }
    }
}
