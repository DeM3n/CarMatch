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
                    CrateSpawnData crate = level.crates[i];
                    GridPos pos = new GridPos(crate.x, crate.y);
                    ValidatePosition(pos, level.width, level.height, CellType.Crate, occupied, result);

                    if (!string.IsNullOrWhiteSpace(crate.hiddenColor))
                    {
                        if (!CarColorParser.TryParse(crate.hiddenColor, out CarColor hiddenColor))
                        {
                            result.Errors.Add($"Crate at {pos} has invalid hiddenColor '{crate.hiddenColor}'.");
                        }
                        else
                        {
                            IncrementColor(colorCounts, hiddenColor);
                            totalCars++;
                        }
                    }
                }
            }

            if (level.colorGates != null)
            {
                for (int i = 0; i < level.colorGates.Count; i++)
                {
                    ColorGateSpawnData gate = level.colorGates[i];
                    GridPos pos = new GridPos(gate.x, gate.y);
                    ValidatePosition(pos, level.width, level.height, CellType.ColorGate, occupied, result);

                    if (!CarColorParser.TryParse(gate.allowedColor, out _))
                    {
                        result.Errors.Add($"ColorGate at {pos} has invalid allowedColor '{gate.allowedColor}'.");
                    }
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

            var elevatorCells = new HashSet<GridPos>();
            if (level.elevators != null)
            {
                for (int i = 0; i < level.elevators.Count; i++)
                {
                    ElevatorSpawnData elevator = level.elevators[i];
                    if (elevator.width < 1 || elevator.height < 1)
                    {
                        result.Errors.Add(
                            $"Elevator {i + 1} at ({elevator.x}, {elevator.y}) has invalid size {elevator.width}x{elevator.height}.");
                        continue;
                    }

                    bool boundsValid = true;
                    for (int dy = 0; dy < elevator.height; dy++)
                    {
                        for (int dx = 0; dx < elevator.width; dx++)
                        {
                            GridPos cell = new GridPos(elevator.x + dx, elevator.y + dy);
                            if (!IsInBounds(cell, level.width, level.height))
                            {
                                result.Errors.Add($"Elevator {i + 1} cell {cell} is out of bounds.");
                                boundsValid = false;
                                continue;
                            }

                            if (!elevatorCells.Add(cell))
                            {
                                result.Errors.Add($"Elevator {i + 1} overlaps another elevator at {cell}.");
                            }

                            if (occupied.TryGetValue(cell, out CellType occupant)
                                && (occupant == CellType.Wall || occupant == CellType.Crate || occupant == CellType.Tunnel || occupant == CellType.ColorGate))
                            {
                                result.Errors.Add(
                                    $"Elevator {i + 1} cell {cell} cannot contain {occupant}.");
                            }
                        }
                    }

                    if (!boundsValid)
                    {
                        continue;
                    }

                    if (elevator.floors == null || elevator.floors.Count == 0)
                    {
                        result.Warnings.Add($"Elevator {i + 1} at ({elevator.x}, {elevator.y}) has no underground floors.");
                    }
                    else
                    {
                        for (int f = 0; f < elevator.floors.Count; f++)
                        {
                            ElevatorFloorData floor = elevator.floors[f];
                            if (floor?.cars == null || floor.cars.Count == 0)
                            {
                                result.Errors.Add($"Elevator {i + 1} floor {f} has no cars.");
                                continue;
                            }

                            var floorPositions = new HashSet<GridPos>();
                            for (int c = 0; c < floor.cars.Count; c++)
                            {
                                ElevatorCarSpawnData car = floor.cars[c];
                                if (car.localX < 0 || car.localX >= elevator.width
                                    || car.localY < 0 || car.localY >= elevator.height)
                                {
                                    result.Errors.Add(
                                        $"Elevator {i + 1} floor {f} car at local ({car.localX}, {car.localY}) is outside {elevator.width}x{elevator.height}.");
                                    continue;
                                }

                                GridPos localPos = new GridPos(car.localX, car.localY);
                                if (!floorPositions.Add(localPos))
                                {
                                    result.Errors.Add(
                                        $"Elevator {i + 1} floor {f} has duplicate car at local {localPos}.");
                                }

                                if (!CarColorParser.TryParse(car.color, out CarColor color))
                                {
                                    result.Errors.Add(
                                        $"Elevator {i + 1} floor {f} has invalid color '{car.color}'.");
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
            }

            if (level.darkZones != null)
            {
                var darkCells = new HashSet<GridPos>();
                for (int i = 0; i < level.darkZones.Count; i++)
                {
                    DarkZoneSpawnData zone = level.darkZones[i];
                    if (zone.width < 1 || zone.height < 1)
                    {
                        result.Errors.Add(
                            $"DarkZone {i + 1} at ({zone.x}, {zone.y}) has invalid size {zone.width}x{zone.height}.");
                        continue;
                    }

                    bool boundsValid = true;
                    for (int dy = 0; dy < zone.height; dy++)
                    {
                        for (int dx = 0; dx < zone.width; dx++)
                        {
                            GridPos cell = new GridPos(zone.x + dx, zone.y + dy);
                            if (!IsInBounds(cell, level.width, level.height))
                            {
                                result.Errors.Add($"DarkZone {i + 1} cell {cell} is out of bounds.");
                                boundsValid = false;
                                continue;
                            }

                            if (!darkCells.Add(cell))
                            {
                                result.Errors.Add($"DarkZone {i + 1} overlaps another dark zone at {cell}.");
                            }
                        }
                    }

                    GridPos switchPos = new GridPos(zone.switchX, zone.switchY);
                    if (!IsInBounds(switchPos, level.width, level.height))
                    {
                        result.Errors.Add($"DarkZone {i + 1} switch {switchPos} is out of bounds.");
                    }
                    else
                    {
                        if (occupied.TryGetValue(switchPos, out CellType switchOccupant)
                            && (switchOccupant == CellType.Wall || switchOccupant == CellType.Tunnel || switchOccupant == CellType.ColorGate))
                        {
                            result.Errors.Add(
                                $"DarkZone {i + 1} switch {switchPos} cannot be on permanent obstacle {switchOccupant}.");
                        }

                        if (boundsValid && zone.lockCarsWhileDark
                            && switchPos.X >= zone.x && switchPos.X < zone.x + zone.width
                            && switchPos.Y >= zone.y && switchPos.Y < zone.y + zone.height)
                        {
                            result.Errors.Add(
                                $"DarkZone {i + 1} has lockCarsWhileDark=true so its switch {switchPos} cannot be inside itself.");
                        }
                    }
                }
            }

            for (int i = 0; i < parsedTunnels.Count; i++)
            {
                (GridPos pos, GridPos spawnCell) = parsedTunnels[i];
                if (occupied.TryGetValue(spawnCell, out CellType occupant)
                    && (occupant == CellType.Wall || occupant == CellType.Tunnel || occupant == CellType.ColorGate))
                {
                    result.Errors.Add($"Tunnel at {pos} points to permanently blocked cell {spawnCell} ({occupant}).");
                }

                if (elevatorCells.Contains(spawnCell))
                {
                    result.Errors.Add($"Tunnel at {pos} spawnCell {spawnCell} cannot overlap an elevator zone.");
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
