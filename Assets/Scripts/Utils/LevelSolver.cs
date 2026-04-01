using System.Collections.Generic;
using ArrowEscape.Data;

namespace ArrowEscape.Utils
{
    /// <summary>
    /// BFS/DFS solver that validates level solvability and finds optimal solutions.
    /// Used by LevelGenerator to ensure all generated levels are solvable.
    /// 
    /// The solver simulates arrow movements:
    /// 1. Each state = positions of all arrows
    /// 2. Each transition = one arrow moves in its direction until blocked/exited
    /// 3. Goal = all arrows exited
    /// 
    /// Also handles simultaneous movement (all arrows in same direction move together).
    /// </summary>
    public class LevelSolver
    {
        private float canvasWidth;
        private float canvasHeight;
        private float stopGap = 5f;

        /// <summary>
        /// Attempt to solve a level. Returns the optimal solution or null if unsolvable.
        /// Uses BFS for shortest path (minimum moves).
        /// </summary>
        public SolveResult Solve(LevelData level, int maxDepth = 30)
        {
            canvasWidth = level.canvas_size?.width ?? 1080f;
            canvasHeight = level.canvas_size?.height ?? 1920f;

            // Build initial state
            var initialState = BuildState(level);
            if (initialState.movableArrows.Count == 0) return null;

            // BFS
            var queue = new Queue<SolverNode>();
            var visited = new HashSet<string>();

            var root = new SolverNode { state = initialState, moves = new List<SolutionStep>() };
            queue.Enqueue(root);
            visited.Add(GetStateHash(initialState));

            while (queue.Count > 0)
            {
                var node = queue.Dequeue();

                // Check win
                if (IsWin(node.state))
                {
                    return new SolveResult
                    {
                        isSolvable = true,
                        optimalMoves = node.moves.Count,
                        solution = node.moves
                    };
                }

                // Depth limit
                if (node.moves.Count >= maxDepth) continue;

                // Try each movable arrow
                foreach (var arrow in node.state.movableArrows)
                {
                    if (arrow.isExited || arrow.isLocked) continue;

                    // Simulate move
                    var newState = SimulateMove(node.state, arrow);
                    string hash = GetStateHash(newState);

                    if (!visited.Contains(hash))
                    {
                        visited.Add(hash);

                        var newMoves = new List<SolutionStep>(node.moves);
                        newMoves.Add(new SolutionStep
                        {
                            arrow_id = arrow.id,
                            direction = DirectionToString(arrow.direction),
                            distance = 0 // calculated after
                        });

                        queue.Enqueue(new SolverNode { state = newState, moves = newMoves });
                    }
                }
            }

            return new SolveResult { isSolvable = false };
        }

        /// <summary>
        /// Quick check: is this level solvable?
        /// </summary>
        public bool IsSolvable(LevelData level)
        {
            var result = Solve(level);
            return result != null && result.isSolvable;
        }

        // ═══════════════════════════════════════════════════════════
        //  STATE MANAGEMENT
        // ═══════════════════════════════════════════════════════════

        private SolverState BuildState(LevelData level)
        {
            var state = new SolverState();
            state.obstacles = new List<SolverObstacle>();
            state.movableArrows = new List<SolverArrow>();

            foreach (var arrow in level.arrows)
            {
                var sa = new SolverArrow
                {
                    id = arrow.id,
                    x = arrow.position.x,
                    y = arrow.position.y,
                    width = arrow.size?.w ?? 80f,
                    height = arrow.size?.h ?? 120f,
                    direction = ParseDirection(arrow.direction),
                    isExited = false,
                    isLocked = arrow.type == "locked"
                };
                state.movableArrows.Add(sa);
            }

            if (level.obstacles != null)
            {
                foreach (var obs in level.obstacles)
                {
                    state.obstacles.Add(new SolverObstacle
                    {
                        x = obs.position.x,
                        y = obs.position.y,
                        width = obs.size.w,
                        height = obs.size.h
                    });
                }
            }

            return state;
        }

        // ═══════════════════════════════════════════════════════════
        //  SIMULATION
        // ═══════════════════════════════════════════════════════════

        private SolverState SimulateMove(SolverState state, SolverArrow movedArrow)
        {
            // Deep copy state
            var newState = DeepCopy(state);

            // Find all arrows to move (same direction = simultaneous)
            var toMove = new List<SolverArrow>();
            foreach (var a in newState.movableArrows)
            {
                if (a.isExited || a.isLocked) continue;
                if (a.direction == movedArrow.direction)
                    toMove.Add(a);
            }

            // Move each arrow until blocked or exited
            foreach (var arrow in toMove)
            {
                float dx = 0, dy = 0;
                switch (arrow.direction)
                {
                    case 0: dy = -1; break; // Up (screen coords: up = lower Y)
                    case 1: dx = 1; break;  // Right
                    case 2: dy = 1; break;  // Down
                    case 3: dx = -1; break; // Left
                }

                // Find distance to nearest blocker
                float maxDist = GetMaxDistance(arrow, dx, dy, newState);

                // Move
                arrow.x += dx * maxDist;
                arrow.y += dy * maxDist;

                // Check exit
                if (arrow.x + arrow.width / 2 < 0 ||
                    arrow.x - arrow.width / 2 > canvasWidth ||
                    arrow.y + arrow.height / 2 < 0 ||
                    arrow.y - arrow.height / 2 > canvasHeight)
                {
                    arrow.isExited = true;
                }
            }

            return newState;
        }

        private float GetMaxDistance(SolverArrow arrow, float dx, float dy, SolverState state)
        {
            float maxDist = 10000f; // effectively infinite

            // Check against canvas boundaries (exit = valid, so no blocking from boundaries)
            // The arrow will exit when it goes off-screen

            // Check against obstacles
            foreach (var obs in state.obstacles)
            {
                float dist = GetDistanceBetween(arrow, obs.x, obs.y, obs.width, obs.height, dx, dy);
                if (dist >= 0 && dist < maxDist)
                    maxDist = dist;
            }

            // Check against other arrows (non-exited, non-self)
            foreach (var other in state.movableArrows)
            {
                if (other.id == arrow.id || other.isExited) continue;
                // Don't check arrows moving in same direction (they move simultaneously)
                if (other.direction == arrow.direction && !other.isLocked) continue;

                float dist = GetDistanceBetween(arrow, other.x, other.y, other.width, other.height, dx, dy);
                if (dist >= 0 && dist < maxDist)
                    maxDist = dist;
            }

            return maxDist - stopGap;
        }

        private float GetDistanceBetween(SolverArrow arrow, float bx, float by, float bw, float bh, float dx, float dy)
        {
            float ax = arrow.x, ay = arrow.y, aw = arrow.width, ah = arrow.height;

            if (dx > 0) // Moving right
            {
                if (Overlaps1D(ay - ah / 2, ay + ah / 2, by - bh / 2, by + bh / 2))
                {
                    float dist = (bx - bw / 2) - (ax + aw / 2);
                    if (dist > 0) return dist;
                }
            }
            else if (dx < 0) // Moving left
            {
                if (Overlaps1D(ay - ah / 2, ay + ah / 2, by - bh / 2, by + bh / 2))
                {
                    float dist = (ax - aw / 2) - (bx + bw / 2);
                    if (dist > 0) return dist;
                }
            }
            else if (dy > 0) // Moving down
            {
                if (Overlaps1D(ax - aw / 2, ax + aw / 2, bx - bw / 2, bx + bw / 2))
                {
                    float dist = (by - bh / 2) - (ay + ah / 2);
                    if (dist > 0) return dist;
                }
            }
            else if (dy < 0) // Moving up
            {
                if (Overlaps1D(ax - aw / 2, ax + aw / 2, bx - bw / 2, bx + bw / 2))
                {
                    float dist = (ay - ah / 2) - (by + bh / 2);
                    if (dist > 0) return dist;
                }
            }

            return -1; // Not in path
        }

        private bool Overlaps1D(float minA, float maxA, float minB, float maxB)
        {
            return minA < maxB && maxA > minB;
        }

        // ═══════════════════════════════════════════════════════════
        //  WIN CHECK
        // ═══════════════════════════════════════════════════════════

        private bool IsWin(SolverState state)
        {
            foreach (var arrow in state.movableArrows)
            {
                if (!arrow.isExited && !arrow.isLocked) return false;
            }
            return true;
        }

        // ═══════════════════════════════════════════════════════════
        //  HASHING (for visited check)
        // ═══════════════════════════════════════════════════════════

        private string GetStateHash(SolverState state)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var a in state.movableArrows)
            {
                sb.Append(a.id).Append(':');
                if (a.isExited) sb.Append("X|");
                else sb.Append((int)a.x).Append(',').Append((int)a.y).Append('|');
            }
            return sb.ToString();
        }

        // ═══════════════════════════════════════════════════════════
        //  DEEP COPY
        // ═══════════════════════════════════════════════════════════

        private SolverState DeepCopy(SolverState original)
        {
            var copy = new SolverState();
            copy.obstacles = original.obstacles; // obstacles don't change
            copy.movableArrows = new List<SolverArrow>();
            foreach (var a in original.movableArrows)
            {
                copy.movableArrows.Add(new SolverArrow
                {
                    id = a.id,
                    x = a.x,
                    y = a.y,
                    width = a.width,
                    height = a.height,
                    direction = a.direction,
                    isExited = a.isExited,
                    isLocked = a.isLocked
                });
            }
            return copy;
        }

        // ═══════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════

        private int ParseDirection(string dir)
        {
            return dir?.ToLower() switch
            {
                "up" => 0, "right" => 1, "down" => 2, "left" => 3, _ => 1
            };
        }

        private string DirectionToString(int dir)
        {
            return dir switch { 0 => "up", 1 => "right", 2 => "down", 3 => "left", _ => "right" };
        }

        // ═══════════════════════════════════════════════════════════
        //  INTERNAL TYPES
        // ═══════════════════════════════════════════════════════════

        private class SolverState
        {
            public List<SolverArrow> movableArrows;
            public List<SolverObstacle> obstacles;
        }

        private class SolverArrow
        {
            public string id;
            public float x, y, width, height;
            public int direction; // 0=up, 1=right, 2=down, 3=left
            public bool isExited;
            public bool isLocked;
        }

        private class SolverObstacle
        {
            public float x, y, width, height;
        }

        private class SolverNode
        {
            public SolverState state;
            public List<SolutionStep> moves;
        }
    }

    /// <summary>
    /// Result of solving a level.
    /// </summary>
    public class SolveResult
    {
        public bool isSolvable;
        public int optimalMoves;
        public List<SolutionStep> solution;
    }
}
