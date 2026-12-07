// Royal Candy — game flow: level intro -> start level -> consume moves
// -> win/lose checks. Win: remaining moves convert to bonus effects and
// score, then stars fill one by one. Lose: costs 1 life; the lose screen
// offers +5 moves (gold) or a free retry. A candy-bomb reaching 0 also
// loses the level immediately.
// Original game: "Royal Candy" / "الحلوى الملكية".
using System.Collections;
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
        public bool ColourBombStartArmed { get; set; }
        public LevelDef CurrentDef => _def;

        private LevelDef _def;
        private BoardManager _board;
        private ScoreManager _score;
        private UIManager _ui;
        private AudioManager _audio;
        private AdMobManager _ads;
        private LivesManager _lives;
        private TutorialManager _tutorial;
        private DailyRewards _daily;

        private void Awake()
        {
            _board = FindAnyObjectByType<BoardManager>();
            _score = FindAnyObjectByType<ScoreManager>();
            _ui = FindAnyObjectByType<UIManager>();
            _audio = FindAnyObjectByType<AudioManager>();
            _ads = FindAnyObjectByType<AdMobManager>();
            _lives = gameObject.GetComponent<LivesManager>();
            if (_lives == null) _lives = gameObject.AddComponent<LivesManager>();
            _tutorial = gameObject.GetComponent<TutorialManager>();
            if (_tutorial == null) _tutorial = gameObject.AddComponent<TutorialManager>();
            _daily = gameObject.GetComponent<DailyRewards>();
            if (_daily == null) _daily = gameObject.AddComponent<DailyRewards>();
            if (_board != null)
            {
                _board.OnBoardSettled += CheckEndOfTurn;
                _board.OnCandyBombExploded += OnCandyBombExploded;
            }
        }

        private void Start()
        {
            _ads?.Initialise();
            _audio?.CrossfadeToLevel(false);
            if (_daily != null)
            {
                int day = _daily.ClaimLoginDay();
                if (day > 0) ShowToast(_daily.LoginRewardText(day));
            }
            GrantUnlockBoosters();
            _ui?.ShowMenu();
        }

        // Level intro screen first (goal, moves, 1-line tip, Play).
        // The board is built only when the player taps Play.
        public void StartLevel(int level)
        {
            if (level < 1) level = 1;
            CurrentLevel = level;
            _def = LevelGenerator.GetLevelDef(level);
            GoalText = BuildGoalText(_def);
            GrantUnlockBoosters();
            if (_lives != null && !_lives.HasLives())
            {
                ShowToast("لا توجد حياة — انتظر أو اشترِ حياة من المتجر");
                _ui?.ShowShop();
                return;
            }
            _ui?.ShowLevelIntro(_def, BeginLevelAfterIntro);
        }

        private void BeginLevelAfterIntro()
        {
            MovesLeft = _def.Moves;
            IsPlaying = true;
            _score.BeginLevel(_def.TargetScore, _def.StarThresholds);
            _board.SetupLevel(_def);
            _audio?.CrossfadeToLevel(true);
            _ui.ShowGame();
            _ui.RefreshHUD();
            if (_def.Level == 1 && !SaveManager.TutorialSeen)
                ShowToast(_tutorial.FirstInstruction());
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

        // +5 moves on the lose screen: costs 10 gold bars.
        public bool BuyContinueMoves()
        {
            if (SaveManager.GoldBars < 10)
            {
                ShowToast("ذهبك لا يكفي — تحتاج 10 ذهب");
                return false;
            }
            SaveManager.GoldBars -= 10;
            MovesLeft += 5;
            IsPlaying = true;
            _ui.ShowGame();
            _ui.RefreshHUD();
            ShowToast("+5 حركات — بالتوفيق");
            return true;
        }

        // Retry after a loss: the life was already spent on the loss.
        public void RetryLevel()
        {
            StartLevel(CurrentLevel);
        }

        public void ShowToast(string msg)
        {
            _ui?.ShowToast(msg);
        }

        private void OnCandyBombExploded()
        {
            if (!IsPlaying) return;
            ShowToast("انفجرت قنبلة الحلوى");
            LoseLevel();
        }

        private void CheckEndOfTurn()
        {
            if (!IsPlaying) return;
            if (IsGoalMet())
            {
                StartCoroutine(WinLevelSequence());
                return;
            }
            if (MovesLeft <= 0)
            {
                LoseLevel();
            }
        }

        private bool IsGoalMet()
        {
            if (_def == null) return false;
            switch (_def.Goal)
            {
                case GoalType.Points:
                    return _score.Score >= _def.TargetScore;
                case GoalType.Jelly:
                    return _board.JellyRemaining <= 0;
                case GoalType.Collect:
                    return _board.ClearedCounts[_def.CollectType] >= _def.CollectCount;
                case GoalType.Deliver:
                    return _board.DeliverCollected >= _def.DeliverCount;
                case GoalType.Combined:
                    // Jelly + the second goal (usually a collect order).
                    return _board.JellyRemaining <= 0 &&
                        (_def.SecondGoal == GoalKind.None || IsGoalKindMet(_def.SecondGoal));
                default:
                    return false;
            }
        }

        private bool IsGoalKindMet(GoalKind kind)
        {
            switch (kind)
            {
                case GoalKind.Points:
                    return _score.Score >= _def.TargetScore;
                case GoalKind.Jelly:
                    return _board.JellyRemaining <= 0;
                case GoalKind.Collect:
                    return _board.ClearedCounts[_def.CollectType2] >= _def.CollectCount2;
                case GoalKind.Deliver:
                    return _board.DeliverCollected >= _def.DeliverCount;
                case GoalKind.None:
                    return true;
                default:
                    return false;
            }
        }

        private string BuildGoalText(LevelDef def)
        {
            if (def.Goal == GoalType.Combined)
            {
                string text = "أزل " + def.JellyCount + " جيلي ذهبي";
                if (def.SecondGoal != GoalKind.None)
                    text += " + اجمع " + def.CollectCount2 + " " +
                        JewelData.ArabicNames[(int)def.CollectType2];
                return text;
            }
            switch (def.Goal)
            {
                case GoalType.Points:
                    return "اجمع " + def.TargetScore + " نقطة";
                case GoalType.Jelly:
                    return "أزل " + def.JellyCount + " جيلي ذهبي";
                case GoalType.Collect:
                    return "اجمع " + def.CollectCount + " " +
                        JewelData.ArabicNames[(int)def.CollectType];
                case GoalType.Deliver:
                    return "أوصل " + def.DeliverCount + " " +
                        JewelData.ArabicNames[(int)def.CollectType] + " للأسفل";
                default:
                    return "";
            }
        }

        // Win beats: banner -> remaining-move conversion -> stars one by one
        // -> score count-up -> confetti. The UI animates the stars/count-up.
        private IEnumerator WinLevelSequence()
        {
            IsPlaying = false;
            // Convert remaining moves: 1 move = 1 bonus effect, 600 points each.
            int bonusMoves = MovesLeft;
            if (bonusMoves > 0)
            {
                _ui.ShowWinBanner("رائع! اكتمل الهدف");
                yield return new WaitForSeconds(0.9f);
                _score.AddSpecialBonus(bonusMoves * 600);
                _ui.ShowWinBanner("+" + (bonusMoves * 600) + " نقطة مكافأة");
                _ui.RefreshHUD();
                yield return new WaitForSeconds(0.9f);
            }
            int stars = _score.StarsEarned();
            int coins = _score.CoinsForWin(stars);
            SaveManager.Coins += coins;
            SaveManager.GoldBars += stars >= 3 ? 2 : 0;
            SaveManager.SetStarsForLevel(CurrentLevel, stars);
            if (CurrentLevel >= SaveManager.HighestLevelUnlocked)
                SaveManager.HighestLevelUnlocked = CurrentLevel + 1;
            PlayerPrefs.Save();
            _audio?.PlayWinFanfare();
            _audio?.CrossfadeToLevel(false);
            _ui.ShowWin(stars, coins);
            _ui.RefreshHUD();
            _ads?.ShowInterstitial(); // placeholder no-op until AdMob is set up
        }

        private void LoseLevel()
        {
            IsPlaying = false;
            _lives?.LoseLife();
            _audio?.PlayLoseSting();
            _audio?.CrossfadeToLevel(false);
            _ui.ShowLose();
        }

        // 3 free boosters the first time each booster unlocks.
        private void GrantUnlockBoosters()
        {
            var boosters = FindAnyObjectByType<BoosterManager>();
            if (boosters == null) return;
            foreach (var def in boosters.AllBoosters())
            {
                if (def.IsUnlocked() && !SaveManager.UnlockGrantGiven(def.Id))
                {
                    SaveManager.MarkUnlockGrantGiven(def.Id);
                    SaveManager.AddBooster(def.Id, 3);
                    ShowToast("هدية: 3 " + def.ArabicName + " مجاناً");
                }
            }
        }
    }
}
