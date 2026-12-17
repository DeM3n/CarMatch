using System.Collections.Generic;
using CarMatch.Core;
using CarMatch.Data;
using NUnit.Framework;

namespace CarMatch.Tests
{
    public class LevelValidatorTests
    {
        [Test]
        public void ValidLevel_PassesValidation()
        {
            var level = new LevelData
            {
                levelId = 1,
                levelName = "Test Valid",
                width = 4,
                height = 4,
                trayCapacity = 7,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 0, color = "Blue" },
                    new CarSpawnData { x = 3, y = 0, color = "Blue" }
                },
                tunnels = new List<TunnelSpawnData>
                {
                    new TunnelSpawnData
                    {
                        x = 0,
                        y = 3,
                        spawnDirection = "Right",
                        queue = new List<string> { "Red", "Blue" }
                    }
                }
            };

            LevelValidationResult result = LevelValidator.Validate(level);
            Assert.IsTrue(result.IsValid, string.Join("; ", result.Errors));
        }

        [Test]
        public void ColorCountNotDivisibleByThree_FailsValidation()
        {
            var level = new LevelData
            {
                levelId = 1,
                levelName = "Bad Colors",
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" }
                }
            };

            LevelValidationResult result = LevelValidator.Validate(level);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void OverlappingCoordinates_FailsValidation()
        {
            var level = new LevelData
            {
                levelId = 1,
                levelName = "Overlap",
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 0, color = "Red" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 0, y = 0 }
                }
            };

            LevelValidationResult result = LevelValidator.Validate(level);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void TunnelPointingOutOfBounds_FailsValidation()
        {
            var level = new LevelData
            {
                levelId = 1,
                levelName = "Bad Tunnel",
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 0, color = "Red" }
                },
                tunnels = new List<TunnelSpawnData>
                {
                    new TunnelSpawnData
                    {
                        x = 0,
                        y = 0,
                        spawnDirection = "Left",
                        queue = new List<string> { "Red" }
                    }
                }
            };

            LevelValidationResult result = LevelValidator.Validate(level);
            Assert.IsFalse(result.IsValid);
        }

        [Test]
        public void JsonParsing_RoundTripsIntoValidLevelData()
        {
            const string json = @"
{
  ""levelId"": 99,
  ""levelName"": ""JSON Test"",
  ""width"": 4,
  ""height"": 4,
  ""trayCapacity"": 7,
  ""cars"": [
    { ""x"": 0, ""y"": 0, ""color"": ""Red"", ""isMystery"": false },
    { ""x"": 1, ""y"": 0, ""color"": ""Red"", ""isMystery"": true },
    { ""x"": 2, ""y"": 0, ""color"": ""Red"", ""isMystery"": false }
  ],
  ""walls"": [
    { ""x"": 2, ""y"": 2 }
  ],
  ""crates"": [
    { ""x"": 1, ""y"": 1 }
  ],
  ""tunnels"": []
}";

            LevelData parsed = LevelRepository.ParseLevelJson(json);
            LevelValidationResult validation = LevelValidator.Validate(parsed);

            Assert.AreEqual(99, parsed.levelId);
            Assert.AreEqual("JSON Test", parsed.levelName);
            Assert.AreEqual(3, parsed.cars.Count);
            Assert.IsTrue(parsed.cars[1].isMystery);
            Assert.IsTrue(validation.IsValid, string.Join("; ", validation.Errors));
        }

        [Test]
        public void ElevatorColorCountsAcrossBoardAndFloors_ValidatedForDivisibilityByThree()
        {
            var validLevel = new LevelData
            {
                levelId = 10,
                levelName = "Valid Elevator",
                width = 4,
                height = 4,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 1, y = 1, color = "Red" },
                    new CarSpawnData { x = 2, y = 1, color = "Red" }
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
                                    new ElevatorCarSpawnData { localX = 0, localY = 0, color = "Red" }
                                }
                            }
                        }
                    }
                }
            };

            Assert.IsTrue(LevelValidator.Validate(validLevel).IsValid);

            // Adding 1 Blue car makes Blue count = 1 (not divisible by 3) -> must fail
            validLevel.elevators[0].floors[0].cars.Add(
                new ElevatorCarSpawnData { localX = 1, localY = 0, color = "Blue" });

            Assert.IsFalse(LevelValidator.Validate(validLevel).IsValid);
        }

        [Test]
        public void DarkZoneWithSwitchInsideLockedSelf_FailsValidation()
        {
            var invalidLevel = new LevelData
            {
                levelId = 11,
                levelName = "Bad Switch",
                width = 4,
                height = 4,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 1, color = "Red" },
                    new CarSpawnData { x = 3, y = 1, color = "Red" }
                },
                darkZones = new List<DarkZoneSpawnData>
                {
                    new DarkZoneSpawnData
                    {
                        x = 2,
                        y = 0,
                        width = 2,
                        height = 3,
                        switchX = 2,
                        switchY = 1,
                        lockCarsWhileDark = true
                    }
                }
            };

            Assert.IsFalse(LevelValidator.Validate(invalidLevel).IsValid);
        }

        [Test]
        public void ColorGateWithInvalidColor_FailsValidation()
        {
            var invalidLevel = new LevelData
            {
                levelId = 12,
                levelName = "Bad Gate",
                width = 3,
                height = 3,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 1, y = 0, color = "Red" },
                    new CarSpawnData { x = 2, y = 0, color = "Red" }
                },
                colorGates = new List<ColorGateSpawnData>
                {
                    new ColorGateSpawnData { x = 1, y = 2, allowedColor = "Magenta" }
                }
            };

            Assert.IsFalse(LevelValidator.Validate(invalidLevel).IsValid);
        }

        [Test]
        public void LevelSolver_SolvesSimpleValidLevel()
        {
            var level = new LevelData
            {
                levelId = 20,
                levelName = "Simple Solvable",
                width = 3,
                height = 3,
                trayCapacity = 7,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 2, color = "Red" },
                    new CarSpawnData { x = 1, y = 2, color = "Red" },
                    new CarSpawnData { x = 2, y = 2, color = "Red" }
                }
            };

            LevelSolveResult result = LevelSolver.Solve(level);
            Assert.IsTrue(result.IsValid);
            Assert.IsTrue(result.IsSolvable);
            Assert.AreEqual(3, result.SolutionCarIds.Count);
        }

        [Test]
        public void LevelSolver_DetectsUnsolvableLevel()
        {
            // Row y=1 is completely walled off so top Red cars can never exit,
            // while bottom 2 Red cars are movable initially (passes static validator, fails solver).
            var level = new LevelData
            {
                levelId = 21,
                levelName = "Trapped Unsolvable",
                width = 3,
                height = 3,
                trayCapacity = 7,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 0, color = "Red" },
                    new CarSpawnData { x = 0, y = 2, color = "Red" },
                    new CarSpawnData { x = 1, y = 2, color = "Red" }
                },
                walls = new List<CellCoordData>
                {
                    new CellCoordData { x = 0, y = 1 },
                    new CellCoordData { x = 1, y = 1 },
                    new CellCoordData { x = 2, y = 1 }
                }
            };

            LevelSolveResult result = LevelSolver.Solve(level);
            Assert.IsTrue(result.IsValid);
            Assert.IsFalse(result.IsSolvable);
            Assert.IsFalse(result.HitSearchBudget);
        }

        [Test]
        public void DisconnectedDarkZoneOrElevator_FailsValidation()
        {
            var level = new LevelData
            {
                levelId = 22,
                levelName = "Disconnected Zone",
                width = 4,
                height = 4,
                cars = new List<CarSpawnData>
                {
                    new CarSpawnData { x = 0, y = 3, color = "Red" },
                    new CarSpawnData { x = 1, y = 3, color = "Red" },
                    new CarSpawnData { x = 2, y = 3, color = "Red" }
                },
                darkZones = new List<DarkZoneSpawnData>
                {
                    new DarkZoneSpawnData
                    {
                        cells = new List<CellCoordData>
                        {
                            new CellCoordData { x = 0, y = 0 },
                            new CellCoordData { x = 2, y = 0 } // disconnected gap at (1,0)
                        },
                        switchX = 0,
                        switchY = 3,
                        lockCarsWhileDark = true
                    }
                }
            };

            LevelValidationResult val = LevelValidator.Validate(level);
            Assert.IsFalse(val.IsValid);
        }
    }
}
