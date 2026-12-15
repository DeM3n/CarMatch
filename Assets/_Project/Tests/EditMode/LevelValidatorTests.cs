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
    }
}
