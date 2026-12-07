// Royal Candy — the four boosters.
using UnityEngine;

namespace RoyalCandy
{
    public class BoosterManager : MonoBehaviour
    {
        public const string HammerId = "hammer";
        public const string BombId = "bomb";
        public const string ShuffleId = "shuffle";
        public const string ExtraMovesId = "extraMoves";

        private BoardManager _board;
        private GameManager _game;

        private void Awake()
        {
            _board = FindAnyObjectByType<BoardManager>();
            _game = FindAnyObjectByType<GameManager>();
        }

        public int Count(string boosterId)
        {
            return SaveManager.BoosterCount(boosterId);
        }

        public bool UseHammer()
        {
            if (Count(HammerId) <= 0 || _board == null) return false;
            SaveManager.SetBoosterCount(HammerId, Count(HammerId) - 1);
            _board.CurrentTargetMode = BoardManager.TargetMode.Hammer;
            _game?.ShowToast("اختر حلوى لتكسيرها بالمطرقة");
            return true;
        }

        public bool UseBomb()
        {
            if (Count(BombId) <= 0 || _board == null) return false;
            SaveManager.SetBoosterCount(BombId, Count(BombId) - 1);
            _board.CurrentTargetMode = BoardManager.TargetMode.Bomb;
            _game?.ShowToast("اختر مكان القنبلة");
            return true;
        }

        public bool UseShuffle()
        {
            if (Count(ShuffleId) <= 0 || _board == null) return false;
            SaveManager.SetBoosterCount(ShuffleId, Count(ShuffleId) - 1);
            _board.ShuffleByBooster();
            return true;
        }

        public bool UseExtraMoves()
        {
            if (Count(ExtraMovesId) <= 0 || _game == null) return false;
            SaveManager.SetBoosterCount(ExtraMovesId, Count(ExtraMovesId) - 1);
            _game.AddMoves(5);
            return true;
        }
    }
}
