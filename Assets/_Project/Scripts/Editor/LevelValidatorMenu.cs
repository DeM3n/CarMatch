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
                LevelValidationResult result = LevelValidator.Validate(level);
                if (result.IsValid)
                {
                    Debug.Log($"[CarMatch] Level {level.levelId} ('{level.levelName}') PASSED validation.");
                }
                else
                {
                    invalidCount++;
                    Debug.LogError(
                        $"[CarMatch] Level {level.levelId} ('{level.levelName}') FAILED validation:\n- "
                        + string.Join("\n- ", result.Errors));
                }

                for (int w = 0; w < result.Warnings.Count; w++)
                {
                    Debug.LogWarning($"[CarMatch] Level {level.levelId} warning: {result.Warnings[w]}");
                }
            }

            if (invalidCount == 0)
            {
                Debug.Log($"[CarMatch] All {levels.Count} level(s) are VALID.");
            }
        }
    }
}
