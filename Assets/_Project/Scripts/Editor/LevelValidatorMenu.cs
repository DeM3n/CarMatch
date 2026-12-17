using System.Collections.Generic;
using CarMatch.Core;
using CarMatch.Data;
using UnityEditor;
using UnityEngine;

namespace CarMatch.Editor
{
    public static class LevelValidatorMenu
    {
        [MenuItem("Tools/Car Match/Validate All Levels")]
        public static void ValidateAllLevels()
        {
            IReadOnlyList<LevelData> levels = LevelRepository.LoadAllLevels();
            if (levels.Count == 0)
            {
                Debug.LogWarning("[CarMatch] No level JSON files found in Assets/Resources/Levels/.");
                return;
            }

            int invalidCount = 0;
            for (int i = 0; i < levels.Count; i++)
            {
                LevelData level = levels[i];
                LevelSolveResult solve = LevelSolver.Solve(level);
                LevelValidationResult result = solve.Validation;
                if (solve.IsValid && solve.IsSolvable)
                {
                    Debug.Log($"[CarMatch] Level {level.levelId} ('{level.levelName}') PASSED: {solve.Summary}");
                }
                else
                {
                    invalidCount++;
                    string details = !result.IsValid
                        ? "\n- " + string.Join("\n- ", result.Errors)
                        : " " + solve.Summary;
                    Debug.LogError(
                        $"[CarMatch] Level {level.levelId} ('{level.levelName}') FAILED:{details}");
                }

                for (int w = 0; w < result.Warnings.Count; w++)
                {
                    Debug.LogWarning($"[CarMatch] Level {level.levelId} warning: {result.Warnings[w]}");
                }
            }

            if (invalidCount == 0)
            {
                Debug.Log($"[CarMatch] All {levels.Count} level(s) are VALID and SOLVABLE.");
            }
        }
    }
}
