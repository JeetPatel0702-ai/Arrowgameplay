using UnityEngine;
using System.Collections.Generic;
using ArrowEscape.Data;
using ArrowEscape.Utils;

namespace ArrowEscape.Gameplay
{
    /// <summary>
    /// Manages all arrow physics: raycast-based collision detection,
    /// simultaneous movement, boundary exit detection, and stop positioning.
    ///
    /// This is NOT Unity's built-in physics. It uses raycasts for precise
    /// free-form collision with constant-speed sliding (ice physics).
    ///
    /// SETUP: Singleton, attach to a persistent GameObject.
    /// </summary>
    public class PhysicsController : MonoBehaviour
    {
        public static PhysicsController Instance { get; private set; }

        [Header("Active Objects")]
        public List<Arrow> activeArrows = new List<Arrow>();
        public List<Obstacle> obstacles = new List<Obstacle>();

        [Header("Settings")]
        [SerializeField] private float stopDistance = Constants.StopDistance / 100f; // world units
        [SerializeField] private LayerMask arrowLayer;
        [SerializeField] private LayerMask obstacleLayer;
        [SerializeField] private LayerMask allBlockingLayers; // arrows + obstacles combined

        [Header("Board Boundaries (world units)")]
        [SerializeField] private float boundaryLeft   = -5.4f;  // -1080/2 / 100
        [SerializeField] private float boundaryRight   =  5.4f;
        [SerializeField] private float boundaryBottom  = -9.6f;  // -1920/2 / 100
        [SerializeField] private float boundaryTop     =  9.6f;

        // ── Move History (for undo) ──
        private List<MoveRecord> moveHistory = new List<MoveRecord>();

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
        //  REGISTRATION
        // ═══════════════════════════════════════════════════════════

        public void RegisterArrow(Arrow arrow)
        {
            if (!activeArrows.Contains(arrow))
                activeArrows.Add(arrow);
        }

        public void UnregisterArrow(Arrow arrow)
        {
            activeArrows.Remove(arrow);
        }

        public void RegisterObstacle(Obstacle obstacle)
        {
            if (!obstacles.Contains(obstacle))
                obstacles.Add(obstacle);
        }

        public void ClearAll()
        {
            activeArrows.Clear();
            obstacles.Clear();
            moveHistory.Clear();
        }

        // ═══════════════════════════════════════════════════════════
        //  BOUNDARY SETUP
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Recalculate boundaries based on current camera/canvas.
        /// Call after camera setup in LevelManager.
        /// </summary>
        public void SetBoundaries(float left, float right, float bottom, float top)
        {
            boundaryLeft   = left;
            boundaryRight  = right;
            boundaryBottom = bottom;
            boundaryTop    = top;
        }

        /// <summary>
        /// Auto-calculate boundaries from camera orthographic size.
        /// </summary>
        public void SetBoundariesFromCamera(Camera cam)
        {
            float height = cam.orthographicSize;
            float width  = height * cam.aspect;
            boundaryLeft   = -width;
            boundaryRight  =  width;
            boundaryBottom = -height;
            boundaryTop    =  height;
        }

        // ═══════════════════════════════════════════════════════════
        //  CORE PHYSICS UPDATE
        // ═══════════════════════════════════════════════════════════

        private void FixedUpdate()
        {
            // Check all moving arrows for collisions and exits
            for (int i = activeArrows.Count - 1; i >= 0; i--)
            {
                Arrow arrow = activeArrows[i];
                if (!arrow.isMoving || arrow.isExited) continue;

                // Check boundary exit
                if (IsOutOfBounds(arrow))
                {
                    arrow.ExitBoard();
                    continue;
                }

                // Check collision with obstacles and other arrows
                float distToBlock = GetDistanceToBlocker(arrow);
                if (distToBlock <= stopDistance)
                {
                    Vector2 stopPos = CalculateStopPosition(arrow, distToBlock);
                    arrow.SetStopTarget(stopPos);
                    arrow.StopMoving();

                    // Check if we hit a breakable wall
                    CheckBreakableCollision(arrow);
                }
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  ARROW SWIPED (Simultaneous Movement)
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Called by ArrowController when an arrow is successfully swiped.
        /// Handles the KEY FEATURE: simultaneous movement of arrows
        /// pointing in the same direction.
        /// </summary>
        public void OnArrowSwiped(Arrow swipedArrow)
        {
            Direction dir = swipedArrow.direction;

            // Record pre-move state for undo
            RecordMoveState();

            // Find all other arrows pointing the same direction
            List<Arrow> simultaneousArrows = GetArrowsInSameDirection(dir, swipedArrow);

            // Start them all moving
            foreach (Arrow arrow in simultaneousArrows)
            {
                if (!arrow.isMoving && !arrow.isExited && !arrow.isLocked)
                {
                    arrow.StartMoving();
                }
            }
        }

        /// <summary>
        /// Returns all arrows pointing in the given direction, excluding the source.
        /// This is the SIMULTANEOUS MOVEMENT mechanic.
        /// </summary>
        public List<Arrow> GetArrowsInSameDirection(Direction dir, Arrow exclude = null)
        {
            List<Arrow> result = new List<Arrow>();
            foreach (Arrow arrow in activeArrows)
            {
                if (arrow == exclude) continue;
                if (arrow.isExited || arrow.isLocked) continue;
                if (arrow.direction == dir)
                    result.Add(arrow);
            }
            return result;
        }

        // ═══════════════════════════════════════════════════════════
        //  COLLISION DETECTION
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Checks if an arrow can move in its direction (no immediate blocker).
        /// </summary>
        public bool CanArrowMove(Arrow arrow)
        {
            float dist = GetDistanceToBlocker(arrow);
            return dist > stopDistance;
        }

        /// <summary>
        /// Returns the distance from arrow to the nearest blocker
        /// in its movement direction. Returns float.MaxValue if clear to exit.
        /// Uses raycast for pixel-perfect collision.
        /// </summary>
        public float GetDistanceToBlocker(Arrow arrow)
        {
            Vector2 pos = arrow.transform.position;
            Vector2 dir = arrow.GetMoveDirection();
            Rect bounds = arrow.GetWorldBounds();

            // Cast a box in the movement direction
            float castWidth  = (dir.x != 0) ? bounds.height * 0.9f : bounds.width * 0.9f;
            float castLength = 50f; // max raycast distance

            Vector2 castSize = (dir.x != 0)
                ? new Vector2(0.01f, castWidth)
                : new Vector2(castWidth, 0.01f);

            // Origin at the leading edge of the arrow
            Vector2 origin = pos + dir * (
                (dir.x != 0 ? bounds.width : bounds.height) * 0.5f
            );

            RaycastHit2D hit = Physics2D.BoxCast(
                origin, castSize, 0f, dir, castLength, allBlockingLayers
            );

            if (hit.collider != null)
            {
                // Ignore self
                Arrow hitArrow = hit.collider.GetComponent<Arrow>();
                if (hitArrow == arrow) return float.MaxValue;

                return hit.distance;
            }

            return float.MaxValue;
        }

        /// <summary>
        /// Calculates the exact world position where the arrow should stop.
        /// </summary>
        private Vector2 CalculateStopPosition(Arrow arrow, float distance)
        {
            Vector2 pos = arrow.transform.position;
            Vector2 dir = arrow.GetMoveDirection();

            // Move to the blocker minus the stop gap
            float actualDist = Mathf.Max(0, distance - stopDistance);
            return pos + dir * actualDist;
        }

        // ═══════════════════════════════════════════════════════════
        //  BOUNDARY CHECK
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Checks if the arrow's center has crossed any screen boundary.
        /// Center crossing = exit condition (per spec).
        /// </summary>
        private bool IsOutOfBounds(Arrow arrow)
        {
            Vector2 pos = arrow.transform.position;
            return pos.x < boundaryLeft || pos.x > boundaryRight ||
                   pos.y < boundaryBottom || pos.y > boundaryTop;
        }

        // ═══════════════════════════════════════════════════════════
        //  BREAKABLE WALLS
        // ═══════════════════════════════════════════════════════════

        private void CheckBreakableCollision(Arrow arrow)
        {
            Vector2 pos = arrow.transform.position;
            Vector2 dir = arrow.GetMoveDirection();
            float checkDist = stopDistance * 3f;

            RaycastHit2D hit = Physics2D.Raycast(pos, dir, checkDist, obstacleLayer);
            if (hit.collider != null)
            {
                Obstacle obs = hit.collider.GetComponent<Obstacle>();
                if (obs != null && obs.type == ObstacleType.Breakable)
                {
                    obs.TakeHit();
                }
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  UNDO SYSTEM
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Stores the current positions of all arrows for undo.
        /// </summary>
        private void RecordMoveState()
        {
            MoveRecord record = new MoveRecord();
            foreach (Arrow arrow in activeArrows)
            {
                if (arrow.isExited) continue;
                record.positions.Add(new ArrowPosition
                {
                    arrowId = arrow.arrowId,
                    position = arrow.transform.position,
                    direction = arrow.direction,
                    isExited = arrow.isExited
                });
            }
            moveHistory.Add(record);
        }

        /// <summary>
        /// Undo the last move. Returns true if successful.
        /// </summary>
        public bool UndoLastMove()
        {
            if (moveHistory.Count == 0) return false;

            // Check no arrows are currently moving
            foreach (Arrow arrow in activeArrows)
                if (arrow.isMoving) return false;

            MoveRecord record = moveHistory[moveHistory.Count - 1];
            moveHistory.RemoveAt(moveHistory.Count - 1);

            foreach (ArrowPosition ap in record.positions)
            {
                Arrow arrow = activeArrows.Find(a => a.arrowId == ap.arrowId);
                if (arrow != null)
                {
                    arrow.gameObject.SetActive(true);
                    arrow.isExited = false;
                    arrow.isMoving = false;
                    arrow.transform.position = ap.position;
                    arrow.direction = ap.direction;
                    arrow.transform.rotation = Quaternion.Euler(0, 0, ap.direction.ToAngle());
                }
            }

            return true;
        }

        /// <summary>
        /// Returns the total number of moves made.
        /// </summary>
        public int GetMoveCount()
        {
            return moveHistory.Count;
        }

        public void ClearHistory()
        {
            moveHistory.Clear();
        }

        // ═══════════════════════════════════════════════════════════
        //  UNDO DATA STRUCTURES
        // ═══════════════════════════════════════════════════════════

        private class MoveRecord
        {
            public List<ArrowPosition> positions = new List<ArrowPosition>();
        }

        private class ArrowPosition
        {
            public string arrowId;
            public Vector3 position;
            public Direction direction;
            public bool isExited;
        }
    }
}
