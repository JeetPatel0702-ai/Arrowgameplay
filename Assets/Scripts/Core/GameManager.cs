using UnityEngine;
using System;
using ArrowEscape.Data;

namespace ArrowEscape.Core
{
    /// <summary>
    /// Central game state manager. Singleton that persists across scenes.
    /// Manages game state transitions and acts as the event hub.
    /// 
    /// SETUP: Attach to a "GameManager" GameObject.
    /// Mark as DontDestroyOnLoad.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        // ═══════════════════════════════════════════════════════════
        //  STATE
        // ═══════════════════════════════════════════════════════════

        [Header("Current State")]
        [SerializeField] private GameState currentState = GameState.Loading;
        public GameState CurrentState => currentState;

        [Header("References")]
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private SaveManager saveManager;
        [SerializeField] private AudioManager audioManager;

        // ── Cached Data ──
        public PlayerData PlayerData => saveManager?.PlayerData;
        public int CurrentLevelId { get; private set; }
        public bool IsPaused { get; private set; }

        // ═══════════════════════════════════════════════════════════
        //  EVENTS
        // ═══════════════════════════════════════════════════════════

        public event Action<GameState, GameState> OnStateChanged;   // (oldState, newState)
        public event Action<int> OnLevelStarted;                     // levelId
        public event Action<int, int> OnLevelCompleted;              // levelId, stars
        public event Action OnLevelFailed;
        public event Action<int> OnCoinsChanged;                     // newTotal
        public event Action OnGamePaused;
        public event Action OnGameResumed;

        // ═══════════════════════════════════════════════════════════
        //  LIFECYCLE
        // ═══════════════════════════════════════════════════════════

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Find/create managers if not assigned
            if (saveManager == null) saveManager = GetComponentInChildren<SaveManager>() ?? gameObject.AddComponent<SaveManager>();
            if (audioManager == null) audioManager = GetComponentInChildren<AudioManager>() ?? gameObject.AddComponent<AudioManager>();
        }

        private void Start()
        {
            // Load save data
            saveManager.Load();

            // Start at main menu
            SetState(GameState.MainMenu);
        }

        // ═══════════════════════════════════════════════════════════
        //  STATE MANAGEMENT
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Transition to a new game state.
        /// </summary>
        public void SetState(GameState newState)
        {
            if (currentState == newState) return;

            GameState oldState = currentState;
            currentState = newState;

            // Handle state transitions
            switch (newState)
            {
                case GameState.Playing:
                    Time.timeScale = 1f;
                    IsPaused = false;
                    break;
                case GameState.Paused:
                    Time.timeScale = 0f;
                    IsPaused = true;
                    OnGamePaused?.Invoke();
                    break;
                case GameState.LevelComplete:
                    Time.timeScale = 1f;
                    break;
                case GameState.MainMenu:
                    Time.timeScale = 1f;
                    IsPaused = false;
                    break;
            }

            OnStateChanged?.Invoke(oldState, newState);
        }

        // ═══════════════════════════════════════════════════════════
        //  LEVEL FLOW
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Start playing a specific level.
        /// </summary>
        public void StartLevel(int levelId)
        {
            CurrentLevelId = levelId;
            SetState(GameState.Playing);

            if (levelManager != null)
                levelManager.LoadLevel(levelId);

            OnLevelStarted?.Invoke(levelId);

            // Adaptive music
            audioManager?.SetMusicIntensity(Constants.MusicVolumeNormal);
        }

        /// <summary>
        /// Continue from the player's current level.
        /// </summary>
        public void ContinueGame()
        {
            int level = PlayerData?.currentLevel ?? 1;
            StartLevel(level);
        }

        /// <summary>
        /// Called when a level is completed successfully.
        /// </summary>
        public void CompleteLevel(int stars)
        {
            SetState(GameState.LevelComplete);

            // Award coins
            int coinReward = Gameplay.LevelValidator.GetCoinReward(stars);
            PlayerData?.AddCoins(coinReward);
            OnCoinsChanged?.Invoke(PlayerData?.coins ?? 0);

            // Update progress
            PlayerData?.SetLevelProgress(
                CurrentLevelId,
                stars,
                Gameplay.PhysicsController.Instance?.GetMoveCount() ?? 0,
                0f // time is tracked by LevelValidator
            );

            // Unlock next level
            int nextLevel = CurrentLevelId + 1;
            if (PlayerData != null && nextLevel > PlayerData.highestUnlockedLevel)
            {
                PlayerData.highestUnlockedLevel = nextLevel;
                PlayerData.currentLevel = nextLevel;
            }

            PlayerData.totalLevelsCompleted++;

            // Save
            saveManager?.Save();

            // Events
            OnLevelCompleted?.Invoke(CurrentLevelId, stars);

            // Victory music
            audioManager?.SetMusicIntensity(Constants.MusicVolumeComplete);
            audioManager?.PlaySFX("level_win");
        }

        /// <summary>
        /// Restart the current level.
        /// </summary>
        public void RestartLevel()
        {
            StartLevel(CurrentLevelId);
        }

        /// <summary>
        /// Go to the next level.
        /// </summary>
        public void NextLevel()
        {
            StartLevel(CurrentLevelId + 1);
        }

        // ═══════════════════════════════════════════════════════════
        //  PAUSE / RESUME
        // ═══════════════════════════════════════════════════════════

        public void PauseGame()
        {
            if (currentState == GameState.Playing)
                SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (currentState == GameState.Paused)
            {
                SetState(GameState.Playing);
                OnGameResumed?.Invoke();
            }
        }

        public void TogglePause()
        {
            if (currentState == GameState.Playing)
                PauseGame();
            else if (currentState == GameState.Paused)
                ResumeGame();
        }

        // ═══════════════════════════════════════════════════════════
        //  ECONOMY
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Use a hint (costs coins or uses hint count).
        /// </summary>
        public bool UseHint()
        {
            if (PlayerData == null) return false;

            bool used = PlayerData.UseHint();
            if (!used)
            {
                // Could trigger rewarded ad prompt here
                return false;
            }

            saveManager?.Save();
            return true;
        }

        /// <summary>
        /// Spend coins for undo.
        /// </summary>
        public bool UseUndo()
        {
            if (PlayerData == null) return false;
            if (!PlayerData.SpendCoins(Constants.UndoCostCoins)) return false;

            OnCoinsChanged?.Invoke(PlayerData.coins);
            saveManager?.Save();
            return true;
        }

        /// <summary>
        /// Skip the current level (costs coins).
        /// </summary>
        public bool SkipLevel()
        {
            if (PlayerData == null) return false;
            if (!PlayerData.SpendCoins(Constants.SkipLevelCostCoins)) return false;

            OnCoinsChanged?.Invoke(PlayerData.coins);
            CompleteLevel(0); // 0 stars for skip
            return true;
        }

        /// <summary>
        /// Add coins from ad reward.
        /// </summary>
        public void RewardCoinsFromAd()
        {
            PlayerData?.AddCoins(Constants.WatchAdRewardCoins);
            PlayerData.totalAdsWatched++;
            OnCoinsChanged?.Invoke(PlayerData?.coins ?? 0);
            saveManager?.Save();
        }

        // ═══════════════════════════════════════════════════════════
        //  NAVIGATION
        // ═══════════════════════════════════════════════════════════

        public void GoToMainMenu()
        {
            SetState(GameState.MainMenu);
        }

        public void GoToLevelSelect()
        {
            SetState(GameState.LevelSelect);
        }

        public void GoToSettings()
        {
            SetState(GameState.Settings);
        }

        public void GoToShop()
        {
            SetState(GameState.Shop);
        }

        // ═══════════════════════════════════════════════════════════
        //  APPLICATION LIFECYCLE
        // ═══════════════════════════════════════════════════════════

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                saveManager?.Save();
            }
        }

        private void OnApplicationQuit()
        {
            saveManager?.Save();
        }
    }
}
