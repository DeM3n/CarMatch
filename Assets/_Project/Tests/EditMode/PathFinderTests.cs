using System.Collections.Generic;
using CarMatch.Core;
using NUnit.Framework;

namespace CarMatch.Tests
{
    public class PathFinderTests
    {
        [Test]
        public void BottomEdgeCar_HasImmediateSingleCellExitPath()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 2, color = "Red" },
                    new CarSpawnData { x = 1, y = 2, color = "Red" },
                    new CarSpawnData { x = 2, y = 2, color = "Red" }
                }
            };

            var board = new BoardState(level);
            bool found = PathFinder.TryFindExitPath(board, new GridPos(1, 2), out List<GridPos> path);

            Assert.IsTrue(found);
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(new GridPos(1, 2), path[0]);
        }

        [Test]
        public void TopEdgeCarBlockedFromBottom_CannotExitThroughTopWall()
        {
            var level = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 0, y = 2, color = "Red" },
                    new CarSpawnData { x = 2, y = 2, color = "Red" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 0, y = 1 },
                    new CellCoordData { x = 1, y = 1 },
                    new CellCoordData { x = 2, y = 1 }
                }
            };

            var board = new BoardState(level);
            Assert.IsTrue(board.TryGetBoardCarAt(new GridPos(1, 0), out CarModel topCar));
            Assert.IsFalse(topCar.IsMovable);
            Assert.IsFalse(PathFinder.HasExitPath(board, new GridPos(1, 0)));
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

        [Test]
        public void ColorGate_AllowsMatchingColorOnly_AndBlocksOtherColors()
        {
            // 3x3 board: center car at (1,1) surrounded by walls on 3 sides and a Red ColorGate at (1,2)
            var redLevel = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 1, color = "Red" },
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 0, color = "Red" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 1, y = 0 },
                    new CellCoordData { x = 0, y = 1 },
                    new CellCoordData { x = 2, y = 1 }
                },
                colorGates = new List<ColorGateSpawnData>
                {
                    new ColorGateSpawnData { x = 1, y = 2, allowedColor = "Red" }
                }
            };

            var redBoard = new BoardState(redLevel);
            Assert.IsTrue(redBoard.TryGetBoardCarAt(new GridPos(1, 1), out CarModel redCar));
            Assert.IsTrue(redCar.IsMovable);
            Assert.IsTrue(redBoard.TryGetExitPath(redCar.Id, out List<GridPos> path));
            Assert.AreEqual(new GridPos(1, 2), path[1]);

            // Same board with a Blue car at (1,1) -> blocked by Red ColorGate!
            redLevel.cars[0].color = "Blue";
            redLevel.cars[1].color = "Blue";
            redLevel.cars[2].color = "Blue";
            var blueBoard = new BoardState(redLevel);
            Assert.IsTrue(blueBoard.TryGetBoardCarAt(new GridPos(1, 1), out CarModel blueCar));
            Assert.IsFalse(blueCar.IsMovable);
            Assert.IsFalse(blueBoard.TryGetExitPath(blueCar.Id, out _));
        }

        [Test]
        public void SideWallColorGate_ActsAsExitOnlyForMatchingColor()
        {
            // 3x3 board: center car at (1,1) walled off from bottom, with a Red ColorGate on the LEFT border (0,1)
            var level = new LevelData
            {
                levelId = 1,
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 1, color = "Red" },
                    new CarSpawnData { x = 0, y = 2, color = "Red" },
                    new CarSpawnData { x = 2, y = 2, color = "Red" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 1, y = 0 },
                    new CellCoordData { x = 2, y = 1 },
                    new CellCoordData { x = 1, y = 2 }
                },
                colorGates = new List<ColorGateSpawnData>
                {
                    new ColorGateSpawnData { x = 0, y = 1, allowedColor = "Red" }
                }
            };

            var redBoard = new BoardState(level);
            Assert.IsTrue(redBoard.TryGetBoardCarAt(new GridPos(1, 1), out CarModel redCar));
            Assert.IsTrue(redCar.IsMovable);
            Assert.IsTrue(redBoard.TryGetExitPath(redCar.Id, out List<GridPos> path));
            Assert.AreEqual(new GridPos(0, 1), path[path.Count - 1]);

            level.cars[0].color = "Blue";
            level.cars[1].color = "Blue";
            level.cars[2].color = "Blue";
            var blueBoard = new BoardState(level);
            Assert.IsTrue(blueBoard.TryGetBoardCarAt(new GridPos(1, 1), out CarModel blueCar));
            Assert.IsFalse(blueCar.IsMovable);
        }
    }
}
