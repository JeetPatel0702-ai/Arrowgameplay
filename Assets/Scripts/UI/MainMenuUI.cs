using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ArrowEscape.Core;
using ArrowEscape.Data;

namespace ArrowEscape.UI
{
    /// <summary>
    /// Main menu screen: Play, Continue, Settings, Shop buttons,
    /// daily reward claim, and quick-toggle audio controls.
    /// 
    /// SETUP: Attach to the Main Menu Panel.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private TextMeshProUGUI continueButtonText;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button shopButton;

        [Header("Quick Toggles")]
        [SerializeField] private Button soundToggle;
        [SerializeField] private Button musicToggle;
        [SerializeField] private Button vibrateToggle;
        [SerializeField] private Image soundIcon;
        [SerializeField] private Image musicIcon;
        [SerializeField] private Image vibrateIcon;

        [Header("Daily Reward")]
        [SerializeField] private GameObject dailyRewardSection;
        [SerializeField] private Button claimButton;
        [SerializeField] private TextMeshProUGUI rewardAmountText;

        [Header("Display")]
        [SerializeField] private TextMeshProUGUI coinsDisplay;
        [SerializeField] private TextMeshProUGUI totalStarsDisplay;

        [Header("Toggle Colors")]
        [SerializeField] private Color toggleOnColor  = Color.white;
        [SerializeField] private Color toggleOffColor = new Color(1f, 1f, 1f, 0.3f);

        private SaveManager saveManager;

        private void OnEnable()
        {
            saveManager = FindObjectOfType<SaveManager>();

            // Bind buttons
            playButton?.onClick.AddListener(OnPlayClicked);
            continueButton?.onClick.AddListener(OnContinueClicked);
            settingsButton?.onClick.AddListener(OnSettingsClicked);
            shopButton?.onClick.AddListener(OnShopClicked);
            claimButton?.onClick.AddListener(OnClaimDailyReward);

            soundToggle?.onClick.AddListener(OnToggleSound);
            musicToggle?.onClick.AddListener(OnToggleMusic);
            vibrateToggle?.onClick.AddListener(OnToggleVibrate);

            RefreshUI();
        }

        private void OnDisable()
        {
            playButton?.onClick.RemoveListener(OnPlayClicked);
            continueButton?.onClick.RemoveListener(OnContinueClicked);
            settingsButton?.onClick.RemoveListener(OnSettingsClicked);
            shopButton?.onClick.RemoveListener(OnShopClicked);
            claimButton?.onClick.RemoveListener(OnClaimDailyReward);

            soundToggle?.onClick.RemoveListener(OnToggleSound);
            musicToggle?.onClick.RemoveListener(OnToggleMusic);
            vibrateToggle?.onClick.RemoveListener(OnToggleVibrate);
        }

        private void RefreshUI()
        {
            var playerData = GameManager.Instance?.PlayerData;
            if (playerData == null) return;

            // Continue button
            if (playerData.currentLevel > 1)
            {
                continueButton?.gameObject.SetActive(true);
                if (continueButtonText != null)
                    continueButtonText.text = $"CONTINUE (Level {playerData.currentLevel})";
            }
            else
            {
                continueButton?.gameObject.SetActive(false);
            }

            // Coins & stars
            if (coinsDisplay != null)
                coinsDisplay.text = playerData.coins.ToString();
            if (totalStarsDisplay != null)
                totalStarsDisplay.text = $"⭐ {playerData.totalStarsEarned}";

            // Daily reward
            bool rewardAvailable = saveManager?.IsDailyRewardAvailable() ?? false;
            dailyRewardSection?.SetActive(rewardAvailable);
            if (rewardAvailable && rewardAmountText != null)
            {
                int amount = saveManager.GetCurrentDailyRewardAmount();
                rewardAmountText.text = $"+{amount} coins";
            }

            // Toggle states
            var settings = playerData.settings;
            UpdateToggleVisual(soundIcon, settings.soundEnabled);
            UpdateToggleVisual(musicIcon, settings.musicEnabled);
            UpdateToggleVisual(vibrateIcon, settings.vibrationEnabled);
        }

        // ═══════════════════════════════════════════════════════════
        //  BUTTON HANDLERS
        // ═══════════════════════════════════════════════════════════

        private void OnPlayClicked()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            GameManager.Instance?.GoToLevelSelect();
        }

        private void OnContinueClicked()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            GameManager.Instance?.ContinueGame();
        }

        private void OnSettingsClicked()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            GameManager.Instance?.GoToSettings();
        }

        private void OnShopClicked()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            GameManager.Instance?.GoToShop();
        }

        private void OnClaimDailyReward()
        {
            int reward = saveManager?.ClaimDailyReward() ?? 0;
            if (reward > 0)
            {
                AudioManager.Instance?.PlaySFX("star_earn");
                // Could trigger reward popup animation here
                RefreshUI();
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  TOGGLE HANDLERS
        // ═══════════════════════════════════════════════════════════

        private void OnToggleSound()
        {
            var settings = GameManager.Instance?.PlayerData?.settings;
            if (settings == null) return;

            settings.soundEnabled = !settings.soundEnabled;
            saveManager?.SetSoundEnabled(settings.soundEnabled);
            AudioManager.Instance?.SetSoundEnabled(settings.soundEnabled);
            UpdateToggleVisual(soundIcon, settings.soundEnabled);

            if (settings.soundEnabled)
                AudioManager.Instance?.PlaySFX("button_click");
        }

        private void OnToggleMusic()
        {
            var settings = GameManager.Instance?.PlayerData?.settings;
            if (settings == null) return;

            settings.musicEnabled = !settings.musicEnabled;
            saveManager?.SetMusicEnabled(settings.musicEnabled);
            AudioManager.Instance?.SetMusicEnabled(settings.musicEnabled);
            UpdateToggleVisual(musicIcon, settings.musicEnabled);
        }

        private void OnToggleVibrate()
        {
            var settings = GameManager.Instance?.PlayerData?.settings;
            if (settings == null) return;

            settings.vibrationEnabled = !settings.vibrationEnabled;
            saveManager?.SetVibrationEnabled(settings.vibrationEnabled);
            UpdateToggleVisual(vibrateIcon, settings.vibrationEnabled);

            if (settings.vibrationEnabled)
                AudioManager.Instance?.TriggerLightHaptic();
        }

        private void UpdateToggleVisual(Image icon, bool isOn)
        {
            if (icon != null)
                icon.color = isOn ? toggleOnColor : toggleOffColor;
        }
    }
}
