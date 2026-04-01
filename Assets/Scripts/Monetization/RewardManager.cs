using UnityEngine;
using System;
using ArrowEscape.Core;
using ArrowEscape.Data;

namespace ArrowEscape.Monetization
{
    /// <summary>
    /// Manages daily login rewards and virtual economy reward flows.
    /// 
    /// Daily Reward Cycle (7 days):
    /// Day 1: 10 coins → Day 7: 200 coins → Repeats
    /// </summary>
    public class RewardManager : MonoBehaviour
    {
        public static RewardManager Instance { get; private set; }

        // ── Events ──
        public event Action<int, int> OnDailyRewardClaimed;    // (day, amount)
        public event Action<int> OnCoinsRewarded;              // (amount)
        public event Action<string> OnAchievementUnlocked;     // (achievementId)

        [Header("Debug")]
        [SerializeField] private bool showDebugLogs = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        // ═══════════════════════════════════════════════════════════
        //  DAILY REWARDS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Check if daily reward is available.
        /// </summary>
        public bool IsDailyRewardAvailable()
        {
            var save = FindObjectOfType<SaveManager>();
            return save?.IsDailyRewardAvailable() ?? false;
        }

        /// <summary>
        /// Claim daily reward. Returns the coin amount.
        /// </summary>
        public int ClaimDailyReward()
        {
            var save = FindObjectOfType<SaveManager>();
            if (save == null) return 0;

            int day = GameManager.Instance?.PlayerData?.dailyRewardDay ?? 0;
            int reward = save.ClaimDailyReward();

            if (reward > 0)
            {
                OnDailyRewardClaimed?.Invoke(day, reward);
                OnCoinsRewarded?.Invoke(reward);

                if (showDebugLogs)
                    Debug.Log($"[RewardManager] Daily reward claimed: Day {day + 1} = {reward} coins");
            }

            return reward;
        }

        /// <summary>
        /// Get info about the current daily reward.
        /// </summary>
        public DailyRewardInfo GetDailyRewardInfo()
        {
            var playerData = GameManager.Instance?.PlayerData;
            int day = playerData?.dailyRewardDay ?? 0;

            return new DailyRewardInfo
            {
                currentDay = day,
                coinAmount = Constants.DailyRewards[day % Constants.DailyRewards.Length],
                isAvailable = IsDailyRewardAvailable(),
                allDayRewards = Constants.DailyRewards
            };
        }

        // ═══════════════════════════════════════════════════════════
        //  AD REWARDS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Show a rewarded ad for coins.
        /// </summary>
        public void WatchAdForCoins()
        {
            AdManager.Instance?.ShowRewardedAd(
                onComplete: () =>
                {
                    GameManager.Instance?.RewardCoinsFromAd();
                    OnCoinsRewarded?.Invoke(Constants.WatchAdRewardCoins);

                    if (showDebugLogs)
                        Debug.Log($"[RewardManager] Ad reward: {Constants.WatchAdRewardCoins} coins");
                },
                onFailed: () =>
                {
                    if (showDebugLogs)
                        Debug.Log("[RewardManager] Ad reward failed.");
                }
            );
        }

        /// <summary>
        /// Show a rewarded ad for a hint.
        /// </summary>
        public void WatchAdForHint()
        {
            AdManager.Instance?.ShowRewardedAd(
                onComplete: () =>
                {
                    var save = FindObjectOfType<SaveManager>();
                    save?.AddHints(1);

                    if (showDebugLogs)
                        Debug.Log("[RewardManager] Ad reward: 1 hint");
                }
            );
        }

        /// <summary>
        /// Show a rewarded ad for continue after fail.
        /// </summary>
        public void WatchAdForContinue(Action onSuccess)
        {
            AdManager.Instance?.ShowRewardedAd(
                onComplete: () =>
                {
                    onSuccess?.Invoke();
                    if (showDebugLogs)
                        Debug.Log("[RewardManager] Ad reward: continue level");
                }
            );
        }

        // ═══════════════════════════════════════════════════════════
        //  LEVEL REWARDS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Calculate and grant level completion rewards.
        /// Called by GameManager.CompleteLevel().
        /// </summary>
        public int CalculateLevelReward(int stars, int levelId)
        {
            int baseReward = Gameplay.LevelValidator.GetCoinReward(stars);

            // Bonus for milestone levels
            int bonus = 0;
            if (levelId % 100 == 0) bonus = 200;      // Every 100th level
            else if (levelId % 50 == 0) bonus = 100;   // Every 50th level
            else if (levelId % 10 == 0) bonus = 50;    // Every 10th level

            int total = baseReward + bonus;
            OnCoinsRewarded?.Invoke(total);

            return total;
        }

        // ═══════════════════════════════════════════════════════════
        //  ACHIEVEMENTS (Stubs)
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Check and unlock achievements based on progress.
        /// </summary>
        public void CheckAchievements()
        {
            var playerData = GameManager.Instance?.PlayerData;
            if (playerData == null) return;

            // First level
            if (playerData.totalLevelsCompleted >= 1)
                UnlockAchievement("first_puzzle", "First Puzzle Solved!");

            // 100 levels
            if (playerData.totalLevelsCompleted >= 100)
                UnlockAchievement("centurion", "Centurion - 100 Levels!");

            // 500 levels
            if (playerData.totalLevelsCompleted >= 500)
                UnlockAchievement("master_solver", "Master Solver - 500 Levels!");

            // All 3-star on first 50
            int perfect50 = 0;
            for (int i = 1; i <= 50; i++)
            {
                var progress = playerData.GetLevelProgress(i);
                if (progress != null && progress.stars == 3) perfect50++;
            }
            if (perfect50 >= 50)
                UnlockAchievement("perfectionist", "Perfectionist - 50 Perfect Levels!");
        }

        private void UnlockAchievement(string id, string name)
        {
            Debug.Log($"[RewardManager] Achievement: {name}");
            OnAchievementUnlocked?.Invoke(id);

            // ── Google Play / Game Center ──
            // Social.ReportProgress(id, 100.0, (success) => { });
        }
    }

    /// <summary>
    /// Info about the daily reward for UI display.
    /// </summary>
    [Serializable]
    public struct DailyRewardInfo
    {
        public int currentDay;
        public int coinAmount;
        public bool isAvailable;
        public int[] allDayRewards;
    }
}
