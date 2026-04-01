using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowEscape.Data
{
    /// <summary>
    /// Complete level definition loaded from JSON.
    /// Supports free-form positioning (no grid).
    /// </summary>
    [Serializable]
    public class LevelData
    {
        public int level_id;
        public string difficulty;
        public int par_moves;
        public float par_time;
        public CanvasSize canvas_size;
        public List<ArrowData> arrows;
        public List<ObstacleData> obstacles;
        public List<HintData> hints;
        public List<SolutionStep> solution;

        /// <summary>
        /// Returns the Difficulty enum parsed from the string.
        /// </summary>
        public Difficulty GetDifficulty()
        {
            return difficulty?.ToLower() switch
            {
                "tutorial"   => Difficulty.Tutorial,
                "easy"       => Difficulty.Easy,
                "medium"     => Difficulty.Medium,
                "hard"       => Difficulty.Hard,
                "expert"     => Difficulty.Expert,
                "master"     => Difficulty.Master,
                "impossible" => Difficulty.Impossible,
                _            => Difficulty.Easy
            };
        }
    }

    [Serializable]
    public class CanvasSize
    {
        public float width  = 1080f;
        public float height = 1920f;
    }

    /// <summary>
    /// Individual arrow placement within a level.
    /// Position is in pixel coordinates (free-form, not grid-based).
    /// </summary>
    [Serializable]
    public class ArrowData
    {
        public string id;
        public string type;       // "basic", "double", "rotating", "locked", "portal"
        public string color;      // "red", "blue", "green", etc.
        public Position position;
        public float rotation;    // degrees (0=up, 90=right, 180=down, 270=left)
        public string direction;  // "up", "right", "down", "left"
        public Size size;
        public string portal_pair_id; // only used for portal arrows

        public Direction GetDirection()
        {
            return direction?.ToLower() switch
            {
                "up"    => Direction.Up,
                "right" => Direction.Right,
                "down"  => Direction.Down,
                "left"  => Direction.Left,
                _       => Direction.Right
            };
        }

        public ArrowType GetArrowType()
        {
            return type?.ToLower() switch
            {
                "basic"    => ArrowType.Basic,
                "double"   => ArrowType.Double,
                "rotating" => ArrowType.Rotating,
                "locked"   => ArrowType.Locked,
                "portal"   => ArrowType.Portal,
                _          => ArrowType.Basic
            };
        }

        public ArrowColorType GetColorType()
        {
            return color?.ToLower() switch
            {
                "red"    => ArrowColorType.Red,
                "blue"   => ArrowColorType.Blue,
                "green"  => ArrowColorType.Green,
                "yellow" => ArrowColorType.Yellow,
                "purple" => ArrowColorType.Purple,
                "orange" => ArrowColorType.Orange,
                "cyan"   => ArrowColorType.Cyan,
                _        => ArrowColorType.Red
            };
        }

        /// <summary>
        /// Converts pixel position to Unity world position.
        /// Centers the canvas at origin.
        /// </summary>
        public Vector2 GetWorldPosition()
        {
            float worldX = (position.x - Constants.CanvasWidth / 2f) / 100f;
            float worldY = (position.y - Constants.CanvasHeight / 2f) / 100f;
            return new Vector2(worldX, worldY);
        }
    }

    /// <summary>
    /// Obstacle placement within a level.
    /// </summary>
    [Serializable]
    public class ObstacleData
    {
        public string id;
        public string type;       // "static", "breakable", "moving"
        public Position position;
        public Size size;
        public float rotation;
        public int health;        // for breakable walls (default 2)
        public MovingWallData moving_data; // for moving walls

        public ObstacleType GetObstacleType()
        {
            return type?.ToLower() switch
            {
                "static"    => ObstacleType.Static,
                "breakable" => ObstacleType.Breakable,
                "moving"    => ObstacleType.Moving,
                _           => ObstacleType.Static
            };
        }

        public Vector2 GetWorldPosition()
        {
            float worldX = (position.x - Constants.CanvasWidth / 2f) / 100f;
            float worldY = (position.y - Constants.CanvasHeight / 2f) / 100f;
            return new Vector2(worldX, worldY);
        }

        public Vector2 GetWorldSize()
        {
            return new Vector2(size.w / 100f, size.h / 100f);
        }
    }

    [Serializable]
    public class MovingWallData
    {
        public Position start_pos;
        public Position end_pos;
        public float speed;
        public float pause_duration;
    }

    [Serializable]
    public class Position
    {
        public float x;
        public float y;

        public Position() { }
        public Position(float x, float y) { this.x = x; this.y = y; }

        public Vector2 ToVector2() => new Vector2(x, y);
    }

    [Serializable]
    public class Size
    {
        public float w;
        public float h;

        public Size() { }
        public Size(float w, float h) { this.w = w; this.h = h; }
    }

    /// <summary>
    /// Hint for a single arrow move.
    /// </summary>
    [Serializable]
    public class HintData
    {
        public string arrow_id;
        public string move;
    }

    /// <summary>
    /// One step of the optimal solution.
    /// </summary>
    [Serializable]
    public class SolutionStep
    {
        public string arrow_id;
        public string direction;
        public float distance;
    }

    /// <summary>
    /// Wrapper for deserializing level pack JSON arrays.
    /// </summary>
    [Serializable]
    public class LevelPack
    {
        public List<LevelData> levels;
    }
}
