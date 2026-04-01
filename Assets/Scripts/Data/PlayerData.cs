using System;
using System.Collections.Generic;

namespace ArrowEscape.Data
{
    /// <summary>
    /// Persistent player data saved via JSON serialization to PlayerPrefs.
    /// </summary>
    [Serializable]
    public class PlayerData
    {
        // ── Progression ──
        public int currentLevel          = 1;
        public int highestUnlockedLevel  = 1;
        public int totalLevelsCompleted  = 0;

        // ── Economy ──
        public int coins                 = 0;
        public int totalCoinsEarned      = 0;
        public int hints                 = 5;    // start with 5 free hints

        // ── Per-Level Stats ──
        public List<LevelProgress> levelProgress = new List<LevelProgress>();

        // ── Purchases ──
        public bool adsRemoved           = false;
        public bool premiumPass          = false;
        public bool unlimitedHints       = false;

        // ── Daily Rewards ──
        public int dailyRewardDay        = 0;     // 0-6 cycle
        public string lastDailyClaimDate = "";     // yyyy-MM-dd

        // ── Statistics ──
        public int totalMoves            = 0;
        public float totalPlayTime       = 0f;    // seconds
        public int totalHintsUsed        = 0;
        public int totalAdsWatched       = 0;
        public int totalStarsEarned      = 0;

        // ── Settings (stored alongside for simplicity) ──
        public PlayerSettings settings   = new PlayerSettings();

        /// <summary>
        /// Get progress for a specific level, or null if not yet attempted.
        /// </summary>
        public LevelProgress GetLevelProgress(int levelId)
        {
            return levelProgress.Find(lp => lp.levelId == levelId);
        }

        /// <summary>
        /// Set or update progress for a level.
        /// Only updates if the new result is better (more stars, fewer moves).
        /// </summary>
        public void SetLevelProgress(int levelId, int stars, int moves, float time)
        {
            var existing = GetLevelProgress(levelId);
            if (existing != null)
            {
                // Keep best results
                if (stars > existing.stars) existing.stars = stars;
                if (moves < existing.bestMoves || existing.bestMoves == 0) existing.bestMoves = moves;
                if (time < existing.bestTime || existing.bestTime == 0f) existing.bestTime = time;
                existing.completionCount++;
            }
            else
            {
                levelProgress.Add(new LevelProgress
                {
                    levelId         = levelId,
                    stars           = stars,
                    bestMoves       = moves,
                    bestTime        = time,
                    completionCount = 1,
                    isCompleted     = true
                });
            }

            totalStarsEarned = 0;
            foreach (var lp in levelProgress)
                totalStarsEarned += lp.stars;
        }

        /// <summary>
        /// Add coins with reason tracking.
        /// </summary>
        public void AddCoins(int amount)
        {
            coins += amount;
            if (amount > 0) totalCoinsEarned += amount;
        }

        /// <summary>
        /// Spend coins. Returns false if insufficient funds.
        /// </summary>
        public bool SpendCoins(int amount)
        {
            if (coins < amount) return false;
            coins -= amount;
            return true;
        }

        /// <summary>
        /// Use a hint. Returns false if no hints available.
        /// </summary>
        public bool UseHint()
        {
            if (unlimitedHints || premiumPass) return true;
            if (hints <= 0) return false;
            hints--;
            totalHintsUsed++;
            return true;
        }
    }

    /// <summary>
    /// Per-level completion data.
    /// </summary>
    [Serializable]
    public class LevelProgress
    {
        public int levelId;
        public bool isCompleted;
        public int stars;            // 0-3
        public int bestMoves;
        public float bestTime;       // seconds
        public int completionCount;
    }

    /// <summary>
    /// Player settings (sound, music, vibration, etc.).
    /// </summary>
    [Serializable]
    public class PlayerSettings
    {
        public bool soundEnabled    = true;
        public bool musicEnabled    = true;
        public bool vibrationEnabled = true;
        public float soundVolume    = 1.0f;
        public float musicVolume    = 0.7f;
    }
}
