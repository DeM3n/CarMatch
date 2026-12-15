using System;

namespace CarMatch.Core
{
    public enum CarColor
    {
        Red,
        Blue,
        Green,
        Yellow,
        Purple,
        Orange
    }

    public static class CarColorParser
    {
        public static bool TryParse(string value, out CarColor color)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                color = default;
                return false;
            }

            return Enum.TryParse(value.Trim(), ignoreCase: true, out color) && Enum.IsDefined(typeof(CarColor), color);
        }
    }
}
