using System;

namespace CarMatch.Core
{
    /// <summary>
    /// Grid coordinate with (0, 0) at the top-left: X increases right, Y increases down.
    /// </summary>
    public readonly struct GridPos : IEquatable<GridPos>
    {
        public int X { get; }
        public int Y { get; }

        public GridPos(int x, int y)
        {
            X = x;
            Y = y;
        }

        public GridPos Up => new GridPos(X, Y - 1);
        public GridPos Down => new GridPos(X, Y + 1);
        public GridPos Left => new GridPos(X - 1, Y);
        public GridPos Right => new GridPos(X + 1, Y);

        public GridPos Offset(Direction direction)
        {
            switch (direction)
            {
                case Direction.Up: return Up;
                case Direction.Down: return Down;
                case Direction.Left: return Left;
                case Direction.Right: return Right;
                default: return this;
            }
        }

        public bool Equals(GridPos other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPos other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397) ^ Y);
        public override string ToString() => $"({X}, {Y})";

        public static bool operator ==(GridPos left, GridPos right) => left.Equals(right);
        public static bool operator !=(GridPos left, GridPos right) => !left.Equals(right);
    }
}
