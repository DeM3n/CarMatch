using System;
using System.Collections.Generic;
using CarMatch.Core;
using UnityEngine;

namespace CarMatch.Data
{
    public static class LevelRepository
    {
        public const string DefaultLevelsResourcePath = "Levels";

        public static IReadOnlyList<LevelData> LoadAllLevels(string resourcePath = DefaultLevelsResourcePath)
        {
            TextAsset[] assets = Resources.LoadAll<TextAsset>(resourcePath);
            var levels = new List<LevelData>(assets.Length);

            for (int i = 0; i < assets.Length; i++)
            {
                TextAsset asset = assets[i];
                if (asset == null || string.IsNullOrWhiteSpace(asset.text))
                {
                    Debug.LogWarning($"[LevelRepository] Skipped empty TextAsset in Resources/{resourcePath}.");
                    continue;
                }

                try
                {
                    LevelData data = ParseLevelJson(asset.text);
                    if (data != null)
                    {
                        levels.Add(data);
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[LevelRepository] Failed to parse level asset '{asset.name}': {ex.Message}");
                }
            }

            levels.Sort((a, b) => a.levelId.CompareTo(b.levelId));
            return levels;
        }

        public static LevelData ParseLevelJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new ArgumentException("Level JSON cannot be null or empty.", nameof(json));
            }

            LevelData data = JsonUtility.FromJson<LevelData>(json);
            if (data == null)
            {
                throw new FormatException("JsonUtility returned null while parsing LevelData.");
            }

            data.cars ??= new List<CarSpawnData>();
            data.walls ??= new List<CellCoordData>();
            data.crates ??= new List<CrateSpawnData>();
            data.tunnels ??= new List<TunnelSpawnData>();
            data.elevators ??= new List<ElevatorSpawnData>();
            data.darkZones ??= new List<DarkZoneSpawnData>();
            data.colorGates ??= new List<ColorGateSpawnData>();
            for (int i = 0; i < data.elevators.Count; i++)
            {
                data.elevators[i].floors ??= new List<ElevatorFloorData>();
                for (int f = 0; f < data.elevators[i].floors.Count; f++)
                {
                    data.elevators[i].floors[f].cars ??= new List<ElevatorCarSpawnData>();
                }
            }
            if (data.trayCapacity <= 0)
            {
                data.trayCapacity = 7;
            }

            return data;
        }
    }
}
