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

    public class MoveResult
    {
        public bool Success { get; }
        public string FailureReason { get; }
        public CarModel Car { get; }
        public IReadOnlyList<GridPos> ExitPath { get; }
        public IReadOnlyList<GridPos> BrokenCrates { get; }
        public IReadOnlyList<CarModel> SpawnedFromTunnels { get; }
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
            GameStatus status)
        {
            Success = success;
            FailureReason = failureReason;
            Car = car;
            ExitPath = exitPath ?? new List<GridPos>();
            BrokenCrates = brokenCrates ?? new List<GridPos>();
            SpawnedFromTunnels = spawnedFromTunnels ?? new List<CarModel>();
            RevealedMysteryCars = revealedMysteryCars ?? new List<CarModel>();
            TrayInsert = trayInsert;
            Status = status;
        }

        public static MoveResult Fail(string reason, GameStatus status)
        {
            return new MoveResult(false, reason, null, null, null, null, null, null, status);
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
