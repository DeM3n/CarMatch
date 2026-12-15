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
