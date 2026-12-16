using System.Collections.Generic;
using CarMatch.Core;
using NUnit.Framework;

namespace CarMatch.Tests
{
    public class GameSessionTests
    {
        [Test]
        public void ClearingAllCars_SetsStatusToWon()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                trayCapacity = 7,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 0, color = "Red" }
                }
            };

            var session = new GameSession(level);
            var ids = new List<int>();
            foreach (CarModel car in session.Board.BoardCars)
            {
                ids.Add(car.Id);
            }

            Assert.AreEqual(GameStatus.Playing, session.Status);

            for (int i = 0; i < ids.Count; i++)
            {
                session.TrySelectCarImmediate(ids[i]);
            }

            Assert.AreEqual(GameStatus.Won, session.Status);
            Assert.AreEqual(0, session.TotalRemainingCars);
        }

        [Test]
        public void FillingTrayWithoutMatch_SetsStatusToLostTrayFull()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 4,
                height = 4,
                trayCapacity = 7,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 0, color = "Blue" },
                    new CarSpawnData { x = 3, y = 0, color = "Blue" },
                    new CarSpawnData { x = 0, y = 3, color = "Green" },
                    new CarSpawnData { x = 1, y = 3, color = "Green" },
                    new CarSpawnData { x = 2, y = 3, color = "Yellow" },
                    // Remaining cars to keep counts divisible by 3
                    new CarSpawnData { x = 3, y = 3, color = "Red" },
                    new CarSpawnData { x = 0, y = 1, color = "Blue" },
                    new CarSpawnData { x = 0, y = 2, color = "Green" },
                    new CarSpawnData { x = 3, y = 1, color = "Yellow" },
                    new CarSpawnData { x = 3, y = 2, color = "Yellow" }
                }
            };

            var session = new GameSession(level);
            GridPos[] picks =
            {
                new GridPos(0, 3), new GridPos(1, 3), // 2 Green (clears bottom exits!)
                new GridPos(2, 3),                    // 1 Yellow
                new GridPos(1, 0), new GridPos(0, 0), // 2 Red (1,0 opens path for 0,0)
                new GridPos(2, 0), new GridPos(3, 0)  // 2 Blue (2,0 opens path for 3,0)
            };

            for (int i = 0; i < picks.Length; i++)
            {
                Assert.IsTrue(session.Board.TryGetBoardCarAt(picks[i], out CarModel car));
                session.TrySelectCarImmediate(car.Id);
            }

            Assert.AreEqual(GameStatus.LostTrayFull, session.Status);
        }

        [Test]
        public void RapidClickSeventhCarMatching_SurvivesUntilArrivalThenResolves()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 4,
                height = 4,
                trayCapacity = 7,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 0, color = "Red" },
                    new CarSpawnData { x = 3, y = 0, color = "Blue" },
                    new CarSpawnData { x = 0, y = 3, color = "Blue" },
                    new CarSpawnData { x = 1, y = 3, color = "Blue" },
                    new CarSpawnData { x = 2, y = 3, color = "Green" },
                    new CarSpawnData { x = 3, y = 3, color = "Green" },
                    new CarSpawnData { x = 0, y = 1, color = "Green" }
                }
            };

            var session = new GameSession(level);
            GridPos[] firstSix =
            {
                new GridPos(2, 3), new GridPos(3, 3), // 2 Green (clears bottom exits!)
                new GridPos(0, 3), new GridPos(3, 0), // 2 Blue
                new GridPos(1, 0), new GridPos(0, 0)  // 2 Red (1,0 opens path for 0,0)
            };

            for (int i = 0; i < firstSix.Length; i++)
            {
                session.Board.TryGetBoardCarAt(firstSix[i], out CarModel c);
                session.TrySelectCarImmediate(c.Id);
            }

            // Click 3rd Red without completing arrival yet
            session.Board.TryGetBoardCarAt(new GridPos(2, 0), out CarModel thirdRed);
            MoveResult move = session.TrySelectCar(thirdRed.Id);

            Assert.IsTrue(move.Success);
            Assert.AreEqual(GameStatus.Playing, session.Status);

            // Rapid 8th click must be rejected because tray is reserved at 7/7
            session.Board.TryGetBoardCarAt(new GridPos(1, 3), out CarModel thirdBlue);
            MoveResult blockedMove = session.TrySelectCar(thirdBlue.Id);
            Assert.IsFalse(blockedMove.Success);

            // 3rd Red arrives -> match clears 3 slots -> still Playing!
            ArrivalResult arrival = session.NotifyCarArrivedInTray(thirdRed.Id);
            Assert.AreEqual(1, arrival.Matches.Count);
            Assert.AreEqual(4, session.Tray.Count);
            Assert.AreEqual(GameStatus.Playing, session.Status);
        }

        [Test]
        public void EnclosedCarWithNoExitPath_TriggersLostDeadlock()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                trayCapacity = 7,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 1, color = "Red" },
                    new CarSpawnData { x = 0, y = 2, color = "Red" },
                    new CarSpawnData { x = 2, y = 2, color = "Red" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 1, y = 0 },
                    new CellCoordData { x = 0, y = 1 },
                    new CellCoordData { x = 2, y = 1 },
                    new CellCoordData { x = 1, y = 2 }
                }
            };

            var session = new GameSession(level);
            session.Board.TryGetBoardCarAt(new GridPos(0, 2), out CarModel c1);
            session.Board.TryGetBoardCarAt(new GridPos(2, 2), out CarModel c2);

            session.TrySelectCarImmediate(c1.Id);
            session.TrySelectCarImmediate(c2.Id);

            Assert.AreEqual(GameStatus.LostDeadlock, session.Status);
        }
    }
}
