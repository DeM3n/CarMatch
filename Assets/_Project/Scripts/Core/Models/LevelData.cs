using System;
using System.Collections.Generic;

namespace CarMatch.Core
{
    [Serializable]
    public class LevelData
    {
        public int levelId;
        public string levelName;
        public int width;
        public int height;
        public int trayCapacity = 7;
        public List<CarSpawnData> cars = new List<CarSpawnData>();
        public List<CellCoordData> walls = new List<CellCoordData>();
        public List<CrateSpawnData> crates = new List<CrateSpawnData>();
        public List<TunnelSpawnData> tunnels = new List<TunnelSpawnData>();
        public List<ElevatorSpawnData> elevators = new List<ElevatorSpawnData>();
        public List<DarkZoneSpawnData> darkZones = new List<DarkZoneSpawnData>();
        public List<ColorGateSpawnData> colorGates = new List<ColorGateSpawnData>();
    }

    [Serializable]
    public class ColorGateSpawnData
    {
        public int x;
        public int y;
        public string allowedColor;
    }

    [Serializable]
    public class DarkZoneSpawnData
    {
        public int x;
        public int y;
        public int width;
        public int height;
        public List<CellCoordData> cells = new List<CellCoordData>();
        public int switchX;
        public int switchY;
        public bool lockCarsWhileDark = true;

        public List<GridPos> GetResolvedCells()
        {
            return ZoneShapeHelper.ResolveCells(cells, x, y, width, height);
        }
    }

    [Serializable]
    public class ElevatorSpawnData
    {
        public int x;
        public int y;
        public int width;
        public int height;
        public List<CellCoordData> cells = new List<CellCoordData>();
        public List<ElevatorFloorData> floors = new List<ElevatorFloorData>();

        public List<GridPos> GetResolvedCells()
        {
            return ZoneShapeHelper.ResolveCells(cells, x, y, width, height);
        }
    }

    public static class ZoneShapeHelper
    {
        public static List<GridPos> ResolveCells(List<CellCoordData> explicitCells, int x, int y, int width, int height)
        {
            var result = new List<GridPos>();
            if (explicitCells != null && explicitCells.Count > 0)
            {
                for (int i = 0; i < explicitCells.Count; i++)
                {
                    result.Add(new GridPos(explicitCells[i].x, explicitCells[i].y));
                }
                return result;
            }

            if (width > 0 && height > 0)
            {
                for (int dy = 0; dy < height; dy++)
                {
                    for (int dx = 0; dx < width; dx++)
                    {
                        result.Add(new GridPos(x + dx, y + dy));
                    }
                }
            }

            return result;
        }

        public static void ComputeBounds(IReadOnlyList<GridPos> cells, out GridPos origin, out int width, out int height)
        {
            if (cells == null || cells.Count == 0)
            {
                origin = default;
                width = 0;
                height = 0;
                return;
            }

            int minX = cells[0].X;
            int maxX = cells[0].X;
            int minY = cells[0].Y;
            int maxY = cells[0].Y;

            for (int i = 1; i < cells.Count; i++)
            {
                GridPos c = cells[i];
                if (c.X < minX) minX = c.X;
                if (c.X > maxX) maxX = c.X;
                if (c.Y < minY) minY = c.Y;
                if (c.Y > maxY) maxY = c.Y;
            }

            origin = new GridPos(minX, minY);
            width = maxX - minX + 1;
            height = maxY - minY + 1;
        }

        public static bool AreCellsConnected(IReadOnlyList<GridPos> cells)
        {
            if (cells == null || cells.Count == 0)
            {
                return false;
            }

            if (cells.Count == 1)
            {
                return true;
            }

            var cellSet = new HashSet<GridPos>(cells);
            var visited = new HashSet<GridPos>();
            var queue = new Queue<GridPos>();
            queue.Enqueue(cells[0]);
            visited.Add(cells[0]);

            while (queue.Count > 0)
            {
                GridPos current = queue.Dequeue();
                GridPos[] neighbors = { current.Up, current.Down, current.Left, current.Right };
                for (int i = 0; i < neighbors.Length; i++)
                {
                    GridPos next = neighbors[i];
                    if (cellSet.Contains(next) && visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            return visited.Count == cellSet.Count;
        }
    }

    [Serializable]
    public class ElevatorFloorData
    {
        public List<ElevatorCarSpawnData> cars = new List<ElevatorCarSpawnData>();
    }

    [Serializable]
    public class ElevatorCarSpawnData
    {
        public int localX;
        public int localY;
        public string color;
        public bool isMystery;
    }

    [Serializable]
    public class CarSpawnData
    {
        public int x;
        public int y;
        public string color;
        public bool isMystery;
    }

    [Serializable]
    public class CellCoordData
    {
        public int x;
        public int y;
    }

    [Serializable]
    public class CrateSpawnData
    {
        public int x;
        public int y;
        public string hiddenColor;
    }

    [Serializable]
    public class TunnelSpawnData
    {
        public int x;
        public int y;
        public string spawnDirection;
        public bool rotateClockwiseOnSpawn;
        public List<string> queue = new List<string>();
    }
}
