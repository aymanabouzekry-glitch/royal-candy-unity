// Royal Candy — boosters as ScriptableObject classes.
// Every booster knows its unlock level, prices and whether it can affect
// the current level (CanUse gating): a booster that cannot help on this
// level is hidden/disabled instead of letting the player waste it.
// First unlock grants 3 free (BoosterManager.GrantUnlockBoosters).
// Original game: "Royal Candy" / "الحلوى الملكية".
using UnityEngine;

namespace RoyalCandy
{
    public enum BoosterKind
    {
        Hammer = 0,       // in-game: smash 1 jewel/blocker of your choice
        Bomb = 1,         // in-game: blast a 3x3 area of your choice
        Shuffle = 2,      // in-game: reshuffle the board
        ExtraMoves = 3,   // in-game / on fail: +5 moves
        StripedBrush = 4, // in-game: paint any jewel into a striped jewel
        FreeSwitch = 5,   // in-game: swap any 2 adjacent jewels, no match needed, free
        ColourBombStart = 6 // pre-game: start the level with a colour bomb on the board
    }

    public enum BoosterTiming
    {
        InGame = 0,
        PreGame = 1,
        Consolation = 2
    }

    public class BoosterDef : ScriptableObject
    {
        public BoosterKind Kind;
        public string Id = "";
        public string ArabicName = "";
        public string Description = "";
        public int UnlockLevel = 1;
        public int CoinPrice;
        public int GoldPrice;
        public BoosterTiming Timing = BoosterTiming.InGame;

        public static BoosterDef Create(BoosterKind kind, string id, string arabicName,
            string description, int unlockLevel, int coinPrice, int goldPrice,
            BoosterTiming timing)
        {
            var def = CreateInstance<BoosterDef>();
            def.Kind = kind;
            def.Id = id;
            def.ArabicName = arabicName;
            def.Description = description;
            def.UnlockLevel = unlockLevel;
            def.CoinPrice = coinPrice;
            def.GoldPrice = goldPrice;
            def.Timing = timing;
            return def;
        }

        // Can this booster do anything on this level? Hide it when it cannot.
        public virtual bool CanUse(LevelDef level)
        {
            if (level == null) return false;
            if (level.Level < UnlockLevel) return false;
            switch (Kind)
            {
                case BoosterKind.Hammer:
                case BoosterKind.Bomb:
                case BoosterKind.Shuffle:
                case BoosterKind.ExtraMoves:
                case BoosterKind.StripedBrush:
                case BoosterKind.FreeSwitch:
                case BoosterKind.ColourBombStart:
                    return true;
                default:
                    return true;
            }
        }

        // Is the booster unlocked yet (by player progress)?
        public bool IsUnlocked()
        {
            return SaveManager.HighestLevelUnlocked >= UnlockLevel;
        }
    }
}
