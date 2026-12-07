// Royal Candy — game flow: start level, consume moves, win/lose checks.
using UnityEngine;

namespace RoyalCandy
{
    public class GameManager : MonoBehaviour
    {
        public int CurrentLevel { get; private set; } = 1;
        public int MovesLeft { get; private set; }
        public int Score => _score != null ? _score.Score : 0;
        public bool IsPlaying { get; private set; }
        public string GoalText { get; private set; } = "";

        private LevelDef _def;
        private BoardManager _board;
        private ScoreManager _score;
        private UIManager _ui;
        private AudioManager _audio;
        private AdMobManager _ads;

        private void Awake()
        {
            _board = FindAnyObjectByType<BoardManager>();
            _score = FindAnyObjectByType<ScoreManager>();
            _ui = FindAnyObjectByType<UIManager>();
            _audio = FindAnyObjectByType<AudioManager>();
            _ads = FindAnyObjectByType<AdMobManager>();
            if (_board != null) _board.OnBoardSettled += CheckEndOfTurn;
        }

        private void Start()
        {
            _ads?.Initialise();
            _ui?.ShowMenu();
        }

        public void StartLevel(int level)
        {
            if (level < 1) level = 1;
            CurrentLevel = level;
            _def = LevelGenerator.GetLevelDef(level);
            MovesLeft = _def.Moves;
            IsPlaying = true;
            _score.BeginLevel(_def.TargetScore);
            GoalText = BuildGoalText(_def);
            _board.SetupLevel(_def);
            _ui.ShowGame();
            _ui.RefreshHUD();
        }

        public void ConsumeMove()
        {
            if (!IsPlaying) return;
            MovesLeft = Mathf.Max(0, MovesLeft - 1);
            _ui.RefreshHUD();
        }

        public void AddMoves(int amount)
        {
            MovesLeft += amount;
            _ui.RefreshHUD();
            ShowToast("+" + amount + " حركات");
        }

        public void ShowToast(string msg)
        {
            _ui?.ShowToast(msg);
        }

        private void CheckEndOfTurn()
        {
            if (!IsPlaying) return;
            if (IsGoalMet())
            {
                WinLevel();
                return;
            }
            if (MovesLeft <= 0)
            {
                LoseLevel();
            }
        }

        private bool IsGoalMet()
        {
            switch (_def.Goal)
            {
                case GoalType.Points:
                    return _score.Score >= _def.TargetScore;
                case GoalType.Jelly:
                    return _board.JellyRemaining <= 0;
                case GoalType.Collect:
                    return _board.ClearedCounts[_def.CollectType] >= _def.CollectCount;
                case GoalType.Combined:
                    return _board.JellyRemaining <= 0 &&
                        _board.ClearedCounts[_def.CollectType] >= _def.CollectCount;
                default:
                    return false;
            }
        }

        private string BuildGoalText(LevelDef def)
        {
            switch (def.Goal)
            {
                case GoalType.Points:
                    return "اجمع " + def.TargetScore + " نقطة";
                case GoalType.Jelly:
                    return "أزل " + def.JellyCount + " جيلي ذهبي";
                case GoalType.Collect:
                    return "اجمع " + def.CollectCount + " " +
                        JewelData.ArabicNames[(int)def.CollectType];
                case GoalType.Combined:
                    return "جيلي " + def.JellyCount + " + اجمع " + def.CollectCount + " " +
                        JewelData.ArabicNames[(int)def.CollectType];
                default:
                    return "";
            }
        }

        private void WinLevel()
        {
            IsPlaying = false;
            int stars = _score.StarsEarned();
            int coins = _score.CoinsForWin(stars);
            SaveManager.Coins += coins;
            SaveManager.SetStarsForLevel(CurrentLevel, stars);
            if (CurrentLevel >= SaveManager.HighestLevelUnlocked)
                SaveManager.HighestLevelUnlocked = CurrentLevel + 1;
            PlayerPrefs.Save();
            _audio?.PlayWin();
            _ui.ShowWin(stars, coins);
            _ui.RefreshHUD();
            _ads?.ShowInterstitial(); // placeholder no-op until AdMob is set up
        }

        private void LoseLevel()
        {
            IsPlaying = false;
            _audio?.PlayLose();
            _ui.ShowLose();
        }
    }
}
