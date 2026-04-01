using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ArrowEscape.Core;
using ArrowEscape.Gameplay;
using ArrowEscape.Data;

namespace ArrowEscape.UI
{
    /// <summary>
    /// Gameplay HUD: level number, move counter, timer, star display,
    /// and control buttons (undo, hint, restart).
    /// 
    /// SETUP: Attach to the Gameplay Panel. Assign all UI references.
    /// </summary>
    public class GameplayUI : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private Button backButton;
        [SerializeField] private Button hintButton;
        [SerializeField] private Button restartButton;

        [Header("Stats Bar")]
        [SerializeField] private Image[] starImages;       // 3 star images
        [SerializeField] private TextMeshProUGUI movesText;
        [SerializeField] private TextMeshProUGUI timerText;
        [SerializeField] private TextMeshProUGUI coinsText;

        [Header("Control Buttons")]
        [SerializeField] private Button undoButton;
        [SerializeField] private Button hintButton2;       // Bottom bar hint
        [SerializeField] private Button restartButton2;    // Bottom bar restart

        [Header("Star Settings")]
        [SerializeField] private Color starActiveColor   = new Color(1f, 0.84f, 0f);   // Gold
        [SerializeField] private Color starInactiveColor = new Color(0.3f, 0.3f, 0.3f);

        // ── References ──
        private LevelManager levelManager;
        private int parMoves;

        private void OnEnable()
        {
            // Bind buttons
            backButton?.onClick.AddListener(OnBackClicked);
            hintButton?.onClick.AddListener(OnHintClicked);
            restartButton?.onClick.AddListener(OnRestartClicked);
            undoButton?.onClick.AddListener(OnUndoClicked);
            hintButton2?.onClick.AddListener(OnHintClicked);
            restartButton2?.onClick.AddListener(OnRestartClicked);

            // Find LevelManager
            levelManager = FindObjectOfType<LevelManager>();
        }

        private void OnDisable()
        {
            backButton?.onClick.RemoveListener(OnBackClicked);
            hintButton?.onClick.RemoveListener(OnHintClicked);
            restartButton?.onClick.RemoveListener(OnRestartClicked);
            undoButton?.onClick.RemoveListener(OnUndoClicked);
            hintButton2?.onClick.RemoveListener(OnHintClicked);
            restartButton2?.onClick.RemoveListener(OnRestartClicked);
        }

        /// <summary>
        /// Initialize HUD for a level.
        /// </summary>
        public void SetupLevel(int levelId, int parMoves)
        {
            this.parMoves = parMoves;

            if (levelText != null)
                levelText.text = $"LEVEL {levelId}";

            UpdateMoves(0);
            UpdateTimer(0f);
            UpdateStars(0);
            UpdateCoins(GameManager.Instance?.PlayerData?.coins ?? 0);
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameState.Playing) return;

            // Update timer
            if (levelManager != null)
            {
                UpdateTimer(levelManager.GetCurrentTime());
                UpdateMoves(levelManager.GetCurrentMoves());
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  UI UPDATES
        // ═══════════════════════════════════════════════════════════

        public void UpdateMoves(int currentMoves)
        {
            if (movesText != null)
                movesText.text = $"MOVES: {currentMoves}/{parMoves}";
        }

        public void UpdateTimer(float seconds)
        {
            if (timerText != null)
            {
                int mins = (int)(seconds / 60f);
                int secs = (int)(seconds % 60f);
                timerText.text = $"⏱️ {mins:D2}:{secs:D2}";
            }
        }

        public void UpdateStars(int starCount)
        {
            if (starImages == null) return;

            for (int i = 0; i < starImages.Length; i++)
            {
                if (starImages[i] != null)
                    starImages[i].color = i < starCount ? starActiveColor : starInactiveColor;
            }
        }

        public void UpdateCoins(int coins)
        {
            if (coinsText != null)
                coinsText.text = coins.ToString();
        }

        // ═══════════════════════════════════════════════════════════
        //  BUTTON HANDLERS
        // ═══════════════════════════════════════════════════════════

        private void OnBackClicked()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            GameManager.Instance?.PauseGame();
        }

        private void OnHintClicked()
        {
            AudioManager.Instance?.PlaySFX("hint_use");
            levelManager?.ShowHint();
        }

        private void OnRestartClicked()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            GameManager.Instance?.RestartLevel();
        }

        private void OnUndoClicked()
        {
            if (GameManager.Instance?.UseUndo() == true)
            {
                AudioManager.Instance?.PlaySFX("button_click");
                levelManager?.UndoLastMove();
            }
            else
            {
                AudioManager.Instance?.PlaySFX("error_buzz");
            }
        }
    }
}
