using UnityEngine;
using System.Collections.Generic;
using ArrowEscape.Data;

namespace ArrowEscape.Gameplay
{
    /// <summary>
    /// Checks win/lose conditions and calculates star ratings.
    /// 
    /// Win: All non-locked arrows have exited the board.
    /// Stars:
    ///   3★ = par moves or fewer AND par time or less
    ///   2★ = up to 1.5x par moves OR up to 2x par time
    ///   1★ = completed (any moves/time)
    /// </summary>
    public class LevelValidator : MonoBehaviour
    {
        [Header("Level Info")]
        [SerializeField] private int parMoves;
        [SerializeField] private float parTime;

        [Header("Current Stats")]
        public int currentMoves;
        public float currentTime;
        public bool isLevelActive;

        private List<Arrow> trackedArrows = new List<Arrow>();
        private int totalArrowsToExit;
        private int exitedArrows;

        // ── Events ──
        public System.Action<int> OnLevelComplete;  // passes star count
        public System.Action OnLevelFail;
        public System.Action<int> OnArrowExited;    // passes remaining count

        /// <summary>
        /// Initialize for a new level.
        /// </summary>
        public void Initialize(LevelData levelData, List<Arrow> arrows)
        {
            parMoves = levelData.par_moves;
            parTime  = levelData.par_time;

            currentMoves = 0;
            currentTime  = 0f;
            exitedArrows = 0;
            isLevelActive = true;

            trackedArrows.Clear();
            totalArrowsToExit = 0;

            foreach (Arrow arrow in arrows)
            {
                if (arrow.type != ArrowType.Locked)
                {
                    trackedArrows.Add(arrow);
                    totalArrowsToExit++;

                    // Subscribe to exit events
                    arrow.OnExited += OnArrowExitedHandler;
                    arrow.OnStartedMoving += OnArrowStartedMoving;
                }
            }
        }

        private void Update()
        {
            if (isLevelActive)
            {
                currentTime += Time.deltaTime;
            }
        }

        /// <summary>
        /// Called when any tracked arrow exits the board.
        /// </summary>
        private void OnArrowExitedHandler(Arrow arrow)
        {
            exitedArrows++;
            OnArrowExited?.Invoke(totalArrowsToExit - exitedArrows);

            // Check win
            if (exitedArrows >= totalArrowsToExit)
            {
                isLevelActive = false;
                int stars = CalculateStars();
                OnLevelComplete?.Invoke(stars);
            }
        }

        /// <summary>
        /// Track moves (each swipe that starts movement = 1 move).
        /// </summary>
        private void OnArrowStartedMoving(Arrow arrow)
        {
            // Only count player-initiated moves (not simultaneous)
            // The ArrowController calls PhysicsController which triggers simultaneous,
            // but each "swipe" is one move for scoring purposes.
            // We count via PhysicsController.GetMoveCount() instead.
        }

        /// <summary>
        /// Update the move count from PhysicsController.
        /// Call this from GameManager when needed.
        /// </summary>
        public void UpdateMoveCount(int moves)
        {
            currentMoves = moves;
        }

        /// <summary>
        /// Calculate stars based on performance.
        /// </summary>
        public int CalculateStars()
        {
            // Get actual move count from physics controller
            if (PhysicsController.Instance != null)
                currentMoves = PhysicsController.Instance.GetMoveCount();

            bool perfectMoves = currentMoves <= parMoves * Constants.Star3MoveMultiplier;
            bool perfectTime  = currentTime <= parTime * Constants.Star3TimeMultiplier;
            bool goodMoves    = currentMoves <= parMoves * Constants.Star2MoveMultiplier;
            bool goodTime     = currentTime <= parTime * Constants.Star2TimeMultiplier;

            if (perfectMoves && perfectTime) return 3;
            if (goodMoves || goodTime) return 2;
            return 1;
        }

        /// <summary>
        /// Returns coin reward for the given star count.
        /// </summary>
        public static int GetCoinReward(int stars)
        {
            return stars switch
            {
                3 => Constants.CoinsFor3Stars,
                2 => Constants.CoinsFor2Stars,
                1 => Constants.CoinsFor1Star,
                _ => 0
            };
        }

        /// <summary>
        /// Returns the number of arrows still on the board.
        /// </summary>
        public int GetRemainingArrows()
        {
            return totalArrowsToExit - exitedArrows;
        }

        /// <summary>
        /// Cleanup event subscriptions.
        /// </summary>
        public void Cleanup()
        {
            isLevelActive = false;
            foreach (Arrow arrow in trackedArrows)
            {
                if (arrow != null)
                {
                    arrow.OnExited -= OnArrowExitedHandler;
                    arrow.OnStartedMoving -= OnArrowStartedMoving;
                }
            }
            trackedArrows.Clear();
        }

        private void OnDestroy()
        {
            Cleanup();
        }
    }
}
