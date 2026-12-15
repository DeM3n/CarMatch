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
        public bool IsMovable { get; internal set; }
        public bool IsInTray { get; internal set; }
        public bool IsCleared { get; internal set; }

        public bool IsColorVisible => !IsMystery || IsRevealed || IsInTray;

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
        public Direction SpawnDirection { get; }
        public GridPos SpawnCell { get; }
        public int RemainingCount => _queue.Count;

        public TunnelModel(int id, GridPos position, Direction spawnDirection, IEnumerable<CarColor> queue)
        {
            Id = id;
            Position = position;
            SpawnDirection = spawnDirection;
            SpawnCell = position.Offset(spawnDirection);
            _queue = new Queue<CarColor>(queue);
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
}
