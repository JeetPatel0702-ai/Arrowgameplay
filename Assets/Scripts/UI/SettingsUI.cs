using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ArrowEscape.Core;
using ArrowEscape.Data;

namespace ArrowEscape.UI
{
    /// <summary>
    /// Settings panel: sound/music/vibration toggles with sliders,
    /// restore purchases, and data management.
    /// 
    /// SETUP: Attach to the Settings Panel.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        [Header("Toggles")]
        [SerializeField] private Toggle soundToggle;
        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle vibrationToggle;

        [Header("Sliders")]
        [SerializeField] private Slider soundVolumeSlider;
        [SerializeField] private Slider musicVolumeSlider;

        [Header("Buttons")]
        [SerializeField] private Button restorePurchasesButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button resetDataButton;

        [Header("Info")]
        [SerializeField] private TextMeshProUGUI versionText;

        private SaveManager saveManager;
        private bool isInitializing; // Prevent callbacks during init

        private void OnEnable()
        {
            saveManager = FindObjectOfType<SaveManager>();

            isInitializing = true;
            LoadSettings();
            isInitializing = false;

            // Bind listeners
            soundToggle?.onValueChanged.AddListener(OnSoundToggled);
            musicToggle?.onValueChanged.AddListener(OnMusicToggled);
            vibrationToggle?.onValueChanged.AddListener(OnVibrationToggled);
            soundVolumeSlider?.onValueChanged.AddListener(OnSoundVolumeChanged);
            musicVolumeSlider?.onValueChanged.AddListener(OnMusicVolumeChanged);
            closeButton?.onClick.AddListener(OnCloseClicked);
            restorePurchasesButton?.onClick.AddListener(OnRestorePurchases);
            resetDataButton?.onClick.AddListener(OnResetData);
        }

        private void OnDisable()
        {
            soundToggle?.onValueChanged.RemoveListener(OnSoundToggled);
            musicToggle?.onValueChanged.RemoveListener(OnMusicToggled);
            vibrationToggle?.onValueChanged.RemoveListener(OnVibrationToggled);
            soundVolumeSlider?.onValueChanged.RemoveListener(OnSoundVolumeChanged);
            musicVolumeSlider?.onValueChanged.RemoveListener(OnMusicVolumeChanged);
            closeButton?.onClick.RemoveListener(OnCloseClicked);
            restorePurchasesButton?.onClick.RemoveListener(OnRestorePurchases);
            resetDataButton?.onClick.RemoveListener(OnResetData);
        }

        /// <summary>
        /// Load current settings into UI controls.
        /// </summary>
        private void LoadSettings()
        {
            var settings = saveManager?.GetSettings() ?? new PlayerSettings();

            if (soundToggle != null) soundToggle.isOn = settings.soundEnabled;
            if (musicToggle != null) musicToggle.isOn = settings.musicEnabled;
            if (vibrationToggle != null) vibrationToggle.isOn = settings.vibrationEnabled;
            if (soundVolumeSlider != null) soundVolumeSlider.value = settings.soundVolume;
            if (musicVolumeSlider != null) musicVolumeSlider.value = settings.musicVolume;
            if (versionText != null) versionText.text = $"v{Application.version}";
        }

        // ═══════════════════════════════════════════════════════════
        //  HANDLERS
        // ═══════════════════════════════════════════════════════════

        private void OnSoundToggled(bool isOn)
        {
            if (isInitializing) return;
            saveManager?.SetSoundEnabled(isOn);
            AudioManager.Instance?.SetSoundEnabled(isOn);
        }

        private void OnMusicToggled(bool isOn)
        {
            if (isInitializing) return;
            saveManager?.SetMusicEnabled(isOn);
            AudioManager.Instance?.SetMusicEnabled(isOn);
        }

        private void OnVibrationToggled(bool isOn)
        {
            if (isInitializing) return;
            saveManager?.SetVibrationEnabled(isOn);
            if (isOn) AudioManager.Instance?.TriggerLightHaptic();
        }

        private void OnSoundVolumeChanged(float value)
        {
            if (isInitializing) return;
            saveManager?.SetSoundVolume(value);
            AudioManager.Instance?.SetSFXVolume(value);
        }

        private void OnMusicVolumeChanged(float value)
        {
            if (isInitializing) return;
            saveManager?.SetMusicVolume(value);
            AudioManager.Instance?.SetMusicVolume(value);
        }

        private void OnCloseClicked()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            UIManager.Instance?.GoBack();

            // Resume game if was playing
            if (GameManager.Instance?.CurrentState == GameState.Settings)
                GameManager.Instance?.ResumeGame();
        }

        private void OnRestorePurchases()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            // Trigger IAP restore
            Monetization.IAPManager.Instance?.RestorePurchases();
        }

        private void OnResetData()
        {
            // Should show confirmation dialog first!
            // For now, just reset
            AudioManager.Instance?.PlaySFX("button_click");
            saveManager?.DeleteAllData();
            LoadSettings();
        }
    }
}
