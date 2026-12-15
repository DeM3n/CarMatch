using System.Collections.Generic;
using CarMatch.Core;
using NUnit.Framework;

namespace CarMatch.Tests
{
    public class BoardMechanicsTests
    {
        [Test]
        public void AdjacentCarLeaving_BreaksOrthogonalCrate_NotDiagonalCrate()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 4,
                height = 4,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 1, color = "Red" },
                    new CarSpawnData { x = 3, y = 0, color = "Red" },
                    new CarSpawnData { x = 3, y = 1, color = "Red" }
                },
                crates = new List<CellCoordData>
                {
                    new CellCoordData { x = 1, y = 1 }, // orthogonal to (0,1)
                    new CellCoordData { x = 1, y = 2 }  // diagonal to (0,1)
                }
            };

            var session = new GameSession(level);
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(0, 1), out CarModel car));

            (MoveResult move, _) = session.TrySelectCarImmediate(car.Id);

            Assert.IsTrue(move.Success);
            Assert.AreEqual(1, move.BrokenCrates.Count);
            Assert.AreEqual(new GridPos(1, 1), move.BrokenCrates[0]);
            Assert.AreEqual(CellType.Empty, session.Board.GetCell(new GridPos(1, 1)));
            Assert.AreEqual(CellType.Crate, session.Board.GetCell(new GridPos(1, 2)));
        }

        [Test]
        public void Tunnel_SpawnsNextCarWhenSpawnCellEmpties()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 4,
                height = 4,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 0, color = "Blue" }, // occupies tunnel spawn cell
                    new CarSpawnData { x = 3, y = 0, color = "Blue" }
                },
                tunnels = new List<TunnelSpawnData>
                {
                    new TunnelSpawnData
                    {
                        x = 0,
                        y = 0,
                        spawnDirection = "Right",
                        queue = new List<string> { "Blue", "Green", "Green", "Green" }
                    }
                }
            };

            var session = new GameSession(level);
            Assert.AreEqual(4, session.Board.RemainingTunnelCars);
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 0), out CarModel firstCar));

            (MoveResult move, _) = session.TrySelectCarImmediate(firstCar.Id);

            Assert.IsTrue(move.Success);
            Assert.AreEqual(1, move.SpawnedFromTunnels.Count);
            Assert.AreEqual(CarColor.Blue, move.SpawnedFromTunnels[0].Color);
            Assert.AreEqual(new GridPos(1, 0), move.SpawnedFromTunnels[0].Position);
            Assert.AreEqual(3, session.Board.RemainingTunnelCars);
        }

        [Test]
        public void MysteryCar_StaysHiddenWhileBlocked_RevealsWhenPathOpens()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 1, color = "Purple", isMystery = true },
                    new CarSpawnData { x = 1, y = 0, color = "Purple" },
                    new CarSpawnData { x = 2, y = 2, color = "Purple" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 0, y = 1 },
                    new CellCoordData { x = 2, y = 1 },
                    new CellCoordData { x = 1, y = 2 }
                }
            };

            var session = new GameSession(level);
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 1), out CarModel mysteryCar));
            Assert.IsFalse(mysteryCar.IsMovable);
            Assert.IsFalse(mysteryCar.IsRevealed);
            Assert.IsFalse(mysteryCar.IsColorVisible);

            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 0), out CarModel blockerCar));
            (MoveResult move, _) = session.TrySelectCarImmediate(blockerCar.Id);

            Assert.IsTrue(move.Success);
            Assert.IsTrue(mysteryCar.IsMovable);
            Assert.IsTrue(mysteryCar.IsRevealed);
            Assert.IsTrue(mysteryCar.IsColorVisible);
            Assert.AreEqual(1, move.RevealedMysteryCars.Count);
            Assert.AreEqual(mysteryCar.Id, move.RevealedMysteryCars[0].Id);
        }
    }
}
