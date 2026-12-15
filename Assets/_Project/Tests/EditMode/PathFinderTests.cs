using System.Collections.Generic;
using CarMatch.Core;
using NUnit.Framework;

namespace CarMatch.Tests
{
    public class PathFinderTests
    {
        [Test]
        public void BorderCar_HasImmediateSingleCellExitPath()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 1, color = "Red" },
                    new CarSpawnData { x = 1, y = 1, color = "Red" },
                    new CarSpawnData { x = 2, y = 1, color = "Red" }
                }
            };

            var board = new BoardState(level);
            bool found = PathFinder.TryFindExitPath(board, new GridPos(0, 1), out List<GridPos> path);

            Assert.IsTrue(found);
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(new GridPos(0, 1), path[0]);
        }

        [Test]
        public void SurroundedInnerCar_HasNoExitPath()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 1, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 2, color = "Red" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 0, y = 1 },
                    new CellCoordData { x = 2, y = 1 }
                }
            };

            var board = new BoardState(level);

            Assert.IsFalse(PathFinder.HasExitPath(board, new GridPos(1, 1)));
            Assert.IsTrue(board.TryGetBoardCarAt(new GridPos(1, 1), out CarModel centerCar));
            Assert.IsFalse(centerCar.IsMovable);
        }

        [Test]
        public void InnerCarWithWindingCorridor_FindsShortestExitPath()
        {
            // 5x5 board: center car at (2, 2) walled off except corridor (2,2)->(3,2)->(3,3)->(3,4 border)
            var level = new LevelData
            {
                levelId = 1,
                width = 5,
                height = 5,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 2, y = 2, color = "Blue" },
                    new CarSpawnData { x = 0, y = 0, color = "Blue" },
                    new CarSpawnData { x = 4, y = 0, color = "Blue" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 2, y = 1 },
                    new CellCoordData { x = 1, y = 2 },
                    new CellCoordData { x = 2, y = 3 },
                    new CellCoordData { x = 3, y = 1 },
                    new CellCoordData { x = 4, y = 2 },
                    new CellCoordData { x = 4, y = 3 }
                }
            };

            var board = new BoardState(level);
            bool found = PathFinder.TryFindExitPath(board, new GridPos(2, 2), out List<GridPos> path);

            Assert.IsTrue(found);
            Assert.AreEqual(4, path.Count);
            Assert.AreEqual(new GridPos(2, 2), path[0]);
            Assert.AreEqual(new GridPos(3, 2), path[1]);
            Assert.AreEqual(new GridPos(3, 3), path[2]);
            Assert.AreEqual(new GridPos(3, 4), path[3]);
        }
    }
}
