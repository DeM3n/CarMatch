using System.Collections.Generic;

namespace CarMatch.Core
{
    public static class PathFinder
    {
        private static readonly Direction[] Directions =
        {
            Direction.Up,
            Direction.Down,
            Direction.Left,
            Direction.Right
        };

        public static bool HasExitPath(BoardState board, GridPos start)
        {
            return TryFindExitPath(board, start, out _);
        }

        public static bool TryFindExitPath(BoardState board, GridPos start, out List<GridPos> path)
        {
            path = null;
            if (board == null || !board.IsInBounds(start))
            {
                return false;
            }

            if (board.IsBorderCell(start))
            {
                path = new List<GridPos> { start };
                return true;
            }

            int width = board.Width;
            int height = board.Height;
            bool[,] visited = new bool[width, height];
            var parent = new Dictionary<GridPos, GridPos>();
            var queue = new Queue<GridPos>();

            visited[start.X, start.Y] = true;
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                GridPos current = queue.Dequeue();

                for (int i = 0; i < Directions.Length; i++)
                {
                    GridPos next = current.Offset(Directions[i]);
                    if (!board.IsInBounds(next) || visited[next.X, next.Y])
                    {
                        continue;
                    }

                    if (board.GetCell(next) != CellType.Empty)
                    {
                        continue;
                    }

                    visited[next.X, next.Y] = true;
                    parent[next] = current;

                    if (board.IsBorderCell(next))
                    {
                        path = ReconstructPath(start, next, parent);
                        return true;
                    }

                    queue.Enqueue(next);
                }
            }

            return false;
        }

        private static List<GridPos> ReconstructPath(
            GridPos start,
            GridPos goal,
            Dictionary<GridPos, GridPos> parent)
        {
            var result = new List<GridPos>();
            GridPos cursor = goal;
            result.Add(cursor);

            while (cursor != start)
            {
                cursor = parent[cursor];
                result.Add(cursor);
            }

            result.Reverse();
            return result;
        }
    }
}
