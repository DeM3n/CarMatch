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
                crates = new List<CrateSpawnData>
                {
                    new CrateSpawnData { x = 1, y = 1 }, // orthogonal to (0,1)
                    new CrateSpawnData { x = 1, y = 2 }  // diagonal to (0,1)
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
                    new CarSpawnData { x = 1, y = 2, color = "Purple" },
                    new CarSpawnData { x = 2, y = 2, color = "Purple" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 0, y = 1 },
                    new CellCoordData { x = 2, y = 1 },
                    new CellCoordData { x = 1, y = 0 }
                }
            };

            var session = new GameSession(level);
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 1), out CarModel mysteryCar));
            Assert.IsFalse(mysteryCar.IsMovable);
            Assert.IsFalse(mysteryCar.IsRevealed);
            Assert.IsFalse(mysteryCar.IsColorVisible);

            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 2), out CarModel blockerCar));
            (MoveResult move, _) = session.TrySelectCarImmediate(blockerCar.Id);

            Assert.IsTrue(move.Success);
            Assert.IsTrue(mysteryCar.IsMovable);
            Assert.IsTrue(mysteryCar.IsRevealed);
            Assert.IsTrue(mysteryCar.IsColorVisible);
            Assert.AreEqual(1, move.RevealedMysteryCars.Count);
            Assert.AreEqual(mysteryCar.Id, move.RevealedMysteryCars[0].Id);
        }

        [Test]
        public void Elevator_TriggersOnlyWhenEntireZoneIsCleared_AndSpawnsNextFloor()
        {
            var level = new LevelData
            {
                levelId = 3,
                width = 4,
                height = 4,
                cars = new List<CarSpawnData>
                {
                    // Two cars sitting on a 2x2 elevator at (1,1)
                    new CarSpawnData { x = 1, y = 1, color = "Red" },
                    new CarSpawnData { x = 2, y = 1, color = "Red" },
                    // One outer car
                    new CarSpawnData { x = 0, y = 0, color = "Red" }
                },
                elevators = new List<ElevatorSpawnData>
                {
                    new ElevatorSpawnData
                    {
                        x = 1,
                        y = 1,
                        width = 2,
                        height = 2,
                        floors = new List<ElevatorFloorData>
                        {
                            new ElevatorFloorData
                            {
                                cars = new List<ElevatorCarSpawnData>
                                {
                                    new ElevatorCarSpawnData { localX = 0, localY = 0, color = "Blue" },
                                    new ElevatorCarSpawnData { localX = 1, localY = 0, color = "Blue" },
                                    new ElevatorCarSpawnData { localX = 0, localY = 1, color = "Blue" }
                                }
                            }
                        }
                    }
                }
            };

            var session = new GameSession(level);
            Assert.AreEqual(3, session.Board.RemainingElevatorCars);
            Assert.AreEqual(6, session.TotalRemainingCars);

            // Remove 1st car on elevator -> 1 car still remains on elevator -> must NOT trigger
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 1), out CarModel c1));
            (MoveResult move1, _) = session.TrySelectCarImmediate(c1.Id);
            Assert.IsTrue(move1.Success);
            Assert.AreEqual(0, move1.TriggeredElevators.Count);
            Assert.AreEqual(3, session.Board.RemainingElevatorCars);

            // Remove 2nd (last) car on elevator -> entire 2x2 zone is empty -> MUST trigger floor B1!
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(2, 1), out CarModel c2));
            (MoveResult move2, _) = session.TrySelectCarImmediate(c2.Id);
            Assert.IsTrue(move2.Success);
            Assert.AreEqual(1, move2.TriggeredElevators.Count);
            Assert.AreEqual(0, move2.TriggeredElevators[0].RemainingFloorsAfter);
            Assert.AreEqual(3, move2.TriggeredElevators[0].SpawnedCars.Count);
            Assert.AreEqual(0, session.Board.RemainingElevatorCars);
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 1), out CarModel spawnedBlue));
            Assert.AreEqual(CarColor.Blue, spawnedBlue.Color);
            Assert.AreEqual(GameStatus.Playing, session.Status);
        }

        [Test]
        public void DarkZone_HidesAndLocksCarsUntilSwitchCellIsCleared()
        {
            var level = new LevelData
            {
                levelId = 4,
                width = 4,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 1, color = "Red" },  // sits on light switch
                    new CarSpawnData { x = 2, y = 1, color = "Red" },  // inside dark zone
                    new CarSpawnData { x = 3, y = 1, color = "Red" }   // inside dark zone (on border!)
                },
                darkZones = new List<DarkZoneSpawnData>
                {
                    new DarkZoneSpawnData
                    {
                        x = 2,
                        y = 0,
                        width = 2,
                        height = 3,
                        switchX = 0,
                        switchY = 1,
                        lockCarsWhileDark = true
                    }
                }
            };

            var session = new GameSession(level);
            Assert.IsFalse(session.Board.DarkZones[0].IsLit);

            // Border car inside dark zone must be hidden AND locked while dark
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(3, 1), out CarModel darkCar));
            Assert.IsTrue(darkCar.IsHiddenByDarkZone);
            Assert.IsFalse(darkCar.IsColorVisible);
            Assert.IsFalse(darkCar.IsMovable);
            Assert.IsFalse(session.TrySelectCar(darkCar.Id).Success);

            // Clearing car on switch (0, 1) turns lights ON and reveals + unlocks dark zone cars
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(0, 1), out CarModel switchCar));
            (MoveResult move, _) = session.TrySelectCarImmediate(switchCar.Id);

            Assert.IsTrue(move.Success);
            Assert.AreEqual(1, move.LitDarkZones.Count);
            Assert.AreEqual(2, move.LitDarkZones[0].RevealedCars.Count);
            Assert.IsTrue(session.Board.DarkZones[0].IsLit);
            Assert.IsFalse(darkCar.IsHiddenByDarkZone);
            Assert.IsTrue(darkCar.IsColorVisible);
            Assert.IsTrue(darkCar.IsMovable);
        }

        [Test]
        public void RotatingTunnel_RotatesClockwiseOnSpawn_AndSkipsWallsAndBorders()
        {
            // Tunnel on right edge (3, 1) facing Left -> (2, 1).
            // Up (3, 0) is a Wall, Right is out-of-bounds, Down (3, 2) is valid!
            // Clockwise from Left: Up (wall, skip) -> Right (OOB, skip) -> Down (valid!)
            var level = new LevelData
            {
                levelId = 5,
                width = 4,
                height = 4,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 2, y = 1, color = "Red" },
                    new CarSpawnData { x = 3, y = 2, color = "Blue" },
                    new CarSpawnData { x = 0, y = 3, color = "Blue" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 3, y = 0 }
                },
                tunnels = new List<TunnelSpawnData>
                {
                    new TunnelSpawnData
                    {
                        x = 3,
                        y = 1,
                        spawnDirection = "Left",
                        rotateClockwiseOnSpawn = true,
                        queue = new List<string> { "Red", "Red", "Blue" }
                    }
                }
            };

            var session = new GameSession(level);
            TunnelModel tunnel = session.Board.Tunnels[0];
            Assert.AreEqual(Direction.Left, tunnel.SpawnDirection);

            // Remove car at (2, 1) -> Tunnel spawns 1st Red at (2, 1) and rotates clockwise skipping Up(Wall) & Right(OOB) to Down!
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(2, 1), out CarModel firstCar));
            (MoveResult move1, _) = session.TrySelectCarImmediate(firstCar.Id);

            Assert.IsTrue(move1.Success);
            Assert.AreEqual(1, move1.SpawnedFromTunnels.Count);
            Assert.AreEqual(1, move1.RotatedTunnels.Count);
            Assert.AreEqual(Direction.Down, tunnel.SpawnDirection);
            Assert.AreEqual(new GridPos(3, 2), tunnel.SpawnCell);

            // Now remove Blue at (3, 2) -> Tunnel spawns 2nd Red at (3, 2) and rotates clockwise back to Left (2, 1)!
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(3, 2), out CarModel secondCar));
            (MoveResult move2, _) = session.TrySelectCarImmediate(secondCar.Id);

            Assert.IsTrue(move2.Success);
            Assert.AreEqual(1, move2.SpawnedFromTunnels.Count);
            Assert.AreEqual(new GridPos(3, 2), move2.SpawnedFromTunnels[0].Position);
            Assert.AreEqual(Direction.Left, tunnel.SpawnDirection);
        }

        [Test]
        public void CrateWithHiddenCar_BreaksAndSpawnsCarInside()
        {
            var level = new LevelData
            {
                levelId = 6,
                width = 4,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 2, color = "Red" },
                    new CarSpawnData { x = 3, y = 2, color = "Red" }
                },
                crates = new List<CrateSpawnData>
                {
                    new CrateSpawnData { x = 1, y = 2, hiddenColor = "Red" }
                }
            };

            Assert.IsTrue(LevelValidator.Validate(level).IsValid);

            var session = new GameSession(level);
            Assert.AreEqual(1, session.Board.RemainingCrateCars);
            Assert.AreEqual(3, session.TotalRemainingCars);

            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(0, 2), out CarModel adjCar));
            (MoveResult move, _) = session.TrySelectCarImmediate(adjCar.Id);

            Assert.IsTrue(move.Success);
            Assert.AreEqual(1, move.BrokenCrates.Count);
            Assert.AreEqual(1, move.SpawnedFromCrates.Count);
            Assert.AreEqual(CarColor.Red, move.SpawnedFromCrates[0].Color);
            Assert.AreEqual(new GridPos(1, 2), move.SpawnedFromCrates[0].Position);
            Assert.AreEqual(0, session.Board.RemainingCrateCars);
            Assert.AreEqual(CellType.Car, session.Board.GetCell(new GridPos(1, 2)));
        }

        [Test]
        public void RotatingTunnel_AutoSpawnsImmediatelyWhenNewDirectionIsEmpty()
        {
            // Tunnel at (3, 1) facing Left -> (2, 1). Up (3, 0) is Wall, Right is OOB, Down (3, 2) is EMPTY.
            // Clearing (2, 1) spawns 1st car at (2, 1), rotates clockwise to Down (3, 2),
            // sees (3, 2) is empty, immediately spawns 2nd car at (3, 2), and rotates back to Left (now occupied).
            var level = new LevelData
            {
                levelId = 7,
                width = 4,
                height = 4,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 2, y = 1, color = "Red" },
                    new CarSpawnData { x = 0, y = 3, color = "Blue" },
                    new CarSpawnData { x = 1, y = 3, color = "Blue" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 3, y = 0 }
                },
                tunnels = new List<TunnelSpawnData>
                {
                    new TunnelSpawnData
                    {
                        x = 3,
                        y = 1,
                        spawnDirection = "Left",
                        rotateClockwiseOnSpawn = true,
                        queue = new List<string> { "Red", "Blue", "Red" }
                    }
                }
            };

            var session = new GameSession(level);
            TunnelModel tunnel = session.Board.Tunnels[0];
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(2, 1), out CarModel initialCar));

            (MoveResult move, _) = session.TrySelectCarImmediate(initialCar.Id);

            Assert.IsTrue(move.Success);
            Assert.AreEqual(2, move.SpawnedFromTunnels.Count);
            Assert.AreEqual(2, move.RotatedTunnels.Count);
            Assert.AreEqual(new GridPos(2, 1), move.SpawnedFromTunnels[0].Position);
            Assert.AreEqual(CarColor.Red, move.SpawnedFromTunnels[0].Color);
            Assert.AreEqual(new GridPos(3, 2), move.SpawnedFromTunnels[1].Position);
            Assert.AreEqual(CarColor.Blue, move.SpawnedFromTunnels[1].Color);
            Assert.AreEqual(Direction.Left, tunnel.SpawnDirection);
            Assert.AreEqual(1, tunnel.RemainingCount);
        }

        [Test]
        public void LShapeElevator_TriggersWhenOnlyItsThreeCellsClearIgnoringNotchCorner()
        {
            // L-shape Elevator: (0,0), (1,0), (0,1); notch (1,1) holds a car outside the elevator
            var level = new LevelData
            {
                levelId = 109,
                levelName = "L-Shape Elevator",
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 1, color = "Red" },
                    new CarSpawnData { x = 1, y = 1, color = "Blue" },
                    new CarSpawnData { x = 2, y = 2, color = "Blue" },
                    new CarSpawnData { x = 1, y = 2, color = "Blue" }
                },
                elevators = new List<ElevatorSpawnData>
                {
                    new ElevatorSpawnData
                    {
                        x = 0,
                        y = 0,
                        width = 2,
                        height = 2,
                        cells = new List<CellCoordData>
                        {
                            new CellCoordData { x = 0, y = 0 },
                            new CellCoordData { x = 1, y = 0 },
                            new CellCoordData { x = 0, y = 1 }
                        },
                        floors = new List<ElevatorFloorData>
                        {
                            new ElevatorFloorData
                            {
                                cars = new List<ElevatorCarSpawnData>
                                {
                                    new ElevatorCarSpawnData { localX = 0, localY = 0, color = "Red" },
                                    new ElevatorCarSpawnData { localX = 1, localY = 0, color = "Red" }
                                }
                            }
                        }
                    }
                }
            };

            Assert.IsTrue(LevelValidator.Validate(level).IsValid);

            var session = new GameSession(level);
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(0, 1), out CarModel redOnL));
            (MoveResult move, _) = session.TrySelectCarImmediate(redOnL.Id);

            // Even though Blue car at (1,1) is still on the board, the 3 L-shape cells are empty -> elevator triggers!
            Assert.IsTrue(move.Success);
            Assert.AreEqual(1, move.TriggeredElevators.Count);
            Assert.AreEqual(2, move.TriggeredElevators[0].SpawnedCars.Count);
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(0, 0), out _));
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 0), out _));
        }

        [Test]
        public void LShapeDarkZone_AllowsSwitchInNotchAndOnlyLocksItsOwnCells()
        {
            // L-shape DarkZone: (0,0), (1,0), (0,1); switch sits right in the notch (1,1)
            var level = new LevelData
            {
                levelId = 110,
                levelName = "L-Shape DarkZone",
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 1, color = "Red" }
                },
                darkZones = new List<DarkZoneSpawnData>
                {
                    new DarkZoneSpawnData
                    {
                        x = 0,
                        y = 0,
                        width = 2,
                        height = 2,
                        cells = new List<CellCoordData>
                        {
                            new CellCoordData { x = 0, y = 0 },
                            new CellCoordData { x = 1, y = 0 },
                            new CellCoordData { x = 0, y = 1 }
                        },
                        switchX = 1,
                        switchY = 1,
                        lockCarsWhileDark = true
                    }
                }
            };

            LevelValidationResult val = LevelValidator.Validate(level);
            Assert.IsTrue(val.IsValid, string.Join("; ", val.Errors));

            var session = new GameSession(level);
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(1, 1), out CarModel switchCar));
            Assert.IsTrue(session.Board.TryGetBoardCarAt(new GridPos(0, 0), out CarModel darkCar));
            Assert.IsFalse(switchCar.IsHiddenByDarkZone);
            Assert.IsTrue(switchCar.IsMovable);
            Assert.IsTrue(darkCar.IsHiddenByDarkZone);
            Assert.IsFalse(darkCar.IsMovable);

            (MoveResult move, _) = session.TrySelectCarImmediate(switchCar.Id);
            Assert.IsTrue(move.Success);
            Assert.AreEqual(1, move.LitDarkZones.Count);
            Assert.IsFalse(darkCar.IsHiddenByDarkZone);
            Assert.IsTrue(darkCar.IsMovable);
        }
    }
}
