using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using ArrowEscape.Data;
using ArrowEscape.Core;

namespace ArrowEscape.UI
{
    /// <summary>
    /// Manages UI screen transitions. Shows/hides panels based on game state.
    /// Uses a screen stack for back navigation.
    /// 
    /// SETUP: Attach to the root Canvas. Assign all panel GameObjects in Inspector.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject gameplayPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject loadingPanel;

        [Header("Transition")]
        [SerializeField] private CanvasGroup fadeOverlay;
        [SerializeField] private float fadeDuration = 0.3f;

        // ── Screen Stack ──
        private Stack<GameObject> screenStack = new Stack<GameObject>();
        private GameObject currentScreen;

        // ── All Panels (for easy iteration) ──
        private List<GameObject> allPanels;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            allPanels = new List<GameObject>
            {
                mainMenuPanel, gameplayPanel, pausePanel,
                levelSelectPanel, settingsPanel, levelCompletePanel,
                shopPanel, loadingPanel
            };
        }

        private void Start()
        {
            // Subscribe to game state changes
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += OnGameStateChanged;

            // Hide all initially
            HideAllPanels();
            ShowPanel(mainMenuPanel);
        }

        // ═══════════════════════════════════════════════════════════
        //  STATE → SCREEN MAPPING
        // ═══════════════════════════════════════════════════════════

        private void OnGameStateChanged(GameState oldState, GameState newState)
        {
            switch (newState)
            {
                case GameState.MainMenu:
                    TransitionTo(mainMenuPanel);
                    break;
                case GameState.LevelSelect:
                    TransitionTo(levelSelectPanel);
                    break;
                case GameState.Playing:
                    TransitionTo(gameplayPanel);
                    break;
                case GameState.Paused:
                    ShowOverlay(pausePanel);
                    break;
                case GameState.LevelComplete:
                    ShowOverlay(levelCompletePanel);
                    break;
                case GameState.Settings:
                    ShowOverlay(settingsPanel);
                    break;
                case GameState.Shop:
                    ShowOverlay(shopPanel);
                    break;
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  PANEL MANAGEMENT
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Full transition: hides current screen, shows new one with fade.
        /// </summary>
        public void TransitionTo(GameObject panel)
        {
            if (panel == null) return;
            StartCoroutine(FadeTransition(panel));
        }

        private IEnumerator FadeTransition(GameObject panel)
        {
            // Fade out
            if (fadeOverlay != null)
            {
                yield return FadeCanvas(fadeOverlay, 0f, 1f, fadeDuration);
            }

            HideAllPanels();
            screenStack.Clear();
            ShowPanel(panel);
            currentScreen = panel;

            // Fade in
            if (fadeOverlay != null)
            {
                yield return FadeCanvas(fadeOverlay, 1f, 0f, fadeDuration);
            }
        }

        /// <summary>
        /// Show a panel as overlay (doesn't hide background).
        /// Pushes to stack for back navigation.
        /// </summary>
        public void ShowOverlay(GameObject panel)
        {
            if (panel == null) return;

            if (currentScreen != null)
                screenStack.Push(currentScreen);

            panel.SetActive(true);
            currentScreen = panel;

            // Animate in
            StartCoroutine(AnimatePanel(panel, true));
        }

        /// <summary>
        /// Go back to the previous screen.
        /// </summary>
        public void GoBack()
        {
            if (screenStack.Count > 0)
            {
                if (currentScreen != null)
                {
                    StartCoroutine(AnimatePanel(currentScreen, false));
                }

                currentScreen = screenStack.Pop();
                currentScreen.SetActive(true);
            }
            else
            {
                // Default: go to main menu
                GameManager.Instance?.GoToMainMenu();
            }
        }

        /// <summary>
        /// Close overlay and resume game (for pause menu).
        /// </summary>
        public void CloseOverlay()
        {
            if (currentScreen != null && currentScreen != gameplayPanel)
            {
                StartCoroutine(AnimatePanel(currentScreen, false));
                currentScreen = gameplayPanel;
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════

        private void ShowPanel(GameObject panel)
        {
            if (panel != null)
            {
                panel.SetActive(true);
                currentScreen = panel;
            }
        }

        private void HideAllPanels()
        {
            foreach (var panel in allPanels)
            {
                if (panel != null)
                    panel.SetActive(false);
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  ANIMATIONS
        // ═══════════════════════════════════════════════════════════

        private IEnumerator AnimatePanel(GameObject panel, bool show)
        {
            CanvasGroup cg = panel.GetComponent<CanvasGroup>();
            if (cg == null) cg = panel.AddComponent<CanvasGroup>();

            float startAlpha = show ? 0f : 1f;
            float endAlpha = show ? 1f : 0f;
            float startScale = show ? 0.9f : 1f;
            float endScale = show ? 1f : 0.9f;

            RectTransform rt = panel.GetComponent<RectTransform>();
            float t = 0f;
            float duration = 0.25f;

            cg.alpha = startAlpha;
            if (rt != null) rt.localScale = Vector3.one * startScale;

            while (t < duration)
            {
                t += Time.unscaledDeltaTime; // Use unscaled for paused state
                float progress = t / duration;
                float eased = 1f - (1f - progress) * (1f - progress); // EaseOut

                cg.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);
                if (rt != null)
                    rt.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, eased);

                yield return null;
            }

            cg.alpha = endAlpha;
            if (rt != null) rt.localScale = Vector3.one * endScale;

            if (!show)
                panel.SetActive(false);
        }

        private IEnumerator FadeCanvas(CanvasGroup cg, float from, float to, float duration)
        {
            cg.gameObject.SetActive(true);
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            cg.alpha = to;
            if (to == 0f) cg.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= OnGameStateChanged;
        }
    }
}
