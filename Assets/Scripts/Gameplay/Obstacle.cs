using UnityEngine;
using ArrowEscape.Data;

namespace ArrowEscape.Gameplay
{
    /// <summary>
    /// Obstacle behavior: static walls, breakable walls, and moving walls.
    /// 
    /// SETUP: Attach to a GameObject with:
    /// - SpriteRenderer (wall sprite)
    /// - BoxCollider2D (for collision)
    /// - Set layer to "Obstacle" (layer 7)
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Obstacle : MonoBehaviour
    {
        [Header("Properties")]
        public string obstacleId;
        public ObstacleType type = ObstacleType.Static;

        [Header("Breakable Settings")]
        [SerializeField] private int maxHealth = 2;
        private int currentHealth;

        [Header("Moving Settings")]
        [SerializeField] private Vector2 startPosition;
        [SerializeField] private Vector2 endPosition;
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float pauseDuration = 1f;
        private bool movingToEnd = true;
        private float pauseTimer;

        [Header("Visual")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Sprite[] crackSprites; // 0 = full health, 1 = cracked
        [SerializeField] private ParticleSystem breakParticles;

        private BoxCollider2D boxCollider;

        private void Awake()
        {
            spriteRenderer = spriteRenderer ?? GetComponent<SpriteRenderer>();
            boxCollider    = GetComponent<BoxCollider2D>();
        }

        /// <summary>
        /// Initialize from level data.
        /// </summary>
        public void Initialize(ObstacleData data)
        {
            obstacleId = data.id;
            type       = data.GetObstacleType();

            // Position & size
            transform.position = data.GetWorldPosition();
            Vector2 worldSize  = data.GetWorldSize();
            transform.localScale = new Vector3(worldSize.x, worldSize.y, 1f);

            // Rotation
            if (data.rotation != 0)
                transform.rotation = Quaternion.Euler(0, 0, data.rotation);

            // Color
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Constants.ObstacleColor;
            }

            // Type-specific setup
            switch (type)
            {
                case ObstacleType.Breakable:
                    maxHealth = data.health > 0 ? data.health : 2;
                    currentHealth = maxHealth;
                    UpdateCrackVisual();
                    break;

                case ObstacleType.Moving:
                    if (data.moving_data != null)
                    {
                        startPosition = data.GetWorldPosition();
                        // Convert end position
                        float endX = (data.moving_data.end_pos.x - Constants.CanvasWidth / 2f) / 100f;
                        float endY = (data.moving_data.end_pos.y - Constants.CanvasHeight / 2f) / 100f;
                        endPosition = new Vector2(endX, endY);
                        moveSpeed = data.moving_data.speed / 100f;
                        pauseDuration = data.moving_data.pause_duration;
                    }
                    break;
            }

            // Register with physics
            PhysicsController.Instance?.RegisterObstacle(this);
        }

        private void Update()
        {
            if (type == ObstacleType.Moving)
            {
                UpdateMovingWall();
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  BREAKABLE WALL
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Apply a hit to this breakable wall. Destroys if health reaches 0.
        /// </summary>
        public void TakeHit()
        {
            if (type != ObstacleType.Breakable) return;

            currentHealth--;

            if (currentHealth <= 0)
            {
                BreakWall();
            }
            else
            {
                UpdateCrackVisual();
                // Shake effect
                StartCoroutine(ShakeEffect());
            }
        }

        private void BreakWall()
        {
            if (breakParticles != null)
            {
                breakParticles.transform.SetParent(null);
                breakParticles.Play();
                Destroy(breakParticles.gameObject, 2f);
            }

            // Unregister and destroy
            PhysicsController.Instance?.obstacles.Remove(this);
            Destroy(gameObject);
        }

        private void UpdateCrackVisual()
        {
            if (crackSprites == null || crackSprites.Length == 0) return;

            int index = Mathf.Clamp(maxHealth - currentHealth, 0, crackSprites.Length - 1);
            if (spriteRenderer != null)
                spriteRenderer.sprite = crackSprites[index];
        }

        private System.Collections.IEnumerator ShakeEffect()
        {
            Vector3 originalPos = transform.position;
            float duration = 0.2f;
            float amplitude = 0.05f;
            float t = 0;

            while (t < duration)
            {
                t += Time.deltaTime;
                float shake = Mathf.Sin(t * Mathf.PI * 8) * amplitude * (1f - t / duration);
                transform.position = originalPos + new Vector3(shake, 0, 0);
                yield return null;
            }

            transform.position = originalPos;
        }

        // ═══════════════════════════════════════════════════════════
        //  MOVING WALL
        // ═══════════════════════════════════════════════════════════

        private void UpdateMovingWall()
        {
            if (pauseTimer > 0)
            {
                pauseTimer -= Time.deltaTime;
                return;
            }

            Vector2 target = movingToEnd ? endPosition : startPosition;
            Vector2 current = transform.position;

            Vector2 newPos = Vector2.MoveTowards(current, target, moveSpeed * Time.deltaTime);
            transform.position = new Vector3(newPos.x, newPos.y, 0);

            if (Vector2.Distance(newPos, target) < 0.01f)
            {
                movingToEnd = !movingToEnd;
                pauseTimer = pauseDuration;
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════

        public Rect GetWorldBounds()
        {
            if (boxCollider != null)
            {
                Bounds b = boxCollider.bounds;
                return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            }
            return new Rect(transform.position.x - 0.5f, transform.position.y - 0.5f, 1f, 1f);
        }
    }
}
