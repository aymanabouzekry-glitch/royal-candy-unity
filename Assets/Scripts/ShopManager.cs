// Royal Candy — shop (buy boosters with coins) and daily bonus.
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
                { BoosterManager.ExtraMovesId, 70 }
            };

        public static readonly Dictionary<string, string> ArabicNames =
            new Dictionary<string, string>
            {
                { BoosterManager.HammerId, "مطرقة" },
                { BoosterManager.BombId, "قنبلة" },
                { BoosterManager.ShuffleId, "خلط" },
                { BoosterManager.ExtraMovesId, "+5 حركات" }
            };

        public bool BuyBooster(string boosterId)
        {
            if (!Prices.TryGetValue(boosterId, out int price)) return false;
            if (SaveManager.Coins < price) return false;
            SaveManager.Coins -= price;
            SaveManager.AddBooster(boosterId, 1);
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
