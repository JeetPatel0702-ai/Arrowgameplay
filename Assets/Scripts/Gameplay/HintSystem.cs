using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using ArrowEscape.Data;
using ArrowEscape.Utils;

namespace ArrowEscape.Gameplay
{
    /// <summary>
    /// Displays hint paths showing the optimal move for the next arrow.
    /// Draws a dotted/dashed line from the arrow to the exit edge.
    /// 
    /// SETUP: Attach to a GameObject with a LineRenderer child.
    /// Requires level solution data to work.
    /// </summary>
    public class HintSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private LineRenderer hintLineRenderer;
        [SerializeField] private GameObject hintArrowIndicator;
        [SerializeField] private ParticleSystem hintParticles;

        [Header("Settings")]
        [SerializeField] private float drawSpeed = 2f;  // matches Constants.HintDrawDuration
        [SerializeField] private Color hintColor = Color.white;
        [SerializeField] private float lineWidth = 0.05f;
        [SerializeField] private float dashLength = 0.2f;

        // ── Solution Data ──
        private List<SolutionStep> solutionSteps;
        private int currentStepIndex;
        private bool isShowingHint;

        // ── Arrow References ──
        private List<Arrow> arrows;
        private Coroutine drawCoroutine;

        /// <summary>
        /// Initialize with solution data for the current level.
        /// </summary>
        public void Initialize(LevelData levelData, List<Arrow> arrowList)
        {
            solutionSteps = levelData.solution ?? new List<SolutionStep>();
            currentStepIndex = 0;
            arrows = arrowList;
            isShowingHint = false;

            HideHint();

            // Setup line renderer
            if (hintLineRenderer != null)
            {
                hintLineRenderer.startWidth = lineWidth;
                hintLineRenderer.endWidth = lineWidth;
                hintLineRenderer.startColor = hintColor.WithAlpha(0.6f);
                hintLineRenderer.endColor = hintColor.WithAlpha(0.2f);
                hintLineRenderer.positionCount = 0;
                hintLineRenderer.enabled = false;
            }
        }

        /// <summary>
        /// Show the next hint. Returns false if no more hints available.
        /// </summary>
        public bool ShowNextHint()
        {
            if (solutionSteps == null || currentStepIndex >= solutionSteps.Count)
                return false;

            // Find the next unsolved step
            while (currentStepIndex < solutionSteps.Count)
            {
                SolutionStep step = solutionSteps[currentStepIndex];
                Arrow targetArrow = FindArrow(step.arrow_id);

                if (targetArrow != null && !targetArrow.isExited)
                {
                    ShowHintForStep(targetArrow, step);
                    return true;
                }

                currentStepIndex++;
            }

            return false;
        }

        /// <summary>
        /// Display the hint path for a specific step.
        /// </summary>
        private void ShowHintForStep(Arrow arrow, SolutionStep step)
        {
            if (drawCoroutine != null)
                StopCoroutine(drawCoroutine);

            isShowingHint = true;

            // Calculate end point (direction * distance)
            Direction dir = step.direction?.ToLower() switch
            {
                "up"    => Direction.Up,
                "right" => Direction.Right,
                "down"  => Direction.Down,
                "left"  => Direction.Left,
                _ => Direction.Right
            };

            Vector2 startPos = arrow.transform.position;
            Vector2 endPos = startPos + dir.ToVector2() * (step.distance / 100f);

            // Highlight the target arrow
            arrow.Select();

            // Draw the path
            drawCoroutine = StartCoroutine(DrawHintPath(startPos, endPos));

            // Show arrow indicator at end point
            if (hintArrowIndicator != null)
            {
                hintArrowIndicator.SetActive(true);
                hintArrowIndicator.transform.position = new Vector3(endPos.x, endPos.y, 0);
                hintArrowIndicator.transform.rotation = Quaternion.Euler(0, 0, dir.ToAngle());
            }

            // Hint particles
            if (hintParticles != null)
            {
                hintParticles.transform.position = arrow.transform.position;
                hintParticles.Play();
            }

            // Auto-hide after draw completes
            StartCoroutine(AutoHideHint(Constants.HintDrawDuration + 1.5f));
        }

        /// <summary>
        /// Animate drawing the dotted line from start to end.
        /// </summary>
        private IEnumerator DrawHintPath(Vector2 start, Vector2 end)
        {
            if (hintLineRenderer == null) yield break;

            hintLineRenderer.enabled = true;
            float totalDistance = Vector2.Distance(start, end);
            int pointCount = Mathf.CeilToInt(totalDistance / dashLength) * 2;
            pointCount = Mathf.Max(pointCount, 2);

            hintLineRenderer.positionCount = 0;

            float duration = Constants.HintDrawDuration;
            float t = 0;

            while (t < duration)
            {
                t += Time.deltaTime;
                float progress = Mathf.Clamp01(t / duration);

                // Calculate how many points to show
                int visiblePoints = Mathf.CeilToInt(progress * pointCount);
                visiblePoints = Mathf.Max(visiblePoints, 1);

                hintLineRenderer.positionCount = visiblePoints;

                for (int i = 0; i < visiblePoints; i++)
                {
                    float segProgress = (float)i / (pointCount - 1);
                    Vector2 pos = Vector2.Lerp(start, end, segProgress);
                    hintLineRenderer.SetPosition(i, new Vector3(pos.x, pos.y, 0));
                }

                yield return null;
            }

            // Final state: all points visible
            hintLineRenderer.positionCount = pointCount;
            for (int i = 0; i < pointCount; i++)
            {
                float segProgress = (float)i / (pointCount - 1);
                Vector2 pos = Vector2.Lerp(start, end, segProgress);
                hintLineRenderer.SetPosition(i, new Vector3(pos.x, pos.y, 0));
            }
        }

        /// <summary>
        /// Hide hint after a delay.
        /// </summary>
        private IEnumerator AutoHideHint(float delay)
        {
            yield return new WaitForSeconds(delay);
            HideHint();
        }

        /// <summary>
        /// Immediately hide all hint visuals.
        /// </summary>
        public void HideHint()
        {
            isShowingHint = false;

            if (drawCoroutine != null)
            {
                StopCoroutine(drawCoroutine);
                drawCoroutine = null;
            }

            if (hintLineRenderer != null)
            {
                hintLineRenderer.positionCount = 0;
                hintLineRenderer.enabled = false;
            }

            if (hintArrowIndicator != null)
                hintArrowIndicator.SetActive(false);

            if (hintParticles != null)
                hintParticles.Stop();
        }

        /// <summary>
        /// Advance the step index when a hinted arrow is moved.
        /// </summary>
        public void OnArrowMoved(Arrow arrow)
        {
            if (currentStepIndex < solutionSteps.Count &&
                solutionSteps[currentStepIndex].arrow_id == arrow.arrowId)
            {
                currentStepIndex++;
            }
            HideHint();
        }

        /// <summary>
        /// Returns true if there are more hints available.
        /// </summary>
        public bool HasMoreHints()
        {
            return solutionSteps != null && currentStepIndex < solutionSteps.Count;
        }

        private Arrow FindArrow(string arrowId)
        {
            if (arrows == null) return null;
            return arrows.Find(a => a.arrowId == arrowId);
        }

        public void Cleanup()
        {
            HideHint();
            solutionSteps = null;
            arrows = null;
        }
    }
}
