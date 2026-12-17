using System.Collections.Generic;
using System.Text;

namespace CarMatch.Core
{
    public class LevelSolveResult
    {
        public bool IsValid { get; set; }
        public bool IsSolvable { get; set; }
        public bool HitSearchBudget { get; set; }
        public int ExploredStates { get; set; }
        public LevelValidationResult Validation { get; set; }
        public List<int> SolutionCarIds { get; } = new List<int>();
        public string Summary { get; set; }
    }

    public static class LevelSolver
    {
        public const int DefaultMaxStates = 20000;

        public static LevelSolveResult Solve(LevelData level, int maxStates = DefaultMaxStates)
        {
            var result = new LevelSolveResult();
            LevelValidationResult validation = LevelValidator.Validate(level);
            result.Validation = validation;
            result.IsValid = validation.IsValid;

            if (!validation.IsValid)
            {
                result.IsSolvable = false;
                result.Summary = $"Validation failed with {validation.Errors.Count} error(s).";
                return result;
            }

            if (maxStates < 1)
            {
                maxStates = DefaultMaxStates;
            }

            var visited = new HashSet<string>();
            var moveHistory = new List<int>();
            int explored = 0;

            bool solved = Search(level, moveHistory, visited, ref explored, maxStates, result.SolutionCarIds);
            result.ExploredStates = explored;
            result.IsSolvable = solved;
            result.HitSearchBudget = !solved && explored >= maxStates;

            if (solved)
            {
                result.Summary = $"Solvable in {result.SolutionCarIds.Count} move(s) (explored {explored} state(s)).";
            }
            else if (result.HitSearchBudget)
            {
                result.Summary = $"No solution found within search budget ({maxStates} states explored).";
            }
            else
            {
                result.Summary = $"Unsolvable (exhausted all {explored} reachable state(s)).";
            }

            return result;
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
            GameSession session = Replay(level, moveHistory);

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

            var trayColorCounts = new Dictionary<CarColor, int>();
            for (int i = 0; i < session.Tray.Items.Count; i++)
            {
                CarColor color = session.Tray.Items[i].Color;
                trayColorCounts.TryGetValue(color, out int count);
                trayColorCounts[color] = count + 1;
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
