using System.Collections.Generic;
using CarMatch.Core;
using CarMatch.Data;
using NUnit.Framework;

namespace CarMatch.Tests
{
    public class LevelResourcesTests
    {
        [Test]
        public void AllResourceLevels_LoadSortedWithUniqueIds()
        {
            IReadOnlyList<LevelData> levels = LevelRepository.LoadAllLevels();

            Assert.GreaterOrEqual(levels.Count, 5, "Expected at least 5 level JSON files in Assets/Resources/Levels/.");

            var seenIds = new HashSet<int>();
            int previousId = 0;
            for (int i = 0; i < levels.Count; i++)
            {
                LevelData level = levels[i];
                Assert.IsTrue(seenIds.Add(level.levelId), $"Duplicate levelId {level.levelId}.");
                Assert.Greater(level.levelId, previousId, "Levels must be sorted ascending by levelId.");
                previousId = level.levelId;
            }
        }

        [Test]
        public void AllResourceLevels_PassLevelValidator()
        {
            IReadOnlyList<LevelData> levels = LevelRepository.LoadAllLevels();
            Assert.IsNotEmpty(levels);

            for (int i = 0; i < levels.Count; i++)
            {
                LevelData level = levels[i];
                LevelValidationResult result = LevelValidator.Validate(level);
                Assert.IsTrue(
                    result.IsValid,
                    $"Level {level.levelId} ('{level.levelName}') failed validation: {string.Join("; ", result.Errors)}");
            }
        }

        [Test]
        public void AllResourceLevels_AreSolvable()
        {
            IReadOnlyList<LevelData> levels = LevelRepository.LoadAllLevels();
            Assert.IsNotEmpty(levels);

            for (int i = 0; i < levels.Count; i++)
            {
                LevelData level = levels[i];
                LevelSolveResult solve = LevelSolver.Solve(level, maxStates: 20000);
                Assert.IsTrue(
                    solve.IsSolvable,
                    $"Level {level.levelId} ('{level.levelName}') failed solver: {solve.Summary}");
                Assert.Greater(solve.SolutionCarIds.Count, 0);
            }
        }
    }
}
