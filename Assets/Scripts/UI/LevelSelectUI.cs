using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ArrowEscape.Core;
using ArrowEscape.Data;

namespace ArrowEscape.UI
{
    /// <summary>
    /// Scrollable level selection grid with locked/unlocked states
    /// and star ratings for each completed level.
    /// 
    /// SETUP: Attach to the Level Select Panel.
    /// Requires a ScrollRect with a GridLayoutGroup content area
    /// and a LevelButton prefab.
    /// </summary>
    public class LevelSelectUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Transform contentParent;
        [SerializeField] private GameObject levelButtonPrefab;
        [SerializeField] private Button backButton;

        [Header("Settings")]
        [SerializeField] private int totalLevels = 1000;
        [SerializeField] private int levelsPerPage = 30;

        [Header("Colors")]
        [SerializeField] private Color unlockedColor  = new Color(0.27f, 0.54f, 1f);    // Blue
        [SerializeField] private Color lockedColor    = new Color(0.23f, 0.23f, 0.36f);  // Gray
        [SerializeField] private Color completedColor = new Color(0.41f, 0.94f, 0.68f);  // Green
        [SerializeField] private Color starActiveColor = new Color(1f, 0.84f, 0f);

        private int currentPage;
        private int totalPages;
        private bool isInitialized;

        private void OnEnable()
        {
            backButton?.onClick.AddListener(OnBackClicked);

            if (!isInitialized)
                Initialize();
            else
                RefreshButtons();
        }

        private void OnDisable()
        {
            backButton?.onClick.RemoveListener(OnBackClicked);
        }

        /// <summary>
        /// Build the level grid.
        /// </summary>
        private void Initialize()
        {
            isInitialized = true;
            totalPages = Mathf.CeilToInt((float)totalLevels / levelsPerPage);
            currentPage = 0;

            // Calculate which page to show based on player progress
            var playerData = GameManager.Instance?.PlayerData;
            if (playerData != null)
            {
                currentPage = (playerData.currentLevel - 1) / levelsPerPage;
            }

            PopulateGrid();
        }

        /// <summary>
        /// Create level buttons for the visible range.
        /// </summary>
        private void PopulateGrid()
        {
            // Clear existing
            foreach (Transform child in contentParent)
            {
                Destroy(child.gameObject);
            }

            var playerData = GameManager.Instance?.PlayerData;
            int highestUnlocked = playerData?.highestUnlockedLevel ?? 1;

            for (int i = 0; i < totalLevels; i++)
            {
                int levelId = i + 1;
                GameObject btnGO = Instantiate(levelButtonPrefab, contentParent);
                btnGO.name = $"Level_{levelId}";

                // Setup visuals
                SetupLevelButton(btnGO, levelId, highestUnlocked, playerData);
            }
        }

        private void SetupLevelButton(GameObject btnGO, int levelId, int highestUnlocked, PlayerData playerData)
        {
            Button btn = btnGO.GetComponent<Button>();
            TextMeshProUGUI label = btnGO.GetComponentInChildren<TextMeshProUGUI>();
            Image bg = btnGO.GetComponent<Image>();

            bool isUnlocked = levelId <= highestUnlocked;
            LevelProgress progress = playerData?.GetLevelProgress(levelId);
            bool isCompleted = progress != null && progress.isCompleted;

            // Label
            if (label != null)
            {
                label.text = isUnlocked ? levelId.ToString() : "🔒";
                label.fontSize = isUnlocked ? 20 : 16;
            }

            // Color
            if (bg != null)
            {
                if (isCompleted)
                    bg.color = completedColor;
                else if (isUnlocked)
                    bg.color = unlockedColor;
                else
                    bg.color = lockedColor;
            }

            // Stars (find star images in button hierarchy)
            Image[] stars = btnGO.GetComponentsInChildren<Image>();
            int starCount = progress?.stars ?? 0;
            // Stars would be child objects named Star_1, Star_2, Star_3
            for (int s = 0; s < stars.Length; s++)
            {
                if (stars[s].name.StartsWith("Star_"))
                {
                    int starIndex;
                    if (int.TryParse(stars[s].name.Replace("Star_", ""), out starIndex))
                    {
                        stars[s].color = starIndex <= starCount
                            ? starActiveColor
                            : starActiveColor * 0.3f;
                    }
                }
            }

            // Click handler
            if (btn != null)
            {
                btn.interactable = isUnlocked;
                int capturedId = levelId; // Capture for closure
                btn.onClick.AddListener(() => OnLevelClicked(capturedId));
            }
        }

        /// <summary>
        /// Refresh button states without rebuilding.
        /// </summary>
        private void RefreshButtons()
        {
            // Re-populate to reflect new progress
            PopulateGrid();
        }

        // ═══════════════════════════════════════════════════════════
        //  HANDLERS
        // ═══════════════════════════════════════════════════════════

        private void OnLevelClicked(int levelId)
        {
            AudioManager.Instance?.PlaySFX("button_click");
            GameManager.Instance?.StartLevel(levelId);
        }

        private void OnBackClicked()
        {
            AudioManager.Instance?.PlaySFX("button_click");
            GameManager.Instance?.GoToMainMenu();
        }

        /// <summary>
        /// Scroll to a specific level button.
        /// </summary>
        public void ScrollToLevel(int levelId)
        {
            if (scrollRect == null || contentParent == null) return;

            float normalizedPos = (float)(levelId - 1) / totalLevels;
            scrollRect.verticalNormalizedPosition = 1f - normalizedPos;
        }
    }
}
