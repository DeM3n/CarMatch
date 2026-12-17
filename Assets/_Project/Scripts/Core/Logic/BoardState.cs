using System;
using System.Collections.Generic;

namespace CarMatch.Core
{
    public class BoardState
    {
        private static readonly Direction[] OrthogonalDirections =
        {
            Direction.Up,
            Direction.Down,
            Direction.Left,
            Direction.Right
        };

        private readonly CellType[,] _grid;
        private readonly Dictionary<int, CarModel> _allCarsById = new Dictionary<int, CarModel>();
        private readonly Dictionary<GridPos, CarModel> _boardCarsByPos = new Dictionary<GridPos, CarModel>();
        private readonly HashSet<GridPos> _walls = new HashSet<GridPos>();
        private readonly Dictionary<GridPos, CarColor?> _crates = new Dictionary<GridPos, CarColor?>();
        private readonly List<TunnelModel> _tunnels = new List<TunnelModel>();
        private readonly List<ElevatorModel> _elevators = new List<ElevatorModel>();
        private readonly List<DarkZoneModel> _darkZones = new List<DarkZoneModel>();
        private readonly Dictionary<GridPos, ColorGateModel> _colorGates = new Dictionary<GridPos, ColorGateModel>();

        private int _nextCarId = 1;

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyCollection<CarModel> BoardCars => _boardCarsByPos.Values;
        public IReadOnlyCollection<GridPos> Walls => _walls;
        public IReadOnlyCollection<GridPos> Crates => _crates.Keys;
        public IReadOnlyList<TunnelModel> Tunnels => _tunnels;
        public IReadOnlyList<ElevatorModel> Elevators => _elevators;
        public IReadOnlyList<DarkZoneModel> DarkZones => _darkZones;
        public IReadOnlyCollection<ColorGateModel> ColorGates => _colorGates.Values;

        public int RemainingTunnelCars
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _tunnels.Count; i++)
                {
                    total += _tunnels[i].RemainingCount;
                }
                return total;
            }
        }

        public int RemainingElevatorCars
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _elevators.Count; i++)
                {
                    total += _elevators[i].RemainingCarCount;
                }
                return total;
            }
        }

        public int RemainingCrateCars
        {
            get
            {
                int total = 0;
                foreach (CarColor? hidden in _crates.Values)
                {
                    if (hidden.HasValue)
                    {
                        total++;
                    }
                }
                return total;
            }
        }

        public int RemainingCarsOnBoardAndTunnels => _boardCarsByPos.Count + RemainingTunnelCars;
        public int RemainingCarsOutsideTray => _boardCarsByPos.Count + RemainingTunnelCars + RemainingElevatorCars + RemainingCrateCars;

        public bool HasAnyMovableCar
        {
            get
            {
                foreach (CarModel car in _boardCarsByPos.Values)
                {
                    if (car.IsMovable)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public BoardState(LevelData levelData)
        {
            if (levelData == null)
            {
                throw new ArgumentNullException(nameof(levelData));
            }

            if (levelData.width <= 0 || levelData.height <= 0)
            {
                throw new ArgumentException("Level dimensions must be positive.");
            }

            Width = levelData.width;
            Height = levelData.height;
            _grid = new CellType[Width, Height];

            LoadLevel(levelData);
        }

        public bool IsInBounds(GridPos pos)
        {
            return pos.X >= 0 && pos.X < Width && pos.Y >= 0 && pos.Y < Height;
        }

        public bool IsBorderCell(GridPos pos)
        {
            return pos.X == 0 || pos.X == Width - 1 || pos.Y == 0 || pos.Y == Height - 1;
        }

        /// <summary>
        /// Only the bottom edge (facing the Holding Tray) is an open exit; Top, Left, and Right are closed walls.
        /// </summary>
        public bool IsExitCell(GridPos pos)
        {
            return pos.Y == Height - 1;
        }

        public CellType GetCell(GridPos pos)
        {
            if (!IsInBounds(pos))
            {
                throw new ArgumentOutOfRangeException(nameof(pos), $"Position {pos} is out of bounds.");
            }

            return _grid[pos.X, pos.Y];
        }

        public bool TryGetCarById(int carId, out CarModel car)
        {
            return _allCarsById.TryGetValue(carId, out car);
        }

        public bool TryGetBoardCarAt(GridPos pos, out CarModel car)
        {
            return _boardCarsByPos.TryGetValue(pos, out car);
        }

        public bool TryGetColorGateAt(GridPos pos, out ColorGateModel gate)
        {
            return _colorGates.TryGetValue(pos, out gate);
        }

        public bool CrateHasHiddenCar(GridPos pos)
        {
            return _crates.TryGetValue(pos, out CarColor? color) && color.HasValue;
        }

        public bool TryGetExitPath(int carId, out List<GridPos> path)
        {
            path = null;
            if (!_allCarsById.TryGetValue(carId, out CarModel car) || car.IsInTray || car.IsCleared)
            {
                return false;
            }

            if (!_boardCarsByPos.TryGetValue(car.Position, out CarModel boardCar) || boardCar.Id != carId)
            {
                return false;
            }

            if (IsLockedByDarkZone(car.Position))
            {
                return false;
            }

            return PathFinder.TryFindExitPath(this, car.Position, out path, car.Color);
        }

        internal bool TryRemoveCarAndUpdate(
            int carId,
            out CarModel removedCar,
            out List<GridPos> exitPath,
            out List<GridPos> brokenCrates,
            out List<CarModel> spawnedFromCrates,
            out List<CarModel> spawnedFromTunnels,
            out List<TunnelRotationResult> rotatedTunnels,
            out List<ElevatorTriggerResult> triggeredElevators,
            out List<DarkZoneLitResult> litDarkZones,
            out List<CarModel> revealedMysteryCars)
        {
            removedCar = null;
            exitPath = null;
            brokenCrates = new List<GridPos>();
            spawnedFromCrates = new List<CarModel>();
            spawnedFromTunnels = new List<CarModel>();
            rotatedTunnels = new List<TunnelRotationResult>();
            triggeredElevators = new List<ElevatorTriggerResult>();
            litDarkZones = new List<DarkZoneLitResult>();
            revealedMysteryCars = new List<CarModel>();

            if (!_allCarsById.TryGetValue(carId, out CarModel car) || car.IsInTray || car.IsCleared)
            {
                return false;
            }

            if (IsLockedByDarkZone(car.Position))
            {
                return false;
            }

            if (!PathFinder.TryFindExitPath(this, car.Position, out exitPath, car.Color))
            {
                return false;
            }

            GridPos oldPos = car.Position;
            _boardCarsByPos.Remove(oldPos);
            _grid[oldPos.X, oldPos.Y] = CellType.Empty;
            car.IsInTray = true;
            car.IsMovable = false;
            car.IsHiddenByDarkZone = false;
            car.IsRevealed = true;
            removedCar = car;

            BreakAdjacentCrates(oldPos, brokenCrates, spawnedFromCrates);
            SpawnFromEligibleTunnels(spawnedFromTunnels, rotatedTunnels);
            TriggerClearedElevators(triggeredElevators);
            UpdateDarkZoneLighting(litDarkZones);
            RecalculateMovabilityAndMystery(revealedMysteryCars);

            return true;
        }

        internal void MarkCarCleared(int carId)
        {
            if (_allCarsById.TryGetValue(carId, out CarModel car))
            {
                car.IsInTray = false;
                car.IsCleared = true;
            }
        }

        private void LoadLevel(LevelData levelData)
        {
            if (levelData.walls != null)
            {
                for (int i = 0; i < levelData.walls.Count; i++)
                {
                    GridPos pos = new GridPos(levelData.walls[i].x, levelData.walls[i].y);
                    EnsureEmptyForInit(pos);
                    _grid[pos.X, pos.Y] = CellType.Wall;
                    _walls.Add(pos);
                }
            }

            if (levelData.crates != null)
            {
                for (int i = 0; i < levelData.crates.Count; i++)
                {
                    CrateSpawnData crateData = levelData.crates[i];
                    GridPos pos = new GridPos(crateData.x, crateData.y);
                    EnsureEmptyForInit(pos);

                    CarColor? hiddenColor = null;
                    if (!string.IsNullOrWhiteSpace(crateData.hiddenColor))
                    {
                        if (!CarColorParser.TryParse(crateData.hiddenColor, out CarColor parsed))
                        {
                            throw new ArgumentException($"Invalid crate hiddenColor '{crateData.hiddenColor}' at {pos}.");
                        }
                        hiddenColor = parsed;
                    }

                    _grid[pos.X, pos.Y] = CellType.Crate;
                    _crates[pos] = hiddenColor;
                }
            }

            if (levelData.colorGates != null)
            {
                for (int i = 0; i < levelData.colorGates.Count; i++)
                {
                    ColorGateSpawnData data = levelData.colorGates[i];
                    GridPos pos = new GridPos(data.x, data.y);
                    EnsureEmptyForInit(pos);

                    if (!CarColorParser.TryParse(data.allowedColor, out CarColor allowedColor))
                    {
                        throw new ArgumentException($"Invalid colorGate allowedColor '{data.allowedColor}' at {pos}.");
                    }

                    _grid[pos.X, pos.Y] = CellType.ColorGate;
                    _colorGates[pos] = new ColorGateModel(pos, allowedColor);
                }
            }

            if (levelData.tunnels != null)
            {
                for (int i = 0; i < levelData.tunnels.Count; i++)
                {
                    TunnelSpawnData data = levelData.tunnels[i];
                    GridPos pos = new GridPos(data.x, data.y);
                    EnsureEmptyForInit(pos);

                    if (!DirectionParser.TryParse(data.spawnDirection, out Direction dir))
                    {
                        throw new ArgumentException($"Invalid tunnel spawnDirection '{data.spawnDirection}' at {pos}.");
                    }

                    var queueColors = new List<CarColor>();
                    if (data.queue != null)
                    {
                        for (int q = 0; q < data.queue.Count; q++)
                        {
                            if (!CarColorParser.TryParse(data.queue[q], out CarColor color))
                            {
                                throw new ArgumentException($"Invalid tunnel queue color '{data.queue[q]}' at {pos}.");
                            }
                            queueColors.Add(color);
                        }
                    }

                    var tunnel = new TunnelModel(i + 1, pos, dir, queueColors, data.rotateClockwiseOnSpawn);
                    if (!IsInBounds(tunnel.SpawnCell))
                    {
                        throw new ArgumentException($"Tunnel at {pos} has out-of-bounds spawn cell {tunnel.SpawnCell}.");
                    }

                    _grid[pos.X, pos.Y] = CellType.Tunnel;
                    _tunnels.Add(tunnel);
                }
            }

            if (levelData.cars != null)
            {
                for (int i = 0; i < levelData.cars.Count; i++)
                {
                    CarSpawnData data = levelData.cars[i];
                    GridPos pos = new GridPos(data.x, data.y);
                    EnsureEmptyForInit(pos);

                    if (!CarColorParser.TryParse(data.color, out CarColor color))
                    {
                        throw new ArgumentException($"Invalid car color '{data.color}' at {pos}.");
                    }

                    SpawnCar(pos, color, data.isMystery);
                }
            }

            if (levelData.elevators != null)
            {
                for (int i = 0; i < levelData.elevators.Count; i++)
                {
                    ElevatorSpawnData data = levelData.elevators[i];
                    List<GridPos> cells = data.GetResolvedCells();
                    if (cells.Count == 0)
                    {
                        throw new ArgumentOutOfRangeException(
                            nameof(levelData),
                            $"Elevator {i + 1} has no cells.");
                    }

                    for (int c = 0; c < cells.Count; c++)
                    {
                        if (!IsInBounds(cells[c]))
                        {
                            throw new ArgumentOutOfRangeException(
                                nameof(levelData),
                                $"Elevator {i + 1} cell {cells[c]} is out of bounds.");
                        }
                    }

                    ZoneShapeHelper.ComputeBounds(cells, out GridPos origin, out _, out _);

                    var parsedFloors = new List<List<ElevatorCarSpec>>();
                    if (data.floors != null)
                    {
                        for (int f = 0; f < data.floors.Count; f++)
                        {
                            ElevatorFloorData floorData = data.floors[f];
                            var floorSpecs = new List<ElevatorCarSpec>();
                            if (floorData?.cars != null)
                            {
                                for (int c = 0; c < floorData.cars.Count; c++)
                                {
                                    ElevatorCarSpawnData carData = floorData.cars[c];
                                    if (!CarColorParser.TryParse(carData.color, out CarColor color))
                                    {
                                        throw new ArgumentException(
                                            $"Invalid elevator car color '{carData.color}' in elevator {i + 1} floor {f}.");
                                    }

                                    GridPos worldPos = new GridPos(origin.X + carData.localX, origin.Y + carData.localY);
                                    floorSpecs.Add(new ElevatorCarSpec(worldPos, color, carData.isMystery));
                                }
                            }
                            parsedFloors.Add(floorSpecs);
                        }
                    }

                    _elevators.Add(new ElevatorModel(i + 1, cells, parsedFloors));
                }
            }

            if (levelData.darkZones != null)
            {
                for (int i = 0; i < levelData.darkZones.Count; i++)
                {
                    DarkZoneSpawnData data = levelData.darkZones[i];
                    List<GridPos> cells = data.GetResolvedCells();
                    GridPos switchPos = new GridPos(data.switchX, data.switchY);
                    if (cells.Count == 0 || !IsInBounds(switchPos))
                    {
                        throw new ArgumentOutOfRangeException(
                            nameof(levelData),
                            $"DarkZone {i + 1} has no cells or switch {switchPos} is out of bounds.");
                    }

                    for (int c = 0; c < cells.Count; c++)
                    {
                        if (!IsInBounds(cells[c]))
                        {
                            throw new ArgumentOutOfRangeException(
                                nameof(levelData),
                                $"DarkZone {i + 1} cell {cells[c]} is out of bounds.");
                        }
                    }

                    _darkZones.Add(new DarkZoneModel(
                        i + 1,
                        cells,
                        switchPos,
                        data.lockCarsWhileDark));
                }
            }

            SpawnFromEligibleTunnels(null, null);
            TriggerClearedElevators(null);
            UpdateDarkZoneLighting(null);
            RecalculateMovabilityAndMystery(null);
        }

        private void EnsureEmptyForInit(GridPos pos)
        {
            if (!IsInBounds(pos))
            {
                throw new ArgumentOutOfRangeException(nameof(pos), $"Entity position {pos} is out of bounds.");
            }

            if (_grid[pos.X, pos.Y] != CellType.Empty)
            {
                throw new ArgumentException($"Overlapping entity at {pos}.");
            }
        }

        private CarModel SpawnCar(GridPos pos, CarColor color, bool isMystery)
        {
            var car = new CarModel(_nextCarId++, pos, color, isMystery);
            _allCarsById[car.Id] = car;
            _boardCarsByPos[pos] = car;
            _grid[pos.X, pos.Y] = CellType.Car;
            return car;
        }

        private void BreakAdjacentCrates(GridPos vacatedPos, List<GridPos> brokenCrates, List<CarModel> spawnedFromCrates)
        {
            for (int i = 0; i < OrthogonalDirections.Length; i++)
            {
                GridPos neighbor = vacatedPos.Offset(OrthogonalDirections[i]);
                if (!IsInBounds(neighbor))
                {
                    continue;
                }

                if (_grid[neighbor.X, neighbor.Y] == CellType.Crate)
                {
                    _crates.TryGetValue(neighbor, out CarColor? hiddenColor);
                    _crates.Remove(neighbor);
                    brokenCrates.Add(neighbor);

                    if (hiddenColor.HasValue)
                    {
                        CarModel spawnedCar = SpawnCar(neighbor, hiddenColor.Value, isMystery: false);
                        spawnedFromCrates.Add(spawnedCar);
                    }
                    else
                    {
                        _grid[neighbor.X, neighbor.Y] = CellType.Empty;
                    }
                }
            }
        }

        private void SpawnFromEligibleTunnels(List<CarModel> spawned, List<TunnelRotationResult> rotated)
        {
            bool spawnedAny;
            do
            {
                spawnedAny = false;
                for (int i = 0; i < _tunnels.Count; i++)
                {
                    TunnelModel tunnel = _tunnels[i];
                    if (tunnel.RemainingCount <= 0)
                    {
                        continue;
                    }

                    if (!IsInBounds(tunnel.SpawnCell) || _grid[tunnel.SpawnCell.X, tunnel.SpawnCell.Y] != CellType.Empty)
                    {
                        continue;
                    }

                    if (tunnel.TryDequeue(out CarColor nextColor))
                    {
                        CarModel spawnedCar = SpawnCar(tunnel.SpawnCell, nextColor, isMystery: false);
                        spawned?.Add(spawnedCar);
                        spawnedAny = true;

                        if (tunnel.RotateClockwiseOnSpawn)
                        {
                            Direction prevDir = tunnel.SpawnDirection;
                            Direction nextDir = FindNextValidClockwiseDirection(tunnel);
                            if (nextDir != prevDir)
                            {
                                tunnel.SetSpawnDirection(nextDir);
                                rotated?.Add(new TunnelRotationResult(tunnel.Id, prevDir, nextDir));
                            }
                        }
                    }
                }
            } while (spawnedAny);
        }

        private Direction FindNextValidClockwiseDirection(TunnelModel tunnel)
        {
            Direction candidate = tunnel.SpawnDirection;
            for (int step = 0; step < 4; step++)
            {
                candidate = candidate.RotateClockwise();
                GridPos cell = tunnel.Position.Offset(candidate);
                if (IsValidTunnelSpawnTarget(cell))
                {
                    return candidate;
                }
            }

            return tunnel.SpawnDirection;
        }

        private bool IsValidTunnelSpawnTarget(GridPos cell)
        {
            if (!IsInBounds(cell))
            {
                return false;
            }

            CellType type = _grid[cell.X, cell.Y];
            if (type == CellType.Wall || type == CellType.Tunnel || type == CellType.ColorGate)
            {
                return false;
            }

            for (int i = 0; i < _elevators.Count; i++)
            {
                if (_elevators[i].Contains(cell))
                {
                    return false;
                }
            }

            return true;
        }

        private void TriggerClearedElevators(List<ElevatorTriggerResult> triggered)
        {
            for (int i = 0; i < _elevators.Count; i++)
            {
                ElevatorModel elevator = _elevators[i];
                while (elevator.RemainingFloors > 0 && IsElevatorZoneEmpty(elevator))
                {
                    if (!elevator.TryDequeueFloor(out List<ElevatorCarSpec> floorCars))
                    {
                        break;
                    }

                    var spawnedCars = new List<CarModel>(floorCars.Count);
                    for (int c = 0; c < floorCars.Count; c++)
                    {
                        ElevatorCarSpec spec = floorCars[c];
                        if (IsInBounds(spec.WorldPos) && _grid[spec.WorldPos.X, spec.WorldPos.Y] == CellType.Empty)
                        {
                            spawnedCars.Add(SpawnCar(spec.WorldPos, spec.Color, spec.IsMystery));
                        }
                    }

                    triggered?.Add(new ElevatorTriggerResult(elevator.Id, elevator.RemainingFloors, spawnedCars));
                }
            }
        }

        private bool IsElevatorZoneEmpty(ElevatorModel elevator)
        {
            for (int i = 0; i < elevator.Cells.Count; i++)
            {
                GridPos cell = elevator.Cells[i];
                if (_grid[cell.X, cell.Y] != CellType.Empty)
                {
                    return false;
                }
            }

            return true;
        }

        private void UpdateDarkZoneLighting(List<DarkZoneLitResult> litZones)
        {
            for (int i = 0; i < _darkZones.Count; i++)
            {
                DarkZoneModel zone = _darkZones[i];
                if (zone.IsLit)
                {
                    continue;
                }

                if (_grid[zone.SwitchPos.X, zone.SwitchPos.Y] == CellType.Empty)
                {
                    zone.IsLit = true;
                    var revealedCars = new List<CarModel>();
                    foreach (CarModel car in _boardCarsByPos.Values)
                    {
                        if (zone.Contains(car.Position))
                        {
                            car.IsHiddenByDarkZone = false;
                            revealedCars.Add(car);
                        }
                    }

                    litZones?.Add(new DarkZoneLitResult(zone.Id, revealedCars));
                }
            }
        }

        private bool IsInUnlitDarkZone(GridPos pos, out bool isLocked)
        {
            isLocked = false;
            bool inDark = false;
            for (int i = 0; i < _darkZones.Count; i++)
            {
                DarkZoneModel zone = _darkZones[i];
                if (!zone.IsLit && zone.Contains(pos))
                {
                    inDark = true;
                    if (zone.LockCarsWhileDark)
                    {
                        isLocked = true;
                    }
                }
            }

            return inDark;
        }

        private bool IsLockedByDarkZone(GridPos pos)
        {
            IsInUnlitDarkZone(pos, out bool isLocked);
            return isLocked;
        }

        private void RecalculateMovabilityAndMystery(List<CarModel> newlyRevealed)
        {
            foreach (CarModel car in _boardCarsByPos.Values)
            {
                bool inUnlitDark = IsInUnlitDarkZone(car.Position, out bool lockedByDark);
                car.IsHiddenByDarkZone = inUnlitDark;

                if (lockedByDark)
                {
                    car.IsMovable = false;
                    continue;
                }

                bool movable = PathFinder.HasExitPath(this, car.Position, car.Color);
                car.IsMovable = movable;

                if (movable && car.IsMystery && !car.IsRevealed)
                {
                    car.IsRevealed = true;
                    newlyRevealed?.Add(car);
                }
            }
        }
    }
}
