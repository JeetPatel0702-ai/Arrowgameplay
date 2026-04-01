using UnityEngine;
using ArrowEscape.Data;
using ArrowEscape.Utils;

namespace ArrowEscape.Core
{
    /// <summary>
    /// Handles saving and loading player data using PlayerPrefs + JSON.
    /// Auto-saves on level complete and app lifecycle events.
    /// 
    /// SETUP: Child of GameManager or standalone persistent object.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        [Header("Debug")]
        [SerializeField] private bool enableLogging = false;

        private PlayerData playerData;
        public PlayerData PlayerData => playerData;

        private bool isDirty;

        private void Awake()
        {
            playerData = new PlayerData();
        }

        // ═══════════════════════════════════════════════════════════
        //  LOAD / SAVE
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Load player data from PlayerPrefs.
        /// Creates default data if no save exists.
        /// </summary>
        public void Load()
        {
            if (PlayerPrefs.HasKey(Constants.SaveKey))
            {
                string json = PlayerPrefs.GetString(Constants.SaveKey);
                try
                {
                    playerData = JsonHelper.DeserializePlayerData(json);
                    if (enableLogging)
                        Debug.Log($"[SaveManager] Loaded: Level {playerData.currentLevel}, Coins {playerData.coins}");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[SaveManager] Failed to load save data: {e.Message}");
                    playerData = new PlayerData();
                }
            }
            else
            {
                playerData = new PlayerData();
                if (enableLogging)
                    Debug.Log("[SaveManager] No save found, created new player data.");
            }

            isDirty = false;
        }

        /// <summary>
        /// Save player data to PlayerPrefs.
        /// </summary>
        public void Save()
        {
            if (playerData == null) return;

            try
            {
                string json = JsonHelper.SerializePlayerData(playerData);
                PlayerPrefs.SetString(Constants.SaveKey, json);
                PlayerPrefs.Save();
                isDirty = false;

                if (enableLogging)
                    Debug.Log($"[SaveManager] Saved: Level {playerData.currentLevel}, Coins {playerData.coins}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[SaveManager] Failed to save: {e.Message}");
            }
        }

        /// <summary>
        /// Mark data as changed (will save on next auto-save).
        /// </summary>
        public void MarkDirty()
        {
            isDirty = true;
        }

        // ═══════════════════════════════════════════════════════════
        //  SETTINGS
        // ═══════════════════════════════════════════════════════════

        public PlayerSettings GetSettings()
        {
            return playerData?.settings ?? new PlayerSettings();
        }

        public void SetSoundEnabled(bool enabled)
        {
            if (playerData == null) return;
            playerData.settings.soundEnabled = enabled;
            Save();
        }

        public void SetMusicEnabled(bool enabled)
        {
            if (playerData == null) return;
            playerData.settings.musicEnabled = enabled;
            Save();
        }

        public void SetVibrationEnabled(bool enabled)
        {
            if (playerData == null) return;
            playerData.settings.vibrationEnabled = enabled;
            Save();
        }

        public void SetSoundVolume(float volume)
        {
            if (playerData == null) return;
            playerData.settings.soundVolume = Mathf.Clamp01(volume);
            Save();
        }

        public void SetMusicVolume(float volume)
        {
            if (playerData == null) return;
            playerData.settings.musicVolume = Mathf.Clamp01(volume);
            Save();
        }

        // ═══════════════════════════════════════════════════════════
        //  PURCHASES
        // ═══════════════════════════════════════════════════════════

        public void SetAdsRemoved(bool removed)
        {
            if (playerData == null) return;
            playerData.adsRemoved = removed;
            Save();
        }

        public void SetPremiumPass(bool premium)
        {
            if (playerData == null) return;
            playerData.premiumPass = premium;
            playerData.adsRemoved = true;
            playerData.unlimitedHints = true;
            Save();
        }

        public void AddHints(int count)
        {
            if (playerData == null) return;
            playerData.hints += count;
            Save();
        }

        public void SetUnlimitedHints(bool unlimited)
        {
            if (playerData == null) return;
            playerData.unlimitedHints = unlimited;
            Save();
        }

        // ═══════════════════════════════════════════════════════════
        //  DAILY REWARDS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Check if daily reward is available.
        /// </summary>
        public bool IsDailyRewardAvailable()
        {
            if (playerData == null) return false;
            string today = System.DateTime.Now.ToString("yyyy-MM-dd");
            return playerData.lastDailyClaimDate != today;
        }

        /// <summary>
        /// Claim daily reward. Returns coin amount, or 0 if already claimed.
        /// </summary>
        public int ClaimDailyReward()
        {
            if (!IsDailyRewardAvailable()) return 0;

            int day = playerData.dailyRewardDay;
            int reward = Constants.DailyRewards[day % Constants.DailyRewards.Length];

            playerData.AddCoins(reward);
            playerData.dailyRewardDay = (day + 1) % Constants.DailyRewards.Length;
            playerData.lastDailyClaimDate = System.DateTime.Now.ToString("yyyy-MM-dd");

            Save();
            return reward;
        }

        /// <summary>
        /// Get the current daily reward amount (before claiming).
        /// </summary>
        public int GetCurrentDailyRewardAmount()
        {
            int day = playerData?.dailyRewardDay ?? 0;
            return Constants.DailyRewards[day % Constants.DailyRewards.Length];
        }

        // ═══════════════════════════════════════════════════════════
        //  RESET
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Delete all save data. WARNING: No confirmation!
        /// </summary>
        public void DeleteAllData()
        {
            PlayerPrefs.DeleteKey(Constants.SaveKey);
            PlayerPrefs.Save();
            playerData = new PlayerData();

            if (enableLogging)
                Debug.Log("[SaveManager] All data deleted.");
        }

        // ═══════════════════════════════════════════════════════════
        //  AUTO-SAVE
        // ═══════════════════════════════════════════════════════════

        private float autoSaveTimer;
        private const float AUTO_SAVE_INTERVAL = 60f; // seconds

        private void Update()
        {
            if (!isDirty) return;

            autoSaveTimer += Time.deltaTime;
            if (autoSaveTimer >= AUTO_SAVE_INTERVAL)
            {
                autoSaveTimer = 0f;
                Save();
            }
        }
    }
}
