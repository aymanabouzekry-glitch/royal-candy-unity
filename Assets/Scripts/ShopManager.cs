// Royal Candy — shop: two currencies (coins + gold bars), three sinks
// (lives / moves / boosters). Boosters can be bought with coins or gold;
// lives and +5 moves can be bought with gold. Daily bonus: +100 coins.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System.Collections.Generic;
using UnityEngine;

namespace RoyalCandy
{
    public class ShopManager : MonoBehaviour
    {
        public static readonly Dictionary<string, int> Prices =
            new Dictionary<string, int>
            {
                { BoosterManager.HammerId, 60 },
                { BoosterManager.BombId, 80 },
                { BoosterManager.ShuffleId, 50 },
                { BoosterManager.ExtraMovesId, 70 },
                { BoosterManager.StripedBrushId, 90 },
                { BoosterManager.FreeSwitchId, 100 },
                { BoosterManager.ColourBombStartId, 120 }
            };

        public static readonly Dictionary<string, int> GoldPrices =
            new Dictionary<string, int>
            {
                { BoosterManager.HammerId, 5 },
                { BoosterManager.BombId, 7 },
                { BoosterManager.ShuffleId, 4 },
                { BoosterManager.ExtraMovesId, 6 },
                { BoosterManager.StripedBrushId, 8 },
                { BoosterManager.FreeSwitchId, 9 },
                { BoosterManager.ColourBombStartId, 10 }
            };

        public static readonly Dictionary<string, string> ArabicNames =
            new Dictionary<string, string>
            {
                { BoosterManager.HammerId, "مطرقة" },
                { BoosterManager.BombId, "قنبلة" },
                { BoosterManager.ShuffleId, "خلط" },
                { BoosterManager.ExtraMovesId, "+5 حركات" },
                { BoosterManager.StripedBrushId, "فرشاة مخططة" },
                { BoosterManager.FreeSwitchId, "تبديل حر" },
                { BoosterManager.ColourBombStartId, "قنبلة ألوان" }
            };

        public const int LifeGoldPrice = 10;
        public const int FullLivesGoldPrice = 30;

        public bool BuyBooster(string boosterId)
        {
            if (!Prices.TryGetValue(boosterId, out int price)) return false;
            if (SaveManager.Coins < price) return false;
            SaveManager.Coins -= price;
            SaveManager.AddBooster(boosterId, 1);
            return true;
        }

        public bool BuyBoosterWithGold(string boosterId)
        {
            if (!GoldPrices.TryGetValue(boosterId, out int price)) return false;
            if (SaveManager.GoldBars < price) return false;
            SaveManager.GoldBars -= price;
            SaveManager.AddBooster(boosterId, 1);
            return true;
        }

        public bool BuyLife()
        {
            if (SaveManager.GoldBars < LifeGoldPrice) return false;
            var lives = FindAnyObjectByType<LivesManager>();
            if (lives == null) return false;
            SaveManager.GoldBars -= LifeGoldPrice;
            lives.AddLives(1);
            return true;
        }

        public bool BuyFullLives()
        {
            if (SaveManager.GoldBars < FullLivesGoldPrice) return false;
            var lives = FindAnyObjectByType<LivesManager>();
            if (lives == null) return false;
            SaveManager.GoldBars -= FullLivesGoldPrice;
            lives.RefillToFull();
            return true;
        }

        public bool ClaimDailyBonus()
        {
            if (!SaveManager.CanClaimDailyBonus()) return false;
            SaveManager.ClaimDailyBonus(); // +100 coins
            return true;
        }
    }
}
