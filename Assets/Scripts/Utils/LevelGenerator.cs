using System;
using System.Collections.Generic;
using ArrowEscape.Data;

namespace ArrowEscape.Utils
{
    /// <summary>
    /// Procedural level generator with BFS solver validation.
    /// Generates solvable levels across all difficulty tiers.
    /// 
    /// Can be run as an Editor tool or standalone to produce level JSONs.
    /// </summary>
    public class LevelGenerator
    {
        private readonly Random rng;
        private readonly LevelSolver solver;

        private const float CANVAS_W = 1080f;
        private const float CANVAS_H = 1920f;
        private const float ARROW_W  = 80f;
        private const float ARROW_H  = 120f;
        private const float MIN_MARGIN = 150f; // margin from screen edge for placement
        private const float MIN_SPACING = 140f; // minimum distance between objects

        private static readonly string[] COLORS = { "red", "blue", "green", "yellow", "purple", "orange", "cyan" };
        private static readonly string[] DIRECTIONS = { "up", "right", "down", "left" };

        public LevelGenerator(int seed = 0)
        {
            rng = seed > 0 ? new Random(seed) : new Random();
            solver = new LevelSolver();
        }

        // ═══════════════════════════════════════════════════════════
        //  DIFFICULTY CONFIGS
        // ═══════════════════════════════════════════════════════════

        private struct DifficultyConfig
        {
            public string name;
            public int minArrows, maxArrows;
            public int minObstacles, maxObstacles;
            public float minObsSize, maxObsSize;
            public int maxSolveDepth;
        }

        private DifficultyConfig GetConfig(int levelId)
        {
            if (levelId <= 10)
                return new DifficultyConfig { name = "tutorial", minArrows = 1, maxArrows = 2, minObstacles = 0, maxObstacles = 1, minObsSize = 100, maxObsSize = 200, maxSolveDepth = 5 };
            if (levelId <= 50)
                return new DifficultyConfig { name = "easy", minArrows = 2, maxArrows = 2, minObstacles = 1, maxObstacles = 2, minObsSize = 100, maxObsSize = 250, maxSolveDepth = 8 };
            if (levelId <= 150)
                return new DifficultyConfig { name = "medium", minArrows = 2, maxArrows = 3, minObstacles = 2, maxObstacles = 3, minObsSize = 80, maxObsSize = 300, maxSolveDepth = 12 };
            if (levelId <= 300)
                return new DifficultyConfig { name = "hard", minArrows = 3, maxArrows = 4, minObstacles = 3, maxObstacles = 5, minObsSize = 80, maxObsSize = 300, maxSolveDepth = 15 };
            if (levelId <= 500)
                return new DifficultyConfig { name = "expert", minArrows = 4, maxArrows = 4, minObstacles = 4, maxObstacles = 6, minObsSize = 60, maxObsSize = 300, maxSolveDepth = 20 };
            if (levelId <= 1000)
                return new DifficultyConfig { name = "master", minArrows = 4, maxArrows = 5, minObstacles = 5, maxObstacles = 8, minObsSize = 60, maxObsSize = 250, maxSolveDepth = 25 };

            return new DifficultyConfig { name = "impossible", minArrows = 5, maxArrows = 6, minObstacles = 6, maxObstacles = 8, minObsSize = 50, maxObsSize = 250, maxSolveDepth = 30 };
        }

        // ═══════════════════════════════════════════════════════════
        //  GENERATION
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Generate a single solvable level.
        /// Will attempt up to maxAttempts randomizations before giving up.
        /// </summary>
        public LevelData GenerateLevel(int levelId, int maxAttempts = 100)
        {
            var config = GetConfig(levelId);

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                var level = GenerateCandidate(levelId, config);

                // Validate with solver
                var result = solver.Solve(level, config.maxSolveDepth);
                if (result != null && result.isSolvable)
                {
                    level.par_moves = result.optimalMoves;
                    level.par_time = result.optimalMoves * 5f; // rough estimate
                    level.solution = result.solution;
                    level.hints = GenerateHints(result.solution);
                    return level;
                }
            }

            // Fallback: generate a simple guaranteed solvable level
            return GenerateFallback(levelId, config);
        }

        /// <summary>
        /// Generate a batch of levels.
        /// </summary>
        public List<LevelData> GenerateLevels(int startId, int count)
        {
            var levels = new List<LevelData>();
            for (int i = 0; i < count; i++)
            {
                var level = GenerateLevel(startId + i);
                if (level != null)
                    levels.Add(level);
            }
            return levels;
        }

        /// <summary>
        /// Generate a random level candidate (may not be solvable).
        /// </summary>
        private LevelData GenerateCandidate(int levelId, DifficultyConfig config)
        {
            var level = new LevelData
            {
                level_id = levelId,
                difficulty = config.name,
                canvas_size = new CanvasSize { width = CANVAS_W, height = CANVAS_H },
                arrows = new List<ArrowData>(),
                obstacles = new List<ObstacleData>(),
                hints = new List<HintData>(),
                solution = new List<SolutionStep>()
            };

            // Placed objects' bounding rects (for overlap detection)
            var placed = new List<Rect>();

            // ── Place Obstacles ──
            int obsCount = rng.Next(config.minObstacles, config.maxObstacles + 1);
            for (int i = 0; i < obsCount; i++)
            {
                float w = RandRange(config.minObsSize, config.maxObsSize);
                float h = RandRange(config.minObsSize, config.maxObsSize);

                float x = RandRange(MIN_MARGIN + w / 2, CANVAS_W - MIN_MARGIN - w / 2);
                float y = RandRange(MIN_MARGIN + h / 2 + 200, CANVAS_H - MIN_MARGIN - h / 2 - 200); // Avoid UI

                var rect = new Rect(x - w / 2, y - h / 2, w, h);

                // Check overlap
                if (!OverlapsAny(rect, placed, MIN_SPACING))
                {
                    placed.Add(rect);
                    level.obstacles.Add(new ObstacleData
                    {
                        id = $"wall_{i + 1}",
                        type = "static",
                        position = new Position(x, y),
                        size = new Size(w, h),
                        rotation = 0
                    });
                }
            }

            // ── Place Arrows ──
            int arrowCount = rng.Next(config.minArrows, config.maxArrows + 1);
            var usedColors = new HashSet<string>();

            for (int i = 0; i < arrowCount; i++)
            {
                // Pick unique color
                string color;
                do { color = COLORS[rng.Next(COLORS.Length)]; }
                while (usedColors.Contains(color) && usedColors.Count < COLORS.Length);
                usedColors.Add(color);

                string direction = DIRECTIONS[rng.Next(DIRECTIONS.Length)];

                // Position: ensure arrow can potentially exit in its direction
                float x, y;
                PlaceArrowStrategically(direction, placed, out x, out y);

                var rect = new Rect(x - ARROW_W / 2, y - ARROW_H / 2, ARROW_W, ARROW_H);

                if (!OverlapsAny(rect, placed, MIN_SPACING))
                {
                    placed.Add(rect);
                    level.arrows.Add(new ArrowData
                    {
                        id = $"{color}_{i + 1}",
                        type = "basic",
                        color = color,
                        position = new Position(x, y),
                        rotation = DirectionToRotation(direction),
                        direction = direction,
                        size = new Size(ARROW_W, ARROW_H)
                    });
                }
            }

            return level;
        }

        /// <summary>
        /// Place arrow in a position where it has a path to exit but isn't trivial.
        /// </summary>
        private void PlaceArrowStrategically(string direction, List<Rect> placed, out float x, out float y)
        {
            float safeArea = 250f;

            switch (direction)
            {
                case "right":
                    // Place toward left side so it needs to travel right to exit
                    x = RandRange(safeArea, CANVAS_W * 0.5f);
                    y = RandRange(safeArea + 200, CANVAS_H - safeArea - 200);
                    break;
                case "left":
                    x = RandRange(CANVAS_W * 0.5f, CANVAS_W - safeArea);
                    y = RandRange(safeArea + 200, CANVAS_H - safeArea - 200);
                    break;
                case "up":
                    x = RandRange(safeArea, CANVAS_W - safeArea);
                    y = RandRange(safeArea + 200, CANVAS_H * 0.6f);
                    break;
                case "down":
                    x = RandRange(safeArea, CANVAS_W - safeArea);
                    y = RandRange(CANVAS_H * 0.4f, CANVAS_H - safeArea - 200);
                    break;
                default:
                    x = CANVAS_W / 2;
                    y = CANVAS_H / 2;
                    break;
            }
        }

        /// <summary>
        /// Generate a guaranteed solvable fallback level (simple direct path).
        /// </summary>
        private LevelData GenerateFallback(int levelId, DifficultyConfig config)
        {
            var level = new LevelData
            {
                level_id = levelId,
                difficulty = config.name,
                canvas_size = new CanvasSize { width = CANVAS_W, height = CANVAS_H },
                arrows = new List<ArrowData>(),
                obstacles = new List<ObstacleData>(),
                hints = new List<HintData>(),
                solution = new List<SolutionStep>(),
                par_moves = 1,
                par_time = 10f
            };

            // Place one arrow pointing toward an edge with clear path
            string dir = DIRECTIONS[rng.Next(DIRECTIONS.Length)];
            string color = COLORS[rng.Next(COLORS.Length)];

            level.arrows.Add(new ArrowData
            {
                id = $"{color}_1",
                type = "basic",
                color = color,
                position = new Position(CANVAS_W / 2, CANVAS_H / 2),
                rotation = DirectionToRotation(dir),
                direction = dir,
                size = new Size(ARROW_W, ARROW_H)
            });

            level.solution.Add(new SolutionStep
            {
                arrow_id = $"{color}_1",
                direction = dir,
                distance = CANVAS_W / 2
            });

            level.hints.Add(new HintData
            {
                arrow_id = $"{color}_1",
                move = dir
            });

            return level;
        }

        // ═══════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════

        private List<HintData> GenerateHints(List<SolutionStep> solution)
        {
            var hints = new List<HintData>();
            foreach (var step in solution)
            {
                hints.Add(new HintData
                {
                    arrow_id = step.arrow_id,
                    move = step.direction
                });
            }
            return hints;
        }

        private bool OverlapsAny(Rect rect, List<Rect> others, float margin)
        {
            var expanded = new Rect(rect.x - margin, rect.y - margin,
                                     rect.width + margin * 2, rect.height + margin * 2);

            foreach (var other in others)
            {
                if (expanded.Overlaps(other)) return true;
            }
            return false;
        }

        private float RandRange(float min, float max)
        {
            return (float)(rng.NextDouble() * (max - min) + min);
        }

        private float DirectionToRotation(string dir)
        {
            return dir switch
            {
                "up" => 0, "right" => 90, "down" => 180, "left" => 270, _ => 0
            };
        }

        // ═══════════════════════════════════════════════════════════
        //  RECT STRUCT (solver-internal, avoids UnityEngine dependency)
        // ═══════════════════════════════════════════════════════════

        private struct Rect
        {
            public float x, y, width, height;

            public Rect(float x, float y, float width, float height)
            {
                this.x = x; this.y = y; this.width = width; this.height = height;
            }

            public bool Overlaps(Rect other)
            {
                return x < other.x + other.width && x + width > other.x &&
                       y < other.y + other.height && y + height > other.y;
            }
        }
    }
}
