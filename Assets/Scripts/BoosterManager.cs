// Royal Candy — the seven boosters, data-driven via BoosterDef.
// Hammer (L6), Bomb (L8), Shuffle (L4), +5 moves (L8), Striped Brush
// (L12), Free Switch (L15), Colour Bomb start (L10). Each booster is
// gated by CanUse(level): boosters that cannot affect the current level
// are hidden/disabled by the UI instead of being wasted.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System.Collections.Generic;
using UnityEngine;

namespace RoyalCandy
{
    public class BoosterManager : MonoBehaviour
    {
        public const string HammerId = "hammer";
        public const string BombId = "bomb";
        public const string ShuffleId = "shuffle";
        public const string ExtraMovesId = "extraMoves";
        public const string StripedBrushId = "stripedBrush";
        public const string FreeSwitchId = "freeSwitch";
        public const string ColourBombStartId = "colourBombStart";

        private List<BoosterDef> _defs;
        private BoardManager _board;
        private GameManager _game;

        private void Awake()
        {
            _board = FindAnyObjectByType<BoardManager>();
            _game = FindAnyObjectByType<GameManager>();
            EnsureDefs();
        }

        private void EnsureDefs()
        {
            if (_defs != null) return;
            _defs = new List<BoosterDef>
            {
                BoosterDef.Create(BoosterKind.Hammer, HammerId, "مطرقة",
                    "اكسر جوهرة أو حاجز واحد من اختيارك", 6, 60, 5, BoosterTiming.InGame),
                BoosterDef.Create(BoosterKind.Bomb, BombId, "قنبلة",
                    "فجّر منطقة 3×3 من اختيارك", 8, 80, 7, BoosterTiming.InGame),
                BoosterDef.Create(BoosterKind.Shuffle, ShuffleId, "خلط",
                    "أعد خلط اللوحة", 4, 50, 4, BoosterTiming.InGame),
                BoosterDef.Create(BoosterKind.ExtraMoves, ExtraMovesId, "+5 حركات",
                    "أضف 5 حركات للمستوى", 8, 70, 6, BoosterTiming.InGame),
                BoosterDef.Create(BoosterKind.StripedBrush, StripedBrushId, "فرشاة مخططة",
                    "حوّل أي جوهرة إلى جوهرة مخططة", 12, 90, 8, BoosterTiming.InGame),
                BoosterDef.Create(BoosterKind.FreeSwitch, FreeSwitchId, "تبديل حر",
                    "بدّل أي جوهرتين متجاورتين بدون مطابقة", 15, 100, 9, BoosterTiming.InGame),
                BoosterDef.Create(BoosterKind.ColourBombStart, ColourBombStartId, "قنبلة ألوان",
                    "ابدأ المستوى ومعك قنبلة ألوان على اللوحة", 10, 120, 10, BoosterTiming.PreGame)
            };
        }

        public List<BoosterDef> AllBoosters()
        {
            EnsureDefs();
            return _defs;
        }

        public BoosterDef GetDef(string boosterId)
        {
            EnsureDefs();
            foreach (var def in _defs)
                if (def.Id == boosterId) return def;
            return null;
        }

        public int Count(string boosterId)
        {
            return SaveManager.BoosterCount(boosterId);
        }

        // Only boosters that can affect the current level are usable.
        public bool CanUseNow(string boosterId)
        {
            var def = GetDef(boosterId);
            if (def == null) return false;
            if (Count(boosterId) <= 0) return false;
            LevelDef level = _game != null ? _game.CurrentDef : null;
            return def.CanUse(level);
        }

        public bool UseBooster(string boosterId)
        {
            switch (boosterId)
            {
                case HammerId: return UseHammer();
                case BombId: return UseBomb();
                case ShuffleId: return UseShuffle();
                case ExtraMovesId: return UseExtraMoves();
                case StripedBrushId: return UseStripedBrush();
                case FreeSwitchId: return UseFreeSwitch();
                case ColourBombStartId: return UseColourBombStart();
                default: return false;
            }
        }

        public bool UseHammer()
        {
            if (!CanUseNow(HammerId) || _board == null) return false;
            SaveManager.SetBoosterCount(HammerId, Count(HammerId) - 1);
            _board.CurrentTargetMode = BoardManager.TargetMode.Hammer;
            _game?.ShowToast("اختر حلوى لتكسيرها بالمطرقة");
            return true;
        }

        public bool UseBomb()
        {
            if (!CanUseNow(BombId) || _board == null) return false;
            SaveManager.SetBoosterCount(BombId, Count(BombId) - 1);
            _board.CurrentTargetMode = BoardManager.TargetMode.Bomb;
            _game?.ShowToast("اختر مكان القنبلة");
            return true;
        }

        public bool UseShuffle()
        {
            if (!CanUseNow(ShuffleId) || _board == null) return false;
            SaveManager.SetBoosterCount(ShuffleId, Count(ShuffleId) - 1);
            _board.ShuffleByBooster();
            return true;
        }

        public bool UseExtraMoves()
        {
            if (!CanUseNow(ExtraMovesId) || _game == null) return false;
            SaveManager.SetBoosterCount(ExtraMovesId, Count(ExtraMovesId) - 1);
            _game.AddMoves(5);
            return true;
        }

        public bool UseStripedBrush()
        {
            if (!CanUseNow(StripedBrushId) || _board == null) return false;
            SaveManager.SetBoosterCount(StripedBrushId, Count(StripedBrushId) - 1);
            _board.CurrentTargetMode = BoardManager.TargetMode.StripedBrush;
            _game?.ShowToast("اختر جوهرة لتحويلها لمخططة");
            return true;
        }

        public bool UseFreeSwitch()
        {
            if (!CanUseNow(FreeSwitchId) || _board == null) return false;
            SaveManager.SetBoosterCount(FreeSwitchId, Count(FreeSwitchId) - 1);
            _board.FreeSwitchArmed = true;
            _game?.ShowToast("بدّل أي جوهرتين متجاورتين مجاناً");
            return true;
        }

        // Pre-game: arms the colour bomb for the next level start.
        public bool UseColourBombStart()
        {
            if (Count(ColourBombStartId) <= 0 || _game == null) return false;
            SaveManager.SetBoosterCount(ColourBombStartId, Count(ColourBombStartId) - 1);
            _game.ColourBombStartArmed = true;
            _game?.ShowToast("ستبدأ المستوى ومعك قنبلة ألوان");
            return true;
        }
    }
}
