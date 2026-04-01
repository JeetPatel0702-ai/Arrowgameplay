using UnityEngine;

namespace ArrowEscape.Utils
{
    /// <summary>
    /// Extension methods for common Unity types.
    /// </summary>
    public static class Extensions
    {
        // ═══════════════════════════════════════════════════════════
        //  VECTOR2 EXTENSIONS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Returns a unit vector for the given Direction enum.
        /// </summary>
        public static Vector2 ToVector2(this Data.Direction dir)
        {
            return dir switch
            {
                Data.Direction.Up    => Vector2.up,
                Data.Direction.Right => Vector2.right,
                Data.Direction.Down  => Vector2.down,
                Data.Direction.Left  => Vector2.left,
                _ => Vector2.zero
            };
        }

        /// <summary>
        /// Returns the opposite direction.
        /// </summary>
        public static Data.Direction Opposite(this Data.Direction dir)
        {
            return dir switch
            {
                Data.Direction.Up    => Data.Direction.Down,
                Data.Direction.Right => Data.Direction.Left,
                Data.Direction.Down  => Data.Direction.Up,
                Data.Direction.Left  => Data.Direction.Right,
                _ => dir
            };
        }

        /// <summary>
        /// Rotates a direction 90° clockwise.
        /// </summary>
        public static Data.Direction RotateCW(this Data.Direction dir)
        {
            return (Data.Direction)(((int)dir + 1) % 4);
        }

        /// <summary>
        /// Returns rotation angle in degrees for a Direction (0=Up, 90=Right, etc.).
        /// </summary>
        public static float ToAngle(this Data.Direction dir)
        {
            return dir switch
            {
                Data.Direction.Up    => 0f,
                Data.Direction.Right => -90f,
                Data.Direction.Down  => 180f,
                Data.Direction.Left  => 90f,
                _ => 0f
            };
        }

        /// <summary>
        /// Snaps a swipe vector to the nearest cardinal Direction.
        /// </summary>
        public static Data.Direction ToDirection(this Vector2 swipe)
        {
            if (Mathf.Abs(swipe.x) > Mathf.Abs(swipe.y))
                return swipe.x > 0 ? Data.Direction.Right : Data.Direction.Left;
            else
                return swipe.y > 0 ? Data.Direction.Up : Data.Direction.Down;
        }

        // ═══════════════════════════════════════════════════════════
        //  TRANSFORM EXTENSIONS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Resets local position, rotation, and scale.
        /// </summary>
        public static void ResetLocal(this Transform t)
        {
            t.localPosition = Vector3.zero;
            t.localRotation = Quaternion.identity;
            t.localScale    = Vector3.one;
        }

        /// <summary>
        /// Sets only the X component of position.
        /// </summary>
        public static void SetX(this Transform t, float x)
        {
            var pos = t.position;
            pos.x = x;
            t.position = pos;
        }

        /// <summary>
        /// Sets only the Y component of position.
        /// </summary>
        public static void SetY(this Transform t, float y)
        {
            var pos = t.position;
            pos.y = y;
            t.position = pos;
        }

        // ═══════════════════════════════════════════════════════════
        //  COLOR EXTENSIONS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Returns the color with a new alpha value.
        /// </summary>
        public static Color WithAlpha(this Color c, float alpha)
        {
            return new Color(c.r, c.g, c.b, alpha);
        }

        // ═══════════════════════════════════════════════════════════
        //  RECT EXTENSIONS
        // ═══════════════════════════════════════════════════════════

        /// <summary>
        /// Checks if two Rect objects overlap.
        /// </summary>
        public static bool Overlaps(this Rect a, Rect b)
        {
            return a.xMin < b.xMax && a.xMax > b.xMin &&
                   a.yMin < b.yMax && a.yMax > b.yMin;
        }
    }
}
