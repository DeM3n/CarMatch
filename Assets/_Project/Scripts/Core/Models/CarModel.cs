using System.Collections.Generic;

namespace CarMatch.Core
{
    public class CarModel
    {
        public int Id { get; }
        public GridPos Position { get; internal set; }
        public CarColor Color { get; }
        public bool IsMystery { get; }
        public bool IsRevealed { get; internal set; }
        public bool IsHiddenByDarkZone { get; internal set; }
        public bool IsMovable { get; internal set; }
        public bool IsInTray { get; internal set; }
        public bool IsCleared { get; internal set; }

        public bool IsColorVisible => !IsHiddenByDarkZone && (!IsMystery || IsRevealed || IsInTray);

        public CarModel(int id, GridPos position, CarColor color, bool isMystery)
        {
            Id = id;
            Position = position;
            Color = color;
            IsMystery = isMystery;
            IsRevealed = !isMystery;
        }
    }

    public class TunnelModel
    {
        private readonly Queue<CarColor> _queue;

        public int Id { get; }
        public GridPos Position { get; }
        public Direction SpawnDirection { get; private set; }
        public GridPos SpawnCell { get; private set; }
        public bool RotateClockwiseOnSpawn { get; }
        public int RemainingCount => _queue.Count;

        public TunnelModel(
            int id,
            GridPos position,
            Direction spawnDirection,
            IEnumerable<CarColor> queue,
            bool rotateClockwiseOnSpawn = false)
        {
            Id = id;
            Position = position;
            SpawnDirection = spawnDirection;
            SpawnCell = position.Offset(spawnDirection);
            RotateClockwiseOnSpawn = rotateClockwiseOnSpawn;
            _queue = new Queue<CarColor>(queue);
        }

        internal void SetSpawnDirection(Direction newDirection)
        {
            SpawnDirection = newDirection;
            SpawnCell = Position.Offset(newDirection);
        }

        public bool TryDequeue(out CarColor color)
        {
            if (_queue.Count == 0)
            {
                color = default;
                return false;
            }

            color = _queue.Dequeue();
            return true;
        }
    }

    public class ElevatorCarSpec
    {
        public GridPos WorldPos { get; }
        public CarColor Color { get; }
        public bool IsMystery { get; }

        public ElevatorCarSpec(GridPos worldPos, CarColor color, bool isMystery)
        {
            WorldPos = worldPos;
            Color = color;
            IsMystery = isMystery;
        }
    }

    public class ElevatorModel
    {
        private readonly Queue<List<ElevatorCarSpec>> _floors;
        private readonly List<GridPos> _cells;
        private readonly HashSet<GridPos> _cellSet;

        public int Id { get; }
        public GridPos Origin { get; }
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<GridPos> Cells => _cells;
        public int RemainingFloors => _floors.Count;

        public int RemainingCarCount
        {
            get
            {
                int count = 0;
                foreach (List<ElevatorCarSpec> floor in _floors)
                {
                    count += floor.Count;
                }
                return count;
            }
        }

        public ElevatorModel(int id, IEnumerable<GridPos> cells, IEnumerable<List<ElevatorCarSpec>> floors)
        {
            Id = id;
            _cells = new List<GridPos>(cells);
            _cellSet = new HashSet<GridPos>(_cells);
            ZoneShapeHelper.ComputeBounds(_cells, out GridPos origin, out int width, out int height);
            Origin = origin;
            Width = width;
            Height = height;
            _floors = new Queue<List<ElevatorCarSpec>>(floors);
        }

        public ElevatorModel(int id, GridPos origin, int width, int height, IEnumerable<List<ElevatorCarSpec>> floors)
            : this(id, ZoneShapeHelper.ResolveCells(null, origin.X, origin.Y, width, height), floors)
        {
        }

        public bool Contains(GridPos pos)
        {
            return _cellSet.Contains(pos);
        }

        public bool TryDequeueFloor(out List<ElevatorCarSpec> floorCars)
        {
            if (_floors.Count == 0)
            {
                floorCars = null;
                return false;
            }

            floorCars = _floors.Dequeue();
            return true;
        }
    }

    public class DarkZoneModel
    {
        private readonly List<GridPos> _cells;
        private readonly HashSet<GridPos> _cellSet;

        public int Id { get; }
        public GridPos Origin { get; }
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<GridPos> Cells => _cells;
        public GridPos SwitchPos { get; }
        public bool LockCarsWhileDark { get; }
        public bool IsLit { get; internal set; }

        public DarkZoneModel(
            int id,
            IEnumerable<GridPos> cells,
            GridPos switchPos,
            bool lockCarsWhileDark)
        {
            Id = id;
            _cells = new List<GridPos>(cells);
            _cellSet = new HashSet<GridPos>(_cells);
            ZoneShapeHelper.ComputeBounds(_cells, out GridPos origin, out int width, out int height);
            Origin = origin;
            Width = width;
            Height = height;
            SwitchPos = switchPos;
            LockCarsWhileDark = lockCarsWhileDark;
            IsLit = false;
        }

        public DarkZoneModel(
            int id,
            GridPos origin,
            int width,
            int height,
            GridPos switchPos,
            bool lockCarsWhileDark)
            : this(id, ZoneShapeHelper.ResolveCells(null, origin.X, origin.Y, width, height), switchPos, lockCarsWhileDark)
        {
        }

        public bool Contains(GridPos pos)
        {
            return _cellSet.Contains(pos);
        }
    }

    public class ColorGateModel
    {
        public GridPos Position { get; }
        public CarColor AllowedColor { get; }

        public ColorGateModel(GridPos position, CarColor allowedColor)
        {
            Position = position;
            AllowedColor = allowedColor;
        }
    }
}
