using UnityEngine;
using System.Collections.Generic;
using ArrowEscape.Data;
using ArrowEscape.Gameplay;

namespace ArrowEscape.Core
{
    /// <summary>
    /// Handles level loading from JSON, instantiating arrows/obstacles,
    /// and managing the game board.
    /// 
    /// SETUP: Attach to a "LevelManager" GameObject in the gameplay scene.
    /// Assign arrow and obstacle prefabs in the Inspector.
    /// </summary>
    public class LevelManager : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject arrowPrefab;
        [SerializeField] private GameObject obstaclePrefab;

        [Header("Parents")]
        [SerializeField] private Transform arrowParent;
        [SerializeField] private Transform obstacleParent;

        [Header("Level Data")]
        [SerializeField] private string levelResourcePath = "Levels/";

        // ── Active Level State ──
        private LevelData currentLevelData;
        private List<Arrow> activeArrows = new List<Arrow>();
        private List<Obstacle> activeObstacles = new List<Obstacle>();

        // ── References ──
        private LevelValidator levelValidator;
        private HintSystem hintSystem;

        public LevelData CurrentLevel => currentLevelData;
        public List<Arrow> ActiveArrows => activeArrows;
        public int ActiveLevelId => currentLevelData?.level_id ?? 0;

        private void Awake()
        {
            levelValidator = GetComponent<LevelValidator>() ?? gameObject.AddComponent<LevelValidator>();
            hintSystem = GetComponent<HintSystem>() ?? gameObject.AddComponent<HintSystem>();
        }

        // ═══════════════════════════════════════════════════════════
        //  LEVEL LOADING
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Load and instantiate a level by ID.
        /// Levels are stored as JSON in Resources/Levels/level_XXX.json
        /// </summary>
        public void LoadLevel(int levelId)
        {
            // Clear previous level
            ClearLevel();

            // Load JSON from Resources
            string path = levelResourcePath + "level_" + levelId.ToString("D4");
            TextAsset jsonAsset = Resources.Load<TextAsset>(path);

            if (jsonAsset == null)
            {
                Debug.LogError($"Level {levelId} not found at Resources/{path}");
                return;
            }

            currentLevelData = JsonUtility.FromJson<LevelData>(jsonAsset.text);

            if (currentLevelData == null)
            {
                Debug.LogError($"Failed to parse level {levelId}");
                return;
            }

            // Setup camera/boundaries
            SetupCamera();

            // Instantiate arrows
            SpawnArrows();

            // Instantiate obstacles
            SpawnObstacles();

            // Initialize systems
            PhysicsController.Instance?.ClearAll();
            foreach (var arrow in activeArrows)
                PhysicsController.Instance?.RegisterArrow(arrow);

            levelValidator.Initialize(currentLevelData, activeArrows);
            hintSystem.Initialize(currentLevelData, activeArrows);

            // Subscribe to level complete
            levelValidator.OnLevelComplete -= OnLevelComplete;
            levelValidator.OnLevelComplete += OnLevelComplete;
        }

        /// <summary>
        /// Setup camera to fit the level canvas.
        /// </summary>
        private void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            float canvasWidth = currentLevelData.canvas_size?.width ?? Constants.CanvasWidth;
            float canvasHeight = currentLevelData.canvas_size?.height ?? Constants.CanvasHeight;

            // Convert pixel canvas to world units
            float worldHeight = canvasHeight / 100f;
            float worldWidth = canvasWidth / 100f;

            // Fit to screen (account for UI bars)
            float uiHeight = (Constants.HeaderHeight + Constants.StatsBarHeight + Constants.ControlBarHeight) / 100f;
            float availableHeight = worldHeight - uiHeight;

            float screenAspect = (float)Screen.width / Screen.height;
            float canvasAspect = worldWidth / availableHeight;

            if (screenAspect < canvasAspect)
            {
                // Width-constrained
                cam.orthographicSize = (worldWidth / screenAspect) / 2f;
            }
            else
            {
                // Height-constrained
                cam.orthographicSize = availableHeight / 2f;
            }

            // Update physics boundaries
            PhysicsController.Instance?.SetBoundariesFromCamera(cam);
        }

        // ═══════════════════════════════════════════════════════════
        //  SPAWNING
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Instantiate all arrows from level data.
        /// </summary>
        private void SpawnArrows()
        {
            if (currentLevelData.arrows == null) return;

            foreach (ArrowData data in currentLevelData.arrows)
            {
                GameObject go;

                if (arrowPrefab != null)
                {
                    go = Instantiate(arrowPrefab, arrowParent);
                }
                else
                {
                    // Create basic arrow if no prefab assigned
                    go = CreateBasicArrowGO();
                }

                Arrow arrow = go.GetComponent<Arrow>();
                if (arrow == null) arrow = go.AddComponent<Arrow>();

                arrow.Initialize(data);
                go.name = $"Arrow_{data.id}";
                go.tag = Constants.ArrowTag;
                go.layer = Constants.ArrowLayer;

                activeArrows.Add(arrow);
            }
        }

        /// <summary>
        /// Instantiate all obstacles from level data.
        /// </summary>
        private void SpawnObstacles()
        {
            if (currentLevelData.obstacles == null) return;

            foreach (ObstacleData data in currentLevelData.obstacles)
            {
                GameObject go;

                if (obstaclePrefab != null)
                {
                    go = Instantiate(obstaclePrefab, obstacleParent);
                }
                else
                {
                    go = CreateBasicObstacleGO();
                }

                Obstacle obstacle = go.GetComponent<Obstacle>();
                if (obstacle == null) obstacle = go.AddComponent<Obstacle>();

                obstacle.Initialize(data);
                go.name = $"Obstacle_{data.id}";
                go.tag = Constants.ObstacleTag;
                go.layer = Constants.ObstacleLayer;

                activeObstacles.Add(obstacle);
            }
        }

        // ═══════════════════════════════════════════════════════════
        //  FALLBACK GAMEOBJECT CREATION (if no prefab)
        // ═══════════════════════════════════════════════════════════

        private GameObject CreateBasicArrowGO()
        {
            GameObject go = new GameObject("Arrow");
            go.transform.SetParent(arrowParent);

            // Sprite
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CreateArrowSprite();
            sr.sortingOrder = 10;

            // Collider
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(Constants.ArrowWidth, Constants.ArrowHeight);

            // Glow child
            GameObject glow = new GameObject("GlowEffect");
            glow.transform.SetParent(go.transform);
            glow.transform.localPosition = Vector3.zero;
            SpriteRenderer glowSr = glow.AddComponent<SpriteRenderer>();
            glowSr.sprite = CreateGlowSprite();
            glowSr.sortingOrder = 9;
            glow.SetActive(false);

            return go;
        }

        private GameObject CreateBasicObstacleGO()
        {
            GameObject go = new GameObject("Obstacle");
            go.transform.SetParent(obstacleParent);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.color = Constants.ObstacleColor;
            sr.sortingOrder = 5;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();

            return go;
        }

        /// <summary>
        /// Creates a simple arrow-shaped sprite programmatically.
        /// In production, use actual sprite assets.
        /// </summary>
        private Sprite CreateArrowSprite()
        {
            int w = 32, h = 48;
            Texture2D tex = new Texture2D(w, h);
            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y >= h * 0.6f) // Head (triangle)
                    {
                        float normalY = (float)(y - h * 0.6f) / (h * 0.4f);
                        float halfWidth = w * 0.5f * (1f - normalY);
                        if (x >= w * 0.5f - halfWidth && x <= w * 0.5f + halfWidth)
                            pixels[y * w + x] = Color.white;
                        else
                            pixels[y * w + x] = Color.clear;
                    }
                    else if (y >= h * 0.05f) // Body (rectangle)
                    {
                        if (x >= w * 0.25f && x <= w * 0.75f)
                            pixels[y * w + x] = Color.white;
                        else
                            pixels[y * w + x] = Color.clear;
                    }
                    else
                    {
                        pixels[y * w + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;

            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 40f);
        }

        private Sprite CreateGlowSprite()
        {
            int size = 64;
            Texture2D tex = new Texture2D(size, size);
            Color[] pixels = new Color[size * size];
            Vector2 center = new Vector2(size / 2f, size / 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / (size / 2f);
                    float alpha = Mathf.Max(0, 1f - dist);
                    alpha = alpha * alpha; // Quadratic falloff
                    pixels[y * size + x] = new Color(1, 1, 1, alpha * 0.5f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        }

        // ═══════════════════════════════════════════════════════════
        //  LEVEL FLOW
        // ═══════════════════════════════════════════════════════════

        private void OnLevelComplete(int stars)
        {
            GameManager.Instance?.CompleteLevel(stars);
        }

        /// <summary>
        /// Restart the current level (re-instantiate everything).
        /// </summary>
        public void RestartLevel()
        {
            if (currentLevelData != null)
                LoadLevel(currentLevelData.level_id);
        }

        /// <summary>
        /// Undo the last move. Returns true if successful.
        /// </summary>
        public bool UndoLastMove()
        {
            return PhysicsController.Instance?.UndoLastMove() ?? false;
        }

        /// <summary>
        /// Show a hint for the current level.
        /// </summary>
        public bool ShowHint()
        {
            if (GameManager.Instance != null && !GameManager.Instance.UseHint())
                return false;

            return hintSystem.ShowNextHint();
        }

        /// <summary>
        /// Get the current move count.
        /// </summary>
        public int GetCurrentMoves()
        {
            return PhysicsController.Instance?.GetMoveCount() ?? 0;
        }

        /// <summary>
        /// Get the current play time.
        /// </summary>
        public float GetCurrentTime()
        {
            return levelValidator?.currentTime ?? 0f;
        }

        // ═══════════════════════════════════════════════════════════
        //  CLEANUP
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Destroy all level objects.
        /// </summary>
        public void ClearLevel()
        {
            levelValidator?.Cleanup();
            hintSystem?.Cleanup();

            foreach (Arrow arrow in activeArrows)
            {
                if (arrow != null) Destroy(arrow.gameObject);
            }
            foreach (Obstacle obstacle in activeObstacles)
            {
                if (obstacle != null) Destroy(obstacle.gameObject);
            }

            activeArrows.Clear();
            activeObstacles.Clear();
            PhysicsController.Instance?.ClearAll();
        }

        private void OnDestroy()
        {
            ClearLevel();
        }
    }
}
