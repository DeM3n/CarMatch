using System.Collections.Generic;

namespace CarMatch.Core
{
    public class LevelValidationResult
    {
        public bool IsValid => Errors.Count == 0;
        public List<string> Errors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();
    }

    public static class LevelValidator
    {
        public static LevelValidationResult Validate(LevelData level)
        {
            var result = new LevelValidationResult();

            if (level == null)
            {
                result.Errors.Add("LevelData is null.");
                return result;
            }

            if (level.levelId <= 0)
            {
                result.Errors.Add($"levelId must be positive (got {level.levelId}).");
            }

            if (string.IsNullOrWhiteSpace(level.levelName))
            {
                result.Warnings.Add($"Level {level.levelId} has an empty levelName.");
            }

            if (level.width < 2 || level.height < 2)
            {
                result.Errors.Add($"Grid dimensions must be at least 2x2 (got {level.width}x{level.height}).");
                return result;
            }

            if (level.trayCapacity < TrayController.MatchCount)
            {
                result.Errors.Add($"trayCapacity must be at least {TrayController.MatchCount} (got {level.trayCapacity}).");
            }

            var occupied = new Dictionary<GridPos, CellType>();
            var colorCounts = new Dictionary<CarColor, int>();
            int totalCars = 0;

            if (level.walls != null)
            {
                for (int i = 0; i < level.walls.Count; i++)
                {
                    CellCoordData wall = level.walls[i];
                    GridPos pos = new GridPos(wall.x, wall.y);
                    ValidatePosition(pos, level.width, level.height, CellType.Wall, occupied, result);
                }
            }

            if (level.crates != null)
            {
                for (int i = 0; i < level.crates.Count; i++)
                {
                    CellCoordData crate = level.crates[i];
                    GridPos pos = new GridPos(crate.x, crate.y);
                    ValidatePosition(pos, level.width, level.height, CellType.Crate, occupied, result);
                }
            }

            var parsedTunnels = new List<(GridPos pos, GridPos spawnCell)>();
            if (level.tunnels != null)
            {
                for (int i = 0; i < level.tunnels.Count; i++)
                {
                    TunnelSpawnData tunnel = level.tunnels[i];
                    GridPos pos = new GridPos(tunnel.x, tunnel.y);
                    ValidatePosition(pos, level.width, level.height, CellType.Tunnel, occupied, result);

                    if (!DirectionParser.TryParse(tunnel.spawnDirection, out Direction dir))
                    {
                        result.Errors.Add($"Tunnel at {pos} has invalid spawnDirection '{tunnel.spawnDirection}'.");
                    }
                    else
                    {
                        GridPos spawnCell = pos.Offset(dir);
                        if (!IsInBounds(spawnCell, level.width, level.height))
                        {
                            result.Errors.Add($"Tunnel at {pos} has out-of-bounds spawnCell {spawnCell}.");
                        }
                        else
                        {
                            parsedTunnels.Add((pos, spawnCell));
                        }
                    }

                    if (tunnel.queue == null || tunnel.queue.Count == 0)
                    {
                        result.Warnings.Add($"Tunnel at {pos} has an empty queue.");
                    }
                    else
                    {
                        for (int q = 0; q < tunnel.queue.Count; q++)
                        {
                            if (!CarColorParser.TryParse(tunnel.queue[q], out CarColor color))
                            {
                                result.Errors.Add($"Tunnel at {pos} has invalid color '{tunnel.queue[q]}' at queue index {q}.");
                            }
                            else
                            {
                                IncrementColor(colorCounts, color);
                                totalCars++;
                            }
                        }
                    }
                }
            }

            if (level.cars != null)
            {
                for (int i = 0; i < level.cars.Count; i++)
                {
                    CarSpawnData car = level.cars[i];
                    GridPos pos = new GridPos(car.x, car.y);
                    ValidatePosition(pos, level.width, level.height, CellType.Car, occupied, result);

                    if (!CarColorParser.TryParse(car.color, out CarColor color))
                    {
                        result.Errors.Add($"Car at {pos} has invalid color '{car.color}'.");
                    }
                    else
                    {
                        IncrementColor(colorCounts, color);
                        totalCars++;
                    }
                }
            }

            for (int i = 0; i < parsedTunnels.Count; i++)
            {
                (GridPos pos, GridPos spawnCell) = parsedTunnels[i];
                if (occupied.TryGetValue(spawnCell, out CellType occupant)
                    && (occupant == CellType.Wall || occupant == CellType.Tunnel))
                {
                    result.Errors.Add($"Tunnel at {pos} points to permanently blocked cell {spawnCell} ({occupant}).");
                }
            }

            if (totalCars == 0)
            {
                result.Errors.Add("Level must contain at least 3 cars.");
            }

            foreach (KeyValuePair<CarColor, int> entry in colorCounts)
            {
                if (entry.Value % TrayController.MatchCount != 0)
                {
                    result.Errors.Add(
                        $"Color {entry.Key} has {entry.Value} cars (must be divisible by {TrayController.MatchCount}).");
                }
            }

            if (result.IsValid)
            {
                var board = new BoardState(level);
                if (!board.HasAnyMovableCar)
                {
                    result.Errors.Add("Level starts in a deadlock: no car has an initial exit path.");
                }
            }

            return result;
        }

        private static void ValidatePosition(
            GridPos pos,
            int width,
            int height,
            CellType type,
            Dictionary<GridPos, CellType> occupied,
            LevelValidationResult result)
        {
            if (!IsInBounds(pos, width, height))
            {
                result.Errors.Add($"{type} at {pos} is out of bounds for {width}x{height} grid.");
                return;
            }

            if (occupied.TryGetValue(pos, out CellType existing))
            {
                result.Errors.Add($"Duplicate entity at {pos}: {type} overlaps {existing}.");
                return;
            }

            occupied[pos] = type;
        }

        private static bool IsInBounds(GridPos pos, int width, int height)
        {
            return pos.X >= 0 && pos.X < width && pos.Y >= 0 && pos.Y < height;
        }

        private static void IncrementColor(Dictionary<CarColor, int> counts, CarColor color)
        {
            counts.TryGetValue(color, out int current);
            counts[color] = current + 1;
        }
    }
}
