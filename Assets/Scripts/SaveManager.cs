// Royal Candy — persistent save data via PlayerPrefs.
// Keys are versioned (rc2_) so a future schema change cannot corrupt saves.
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

        public static bool VibrationOn
        {
            get => PlayerPrefs.GetInt(Prefix + "vibration", 1) == 1;
            set => PlayerPrefs.SetInt(Prefix + "vibration", value ? 1 : 0);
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

        // ---- Daily bonus ----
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
    }
}
