using System.Collections.Generic;
using System.Text;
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
                bool solved = TrySolveLevel(level, maxStates: 20000, out List<int> solution);
                Assert.IsTrue(
                    solved,
                    $"Level {level.levelId} ('{level.levelName}') could not be solved within search budget.");
                Assert.Greater(solution.Count, 0);
            }
        }

        private static bool TrySolveLevel(LevelData level, int maxStates, out List<int> solution)
        {
            var visited = new HashSet<string>();
            int explored = 0;
            solution = new List<int>();
            return Search(level, new List<int>(), visited, ref explored, maxStates, solution);
        }

        private static bool Search(
            LevelData level,
            List<int> moveHistory,
            HashSet<string> visited,
            ref int explored,
            int maxStates,
            List<int> solution)
        {
            if (explored >= maxStates)
            {
                return false;
            }

            explored++;
            var session = Replay(level, moveHistory);

            if (session.Status == GameStatus.Won)
            {
                solution.Clear();
                solution.AddRange(moveHistory);
                return true;
            }

            if (session.Status != GameStatus.Playing)
            {
                return false;
            }

            string signature = ComputeSignature(session);
            if (!visited.Add(signature))
            {
                return false;
            }

            // Collect movable cars and prioritize colors that already exist in the tray (match-first heuristic)
            var trayColorCounts = new Dictionary<CarColor, int>();
            for (int i = 0; i < session.Tray.Items.Count; i++)
            {
                CarColor c = session.Tray.Items[i].Color;
                trayColorCounts.TryGetValue(c, out int count);
                trayColorCounts[c] = count + 1;
            }

            var candidates = new List<CarModel>();
            foreach (CarModel car in session.Board.BoardCars)
            {
                if (car.IsMovable)
                {
                    candidates.Add(car);
                }
            }

            candidates.Sort((a, b) =>
            {
                trayColorCounts.TryGetValue(a.Color, out int countA);
                trayColorCounts.TryGetValue(b.Color, out int countB);
                int cmp = countB.CompareTo(countA);
                return cmp != 0 ? cmp : a.Id.CompareTo(b.Id);
            });

            for (int i = 0; i < candidates.Count; i++)
            {
                moveHistory.Add(candidates[i].Id);
                if (Search(level, moveHistory, visited, ref explored, maxStates, solution))
                {
                    return true;
                }
                moveHistory.RemoveAt(moveHistory.Count - 1);
            }

            return false;
        }

        private static GameSession Replay(LevelData level, List<int> moves)
        {
            var session = new GameSession(level);
            for (int i = 0; i < moves.Count; i++)
            {
                session.TrySelectCarImmediate(moves[i]);
            }
            return session;
        }

        private static string ComputeSignature(GameSession session)
        {
            var sb = new StringBuilder(128);
            var carIds = new List<int>();
            foreach (CarModel car in session.Board.BoardCars)
            {
                carIds.Add(car.Id);
            }
            carIds.Sort();

            for (int i = 0; i < carIds.Count; i++)
            {
                sb.Append(carIds[i]).Append(',');
            }

            sb.Append('|');
            for (int i = 0; i < session.Board.Tunnels.Count; i++)
            {
                sb.Append(session.Board.Tunnels[i].RemainingCount)
                  .Append(':')
                  .Append((int)session.Board.Tunnels[i].SpawnDirection)
                  .Append(',');
            }

            sb.Append('|');
            for (int i = 0; i < session.Board.Elevators.Count; i++)
            {
                sb.Append(session.Board.Elevators[i].RemainingFloors).Append(',');
            }

            sb.Append('|');
            for (int i = 0; i < session.Board.DarkZones.Count; i++)
            {
                sb.Append(session.Board.DarkZones[i].IsLit ? '1' : '0');
            }

            sb.Append('|').Append(session.Board.RemainingCrateCars).Append('|');
            for (int i = 0; i < session.Tray.Items.Count; i++)
            {
                sb.Append((int)session.Tray.Items[i].Color).Append(',');
            }

            return sb.ToString();
        }
    }
}
