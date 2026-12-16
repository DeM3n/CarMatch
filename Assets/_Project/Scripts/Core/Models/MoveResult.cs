using System.Collections.Generic;

namespace CarMatch.Core
{
    public class TraySlotItem
    {
        public int CarId { get; }
        public CarColor Color { get; }
        public bool HasArrived { get; internal set; }

        public TraySlotItem(int carId, CarColor color)
        {
            CarId = carId;
            Color = color;
            HasArrived = false;
        }
    }

    public class TrayInsertResult
    {
        public int InsertIndex { get; }
        public int SlotCountAfter { get; }
        public IReadOnlyList<int> ShiftedCarIds { get; }

        public TrayInsertResult(int insertIndex, int slotCountAfter, IReadOnlyList<int> shiftedCarIds)
        {
            InsertIndex = insertIndex;
            SlotCountAfter = slotCountAfter;
            ShiftedCarIds = shiftedCarIds;
        }
    }

    public class TrayMatchResult
    {
        public CarColor Color { get; }
        public IReadOnlyList<int> ClearedCarIds { get; }

        public TrayMatchResult(CarColor color, IReadOnlyList<int> clearedCarIds)
        {
            Color = color;
            ClearedCarIds = clearedCarIds;
        }
    }

    public class ElevatorTriggerResult
    {
        public int ElevatorId { get; }
        public int RemainingFloorsAfter { get; }
        public IReadOnlyList<CarModel> SpawnedCars { get; }

        public ElevatorTriggerResult(int elevatorId, int remainingFloorsAfter, IReadOnlyList<CarModel> spawnedCars)
        {
            ElevatorId = elevatorId;
            RemainingFloorsAfter = remainingFloorsAfter;
            SpawnedCars = spawnedCars ?? new List<CarModel>();
        }
    }

    public class DarkZoneLitResult
    {
        public int DarkZoneId { get; }
        public IReadOnlyList<CarModel> RevealedCars { get; }

        public DarkZoneLitResult(int darkZoneId, IReadOnlyList<CarModel> revealedCars)
        {
            DarkZoneId = darkZoneId;
            RevealedCars = revealedCars ?? new List<CarModel>();
        }
    }

    public class TunnelRotationResult
    {
        public int TunnelId { get; }
        public Direction PreviousDirection { get; }
        public Direction NewDirection { get; }

        public TunnelRotationResult(int tunnelId, Direction previousDirection, Direction newDirection)
        {
            TunnelId = tunnelId;
            PreviousDirection = previousDirection;
            NewDirection = newDirection;
        }
    }

    public class MoveResult
    {
        public bool Success { get; }
        public string FailureReason { get; }
        public CarModel Car { get; }
        public IReadOnlyList<GridPos> ExitPath { get; }
        public IReadOnlyList<GridPos> BrokenCrates { get; }
        public IReadOnlyList<CarModel> SpawnedFromCrates { get; }
        public IReadOnlyList<CarModel> SpawnedFromTunnels { get; }
        public IReadOnlyList<TunnelRotationResult> RotatedTunnels { get; }
        public IReadOnlyList<ElevatorTriggerResult> TriggeredElevators { get; }
        public IReadOnlyList<DarkZoneLitResult> LitDarkZones { get; }
        public IReadOnlyList<CarModel> RevealedMysteryCars { get; }
        public TrayInsertResult TrayInsert { get; }
        public GameStatus Status { get; }

        public MoveResult(
            bool success,
            string failureReason,
            CarModel car,
            IReadOnlyList<GridPos> exitPath,
            IReadOnlyList<GridPos> brokenCrates,
            IReadOnlyList<CarModel> spawnedFromTunnels,
            IReadOnlyList<CarModel> revealedMysteryCars,
            TrayInsertResult trayInsert,
            GameStatus status,
            IReadOnlyList<ElevatorTriggerResult> triggeredElevators = null,
            IReadOnlyList<DarkZoneLitResult> litDarkZones = null,
            IReadOnlyList<TunnelRotationResult> rotatedTunnels = null,
            IReadOnlyList<CarModel> spawnedFromCrates = null)
        {
            Success = success;
            FailureReason = failureReason;
            Car = car;
            ExitPath = exitPath ?? new List<GridPos>();
            BrokenCrates = brokenCrates ?? new List<GridPos>();
            SpawnedFromCrates = spawnedFromCrates ?? new List<CarModel>();
            SpawnedFromTunnels = spawnedFromTunnels ?? new List<CarModel>();
            RotatedTunnels = rotatedTunnels ?? new List<TunnelRotationResult>();
            TriggeredElevators = triggeredElevators ?? new List<ElevatorTriggerResult>();
            LitDarkZones = litDarkZones ?? new List<DarkZoneLitResult>();
            RevealedMysteryCars = revealedMysteryCars ?? new List<CarModel>();
            TrayInsert = trayInsert;
            Status = status;
        }

        public static MoveResult Fail(string reason, GameStatus status)
        {
            return new MoveResult(false, reason, null, null, null, null, null, null, status, null, null, null, null);
        }
    }

    public class ArrivalResult
    {
        public bool CarFound { get; }
        public IReadOnlyList<TrayMatchResult> Matches { get; }
        public GameStatus Status { get; }

        public ArrivalResult(bool carFound, IReadOnlyList<TrayMatchResult> matches, GameStatus status)
        {
            CarFound = carFound;
            Matches = matches ?? new List<TrayMatchResult>();
            Status = status;
        }
    }
}
