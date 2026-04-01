using UnityEngine;
using ArrowEscape.Data;
using ArrowEscape.Utils;

namespace ArrowEscape.Gameplay
{
    /// <summary>
    /// Handles touch/mouse input for arrow selection and swiping.
    /// Attached to a persistent GameObject in the gameplay scene.
    ///
    /// Detects:
    /// - Tap on arrow → Select
    /// - Swipe on arrow → Attempt move in swipe direction
    /// - Tap on empty space → Deselect
    /// </summary>
    public class ArrowController : MonoBehaviour
    {
        [Header("Input Settings")]
        [SerializeField] private float minSwipeDistance = Constants.MinSwipeDistance;
        [SerializeField] private float maxTapTime       = Constants.MaxTapTime;

        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private LayerMask arrowLayerMask;

        // ── Touch State ──
        private Vector2 touchStartWorldPos;
        private Vector2 touchStartScreenPos;
        private float touchStartTime;
        private bool isTouching;
        private Arrow selectedArrow;
        private Arrow touchedArrow; // arrow under finger at touch start

        // ── Enabled State ──
        private bool inputEnabled = true;

        private void Start()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;
        }

        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
            if (!enabled && selectedArrow != null)
            {
                selectedArrow.Deselect();
                selectedArrow = null;
            }
        }

        private void Update()
        {
            if (!inputEnabled) return;

            // Support both touch and mouse
#if UNITY_EDITOR || UNITY_STANDALONE
            HandleMouse();
#else
            HandleTouch();
#endif
        }

        // ═══════════════════════════════════════════════════════════
        //  TOUCH INPUT
        // ═══════════════════════════════════════════════════════════

        private void HandleTouch()
        {
            if (Input.touchCount == 0) return;

            Touch touch = Input.GetTouch(0);
            Vector2 worldPos = mainCamera.ScreenToWorldPoint(touch.position);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    OnInputDown(worldPos, touch.position);
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    // Could add drag preview here
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    OnInputUp(worldPos);
                    break;
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  MOUSE INPUT (Editor / Standalone)
        // ═══════════════════════════════════════════════════════════

        private void HandleMouse()
        {
            Vector2 worldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);

            if (Input.GetMouseButtonDown(0))
            {
                OnInputDown(worldPos, Input.mousePosition);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                OnInputUp(worldPos);
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  UNIFIED INPUT HANDLING
        // ═══════════════════════════════════════════════════════════

        private void OnInputDown(Vector2 worldPos, Vector2 screenPos)
        {
            isTouching = true;
            touchStartWorldPos = worldPos;
            touchStartScreenPos = screenPos;
            touchStartTime = Time.time;

            // Raycast to find arrow under touch
            touchedArrow = GetArrowAtPosition(worldPos);
        }

        private void OnInputUp(Vector2 worldPos)
        {
            if (!isTouching) return;
            isTouching = false;

            float elapsed = Time.time - touchStartTime;
            Vector2 swipeWorld = worldPos - touchStartWorldPos;
            float swipeDistScreen = ((Vector2)mainCamera.WorldToScreenPoint(worldPos) -
                                      touchStartScreenPos).magnitude;

            if (swipeDistScreen >= minSwipeDistance && elapsed > maxTapTime * 0.5f)
            {
                // ── SWIPE ──
                HandleSwipe(swipeWorld);
            }
            else if (elapsed <= maxTapTime)
            {
                // ── TAP ──
                HandleTap(touchedArrow);
            }

            touchedArrow = null;
        }

        /// <summary>
        /// Process a swipe gesture.
        /// </summary>
        private void HandleSwipe(Vector2 swipeVector)
        {
            Direction swipeDir = swipeVector.ToDirection();

            // If we started on an arrow, try to move it
            if (touchedArrow != null && !touchedArrow.isExited && !touchedArrow.isMoving)
            {
                AttemptMove(touchedArrow, swipeDir);
                return;
            }

            // If we have a selected arrow, try to move it
            if (selectedArrow != null && !selectedArrow.isExited && !selectedArrow.isMoving)
            {
                AttemptMove(selectedArrow, swipeDir);
            }
        }

        /// <summary>
        /// Process a tap gesture.
        /// </summary>
        private void HandleTap(Arrow tappedArrow)
        {
            if (tappedArrow != null)
            {
                // Select/deselect
                if (selectedArrow == tappedArrow)
                {
                    selectedArrow.Deselect();
                    selectedArrow = null;
                }
                else
                {
                    if (selectedArrow != null)
                        selectedArrow.Deselect();

                    selectedArrow = tappedArrow;
                    selectedArrow.Select();
                }
            }
            else
            {
                // Tapped empty space → deselect
                if (selectedArrow != null)
                {
                    selectedArrow.Deselect();
                    selectedArrow = null;
                }
            }
        }

        /// <summary>
        /// Attempt to move an arrow in the given direction.
        /// If successful, also triggers simultaneous movement of
        /// other arrows pointing the same direction.
        /// </summary>
        private void AttemptMove(Arrow arrow, Direction swipeDir)
        {
            if (arrow.OnSwipe(swipeDir))
            {
                // Successfully started moving — deselect
                if (selectedArrow != null)
                {
                    selectedArrow.Deselect();
                    selectedArrow = null;
                }

                // PhysicsController handles the actual movement +
                // simultaneous arrow checks
                PhysicsController.Instance?.OnArrowSwiped(arrow);
            }
            // If OnSwipe returns false, Arrow.cs already plays shake animation
        }

        // ═══════════════════════════════════════════════════════════
        //  RAYCAST
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Returns the Arrow component at the given world position, or null.
        /// </summary>
        private Arrow GetArrowAtPosition(Vector2 worldPos)
        {
            RaycastHit2D hit = Physics2D.Raycast(worldPos, Vector2.zero, 0f, arrowLayerMask);
            if (hit.collider != null)
            {
                return hit.collider.GetComponent<Arrow>();
            }
            return null;
        }
    }
}
