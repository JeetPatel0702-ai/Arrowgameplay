using System;
using UnityEngine;
using System.Collections;
using ArrowEscape.Data;
using ArrowEscape.Utils;

namespace ArrowEscape.Gameplay
{
    /// <summary>
    /// Core arrow game object. Handles movement, collision response,
    /// selection visuals, and exit animations.
    /// 
    /// SETUP: Attach to a GameObject with:
    /// - SpriteRenderer (arrow sprite)
    /// - BoxCollider2D (for selection raycast)
    /// - Child "GlowEffect" with SpriteRenderer (selection glow)
    /// - Child "DustParticles" with ParticleSystem
    /// - Child "ExitParticles" with ParticleSystem
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Arrow : MonoBehaviour
    {
        // ═══════════════════════════════════════════════════════════
        //  PROPERTIES
        // ═══════════════════════════════════════════════════════════

        [Header("Arrow Properties")]
        public string arrowId;
        public ArrowType type       = ArrowType.Basic;
        public ArrowColorType color = ArrowColorType.Red;
        public Direction direction  = Direction.Right;

        [Header("State")]
        public bool isMoving;
        public bool isExited;
        public bool isSelected;
        public bool isLocked;       // Locked arrows can't move (act as obstacles)

        [Header("Movement")]
        [SerializeField] private float moveSpeed = Constants.ArrowMoveSpeed;
        private Vector2 currentVelocity;
        private Vector2 targetStopPosition;
        private bool hasTarget;

        [Header("Visual References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private SpriteRenderer glowRenderer;
        [SerializeField] private GameObject glowEffect;
        [SerializeField] private ParticleSystem dustParticles;
        [SerializeField] private ParticleSystem exitParticles;
        [SerializeField] private BoxCollider2D boxCollider;

        // ── Animation State ──
        private Vector3 originalScale;
        private Coroutine currentAnimation;

        // ── Events ──
        public event Action<Arrow> OnExited;
        public event Action<Arrow> OnStopped;
        public event Action<Arrow> OnStartedMoving;

        // ═══════════════════════════════════════════════════════════
        //  INITIALIZATION
        // ═══════════════════════════════════════════════════════════

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (boxCollider == null) boxCollider = GetComponent<BoxCollider2D>();
            originalScale = transform.localScale;
        }

        /// <summary>
        /// Initialize this arrow from level data.
        /// </summary>
        public void Initialize(ArrowData data)
        {
            arrowId   = data.id;
            type      = data.GetArrowType();
            color     = data.GetColorType();
            direction = data.GetDirection();
            isLocked  = (type == ArrowType.Locked);

            // Position (free-form, pixel to world)
            transform.position = data.GetWorldPosition();

            // Rotation to match direction
            transform.rotation = Quaternion.Euler(0, 0, direction.ToAngle());

            // Color
            ApplyColor();

            // Speed modifier for Double arrows
            moveSpeed = type == ArrowType.Double
                ? Constants.ArrowMoveSpeed * 2f
                : Constants.ArrowMoveSpeed;

            // Reset state
            isMoving   = false;
            isExited   = false;
            isSelected = false;
            hasTarget  = false;

            if (glowEffect != null) glowEffect.SetActive(false);
        }

        /// <summary>
        /// Apply the arrow's color to its sprite and glow.
        /// </summary>
        private void ApplyColor()
        {
            if (isLocked)
            {
                if (spriteRenderer != null)
                    spriteRenderer.color = Color.gray;
                return;
            }

            Color primary = Constants.GetArrowColor(color);
            if (spriteRenderer != null)
                spriteRenderer.color = primary;

            if (glowRenderer != null)
                glowRenderer.color = primary.WithAlpha(0.5f);

            // Tint particles
            if (dustParticles != null)
            {
                var main = dustParticles.main;
                main.startColor = primary.WithAlpha(0.6f);
            }
            if (exitParticles != null)
            {
                var main = exitParticles.main;
                main.startColor = primary;
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  MOVEMENT
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Attempt to swipe this arrow. Returns true if the swipe direction
        /// matches the arrow's pointing direction.
        /// </summary>
        public bool OnSwipe(Direction swipeDir)
        {
            if (isMoving || isExited || isLocked) return false;

            if (swipeDir != direction)
            {
                PlayInvalidMoveAnimation();
                return false;
            }

            StartMoving();
            return true;
        }

        /// <summary>
        /// Begin sliding in the arrow's direction.
        /// </summary>
        public void StartMoving()
        {
            if (isMoving || isExited || isLocked) return;

            isMoving = true;
            currentVelocity = direction.ToVector2() * (moveSpeed / 100f); // px to world units
            hasTarget = false;

            Deselect();
            OnStartedMoving?.Invoke(this);
        }

        /// <summary>
        /// Set a precise stop position (calculated by PhysicsController).
        /// </summary>
        public void SetStopTarget(Vector2 position)
        {
            targetStopPosition = position;
            hasTarget = true;
        }

        /// <summary>
        /// Immediately stop the arrow at the given position.
        /// </summary>
        public void StopMoving()
        {
            if (!isMoving) return;

            isMoving = false;
            currentVelocity = Vector2.zero;

            if (hasTarget)
            {
                transform.position = new Vector3(targetStopPosition.x, targetStopPosition.y, 0);
                hasTarget = false;
            }

            // Squash animation
            PlayStopAnimation();

            // Dust particles
            if (dustParticles != null)
                dustParticles.Play();

            // Rotating arrow: rotate 90° after each stop
            if (type == ArrowType.Rotating)
            {
                direction = direction.RotateCW();
                StartCoroutine(AnimateRotation());
            }

            OnStopped?.Invoke(this);
        }

        /// <summary>
        /// Arrow has completely left the screen boundary.
        /// </summary>
        public void ExitBoard()
        {
            if (isExited) return;

            isExited = true;
            isMoving = false;
            currentVelocity = Vector2.zero;

            PlayExitAnimation();
            OnExited?.Invoke(this);
        }

        private void Update()
        {
            if (!isMoving || isExited) return;

            // Constant velocity movement (ice physics - no friction)
            transform.Translate(currentVelocity * Time.deltaTime, Space.World);
        }

        // ═══════════════════════════════════════════════════════════
        //  SELECTION
        // ═══════════════════════════════════════════════════════════

        public void Select()
        {
            if (isMoving || isExited || isLocked) return;

            isSelected = true;
            if (glowEffect != null)
                glowEffect.SetActive(true);

            // Scale up
            if (currentAnimation != null) StopCoroutine(currentAnimation);
            currentAnimation = StartCoroutine(AnimateScale(
                originalScale * Constants.SelectGlowScale,
                Constants.SelectScaleDuration
            ));
        }

        public void Deselect()
        {
            isSelected = false;
            if (glowEffect != null)
                glowEffect.SetActive(false);

            if (currentAnimation != null) StopCoroutine(currentAnimation);
            currentAnimation = StartCoroutine(AnimateScale(
                originalScale,
                Constants.SelectScaleDuration
            ));
        }

        // ═══════════════════════════════════════════════════════════
        //  ANIMATIONS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Squash & stretch on stop (Y: 1 → 0.9 → 1).
        /// </summary>
        private void PlayStopAnimation()
        {
            if (currentAnimation != null) StopCoroutine(currentAnimation);
            currentAnimation = StartCoroutine(SquashAnimation());
        }

        private IEnumerator SquashAnimation()
        {
            float duration = Constants.StopSquashDuration;
            float half = duration * 0.5f;
            Vector3 squashed = originalScale;

            // Determine squash axis based on movement direction
            if (direction == Direction.Up || direction == Direction.Down)
                squashed.y = originalScale.y * Constants.StopSquashScale;
            else
                squashed.x = originalScale.x * Constants.StopSquashScale;

            // Squash
            float t = 0;
            while (t < half)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(originalScale, squashed, t / half);
                yield return null;
            }

            // Restore
            t = 0;
            while (t < half)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(squashed, originalScale, t / half);
                yield return null;
            }

            transform.localScale = originalScale;
            currentAnimation = null;
        }

        /// <summary>
        /// Exit: scale to 0 + rotate 360° + particle burst.
        /// </summary>
        private void PlayExitAnimation()
        {
            if (currentAnimation != null) StopCoroutine(currentAnimation);
            currentAnimation = StartCoroutine(ExitAnimation());
        }

        private IEnumerator ExitAnimation()
        {
            if (exitParticles != null) exitParticles.Play();

            float duration = Constants.ExitAnimationDuration;
            float t = 0;
            Vector3 startScale = transform.localScale;
            Quaternion startRot = transform.rotation;
            Quaternion endRot = startRot * Quaternion.Euler(0, 0, Constants.ExitRotation);

            while (t < duration)
            {
                t += Time.deltaTime;
                float progress = t / duration;
                float eased = progress * progress; // EaseIn

                transform.localScale = Vector3.Lerp(startScale, Vector3.zero, eased);
                transform.rotation = Quaternion.Lerp(startRot, endRot, eased);

                if (spriteRenderer != null)
                    spriteRenderer.color = spriteRenderer.color.WithAlpha(1f - eased);

                yield return null;
            }

            gameObject.SetActive(false);
            currentAnimation = null;
        }

        /// <summary>
        /// Invalid move shake: X position oscillates ±10px with red flash.
        /// </summary>
        private void PlayInvalidMoveAnimation()
        {
            if (currentAnimation != null) StopCoroutine(currentAnimation);
            currentAnimation = StartCoroutine(ShakeAnimation());
        }

        private IEnumerator ShakeAnimation()
        {
            float duration = Constants.InvalidShakeDuration;
            float amplitude = Constants.ShakeAmplitude / 100f; // px to world
            Vector3 originalPos = transform.position;
            Color originalColor = spriteRenderer != null ? spriteRenderer.color : Color.white;

            // Flash red
            if (spriteRenderer != null)
                spriteRenderer.color = Constants.ArrowRed;

            float t = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                float progress = t / duration;
                float shake = Mathf.Sin(progress * Mathf.PI * 5) * amplitude * (1f - progress);
                transform.position = originalPos + new Vector3(shake, 0, 0);
                yield return null;
            }

            transform.position = originalPos;

            // Restore color
            if (spriteRenderer != null)
                spriteRenderer.color = originalColor;

            currentAnimation = null;
        }

        private IEnumerator AnimateScale(Vector3 target, float duration)
        {
            Vector3 start = transform.localScale;
            float t = 0;
            while (t < duration)
            {
                t += Time.deltaTime;
                transform.localScale = Vector3.Lerp(start, target, t / duration);
                yield return null;
            }
            transform.localScale = target;
            currentAnimation = null;
        }

        private IEnumerator AnimateRotation()
        {
            Quaternion start = transform.rotation;
            Quaternion end = Quaternion.Euler(0, 0, direction.ToAngle());
            float t = 0;
            float duration = 0.3f;
            while (t < duration)
            {
                t += Time.deltaTime;
                transform.rotation = Quaternion.Lerp(start, end, t / duration);
                yield return null;
            }
            transform.rotation = end;
        }

        // ═══════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Returns the bounding rect in world space.
        /// </summary>
        public Rect GetWorldBounds()
        {
            if (boxCollider != null)
            {
                Bounds b = boxCollider.bounds;
                return new Rect(b.min.x, b.min.y, b.size.x, b.size.y);
            }
            Vector2 pos = transform.position;
            float hw = Constants.ArrowWidth / 2f;
            float hh = Constants.ArrowHeight / 2f;
            return new Rect(pos.x - hw, pos.y - hh, Constants.ArrowWidth, Constants.ArrowHeight);
        }

        /// <summary>
        /// Returns the movement direction as a world-space vector.
        /// </summary>
        public Vector2 GetMoveDirection()
        {
            return direction.ToVector2();
        }

        /// <summary>
        /// Reset arrow to initial state (for level restart).
        /// </summary>
        public void ResetArrow(ArrowData data)
        {
            gameObject.SetActive(true);
            transform.localScale = originalScale;
            Initialize(data);
        }

        private void OnDisable()
        {
            if (currentAnimation != null)
            {
                StopCoroutine(currentAnimation);
                currentAnimation = null;
            }
        }
    }
}
