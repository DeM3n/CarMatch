using System;

namespace CarMatch.Core
{
    public enum Direction
    {
        Up,
        Down,
        Left,
        Right
    }

    public static class DirectionParser
    {
        public static Direction RotateClockwise(this Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return Direction.Right;
                case Direction.Right: return Direction.Down;
                case Direction.Down: return Direction.Left;
                case Direction.Left: return Direction.Up;
                default: return direction;
            }
        }

        public static bool TryParse(string value, out Direction direction)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                direction = default;
                return false;
            }

            return Enum.TryParse(value.Trim(), ignoreCase: true, out direction) && Enum.IsDefined(typeof(Direction), direction);
        }
    }
}
