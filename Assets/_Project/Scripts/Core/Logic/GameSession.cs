using System;
using System.Collections.Generic;

namespace CarMatch.Core
{
    public class GameSession
    {
        public LevelData LevelData { get; }
        public BoardState Board { get; }
        public TrayController Tray { get; }
        public GameStatus Status { get; private set; }
        public int MoveCount { get; private set; }

        public int TotalRemainingCars => Board.RemainingCarsOutsideTray + Tray.Count;

        public GameSession(LevelData levelData)
        {
            LevelData = levelData ?? throw new ArgumentNullException(nameof(levelData));
            int capacity = levelData.trayCapacity >= TrayController.MatchCount ? levelData.trayCapacity : 7;

            Board = new BoardState(levelData);
            Tray = new TrayController(capacity);
            Status = GameStatus.Playing;
            MoveCount = 0;

            EvaluateStatus();
        }

        public MoveResult TrySelectCar(int carId)
        {
            if (Status != GameStatus.Playing)
            {
                return MoveResult.Fail($"Game is not in Playing state ({Status}).", Status);
            }

            if (!Tray.CanReserve())
            {
                return MoveResult.Fail("Tray is currently full.", Status);
            }

            if (!Board.TryRemoveCarAndUpdate(
                carId,
                out CarModel car,
                out List<GridPos> exitPath,
                out List<GridPos> brokenCrates,
                out List<CarModel> spawnedFromCrates,
                out List<CarModel> spawnedFromTunnels,
                out List<TunnelRotationResult> rotatedTunnels,
                out List<ElevatorTriggerResult> triggeredElevators,
                out List<DarkZoneLitResult> litDarkZones,
                out List<CarModel> revealedMysteryCars))
            {
                return MoveResult.Fail("Car has no clear exit path or is unavailable.", Status);
            }

            TrayInsertResult insertResult = Tray.ReserveCar(car.Id, car.Color);
            MoveCount++;

            EvaluateStatus();

            return new MoveResult(
                success: true,
                failureReason: null,
                car: car,
                exitPath: exitPath,
                brokenCrates: brokenCrates,
                spawnedFromTunnels: spawnedFromTunnels,
                revealedMysteryCars: revealedMysteryCars,
                trayInsert: insertResult,
                status: Status,
                triggeredElevators: triggeredElevators,
                litDarkZones: litDarkZones,
                rotatedTunnels: rotatedTunnels,
                spawnedFromCrates: spawnedFromCrates);
        }

        public ArrivalResult NotifyCarArrivedInTray(int carId)
        {
            bool found = Tray.MarkArrived(carId);
            if (!found)
            {
                return new ArrivalResult(false, null, Status);
            }

            List<TrayMatchResult> matches = Tray.ResolveArrivedMatches();
            for (int i = 0; i < matches.Count; i++)
            {
                IReadOnlyList<int> clearedIds = matches[i].ClearedCarIds;
                for (int j = 0; j < clearedIds.Count; j++)
                {
                    Board.MarkCarCleared(clearedIds[j]);
                }
            }

            EvaluateStatus();
            return new ArrivalResult(true, matches, Status);
        }

        public (MoveResult Move, ArrivalResult Arrival) TrySelectCarImmediate(int carId)
        {
            MoveResult move = TrySelectCar(carId);
            if (!move.Success)
            {
                return (move, null);
            }

            ArrivalResult arrival = NotifyCarArrivedInTray(carId);
            return (move, arrival);
        }

        private void EvaluateStatus()
        {
            if (Status != GameStatus.Playing)
            {
                return;
            }

            if (Board.RemainingCarsOutsideTray == 0 && Tray.Count == 0)
            {
                Status = GameStatus.Won;
                return;
            }

            if (Tray.IsFullAndStuck)
            {
                Status = GameStatus.LostTrayFull;
                return;
            }

            if (Board.RemainingCarsOutsideTray > 0
                && !Board.HasAnyMovableCar
                && Tray.PendingArrivalCount == 0
                && !Tray.HasArrivedMatch())
            {
                Status = GameStatus.LostDeadlock;
            }
        }
    }
}
