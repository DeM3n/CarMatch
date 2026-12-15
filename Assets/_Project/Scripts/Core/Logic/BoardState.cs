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
        private readonly HashSet<GridPos> _crates = new HashSet<GridPos>();
        private readonly List<TunnelModel> _tunnels = new List<TunnelModel>();

        private int _nextCarId = 1;

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyCollection<CarModel> BoardCars => _boardCarsByPos.Values;
        public IReadOnlyCollection<GridPos> Walls => _walls;
        public IReadOnlyCollection<GridPos> Crates => _crates;
        public IReadOnlyList<TunnelModel> Tunnels => _tunnels;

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

        public int RemainingCarsOnBoardAndTunnels => _boardCarsByPos.Count + RemainingTunnelCars;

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

            return PathFinder.TryFindExitPath(this, car.Position, out path);
        }

        internal bool TryRemoveCarAndUpdate(
            int carId,
            out CarModel removedCar,
            out List<GridPos> exitPath,
            out List<GridPos> brokenCrates,
            out List<CarModel> spawnedFromTunnels,
            out List<CarModel> revealedMysteryCars)
        {
            removedCar = null;
            exitPath = null;
            brokenCrates = new List<GridPos>();
            spawnedFromTunnels = new List<CarModel>();
            revealedMysteryCars = new List<CarModel>();

            if (!_allCarsById.TryGetValue(carId, out CarModel car) || car.IsInTray || car.IsCleared)
            {
                return false;
            }

            if (!PathFinder.TryFindExitPath(this, car.Position, out exitPath))
            {
                return false;
            }

            GridPos oldPos = car.Position;
            _boardCarsByPos.Remove(oldPos);
            _grid[oldPos.X, oldPos.Y] = CellType.Empty;
            car.IsInTray = true;
            car.IsMovable = false;
            car.IsRevealed = true;
            removedCar = car;

            BreakAdjacentCrates(oldPos, brokenCrates);
            SpawnFromEligibleTunnels(spawnedFromTunnels);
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
                    GridPos pos = new GridPos(levelData.crates[i].x, levelData.crates[i].y);
                    EnsureEmptyForInit(pos);
                    _grid[pos.X, pos.Y] = CellType.Crate;
                    _crates.Add(pos);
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

                    var tunnel = new TunnelModel(i + 1, pos, dir, queueColors);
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

            SpawnFromEligibleTunnels(null);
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

        private void BreakAdjacentCrates(GridPos vacatedPos, List<GridPos> brokenCrates)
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
                    _grid[neighbor.X, neighbor.Y] = CellType.Empty;
                    _crates.Remove(neighbor);
                    brokenCrates.Add(neighbor);
                }
            }
        }

        private void SpawnFromEligibleTunnels(List<CarModel> spawned)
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
                    }
                }
            } while (spawnedAny);
        }

        private void RecalculateMovabilityAndMystery(List<CarModel> newlyRevealed)
        {
            foreach (CarModel car in _boardCarsByPos.Values)
            {
                bool movable = PathFinder.HasExitPath(this, car.Position);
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
