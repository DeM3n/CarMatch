using System;
using System.Collections.Generic;

namespace CarMatch.Core
{
    [Serializable]
    public class LevelData
    {
        public int levelId;
        public string levelName;
        public int width;
        public int height;
        public int trayCapacity = 7;
        public List<CarSpawnData> cars = new List<CarSpawnData>();
        public List<CellCoordData> walls = new List<CellCoordData>();
        public List<CellCoordData> crates = new List<CellCoordData>();
        public List<TunnelSpawnData> tunnels = new List<TunnelSpawnData>();
    }

    [Serializable]
    public class CarSpawnData
    {
        public int x;
        public int y;
        public string color;
        public bool isMystery;
    }

    [Serializable]
    public class CellCoordData
    {
        public int x;
        public int y;
    }

    [Serializable]
    public class TunnelSpawnData
    {
        public int x;
        public int y;
        public string spawnDirection;
        public List<string> queue = new List<string>();
    }
}
