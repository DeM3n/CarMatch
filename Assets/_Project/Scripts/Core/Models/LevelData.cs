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
        public List<CrateSpawnData> crates = new List<CrateSpawnData>();
        public List<TunnelSpawnData> tunnels = new List<TunnelSpawnData>();
        public List<ElevatorSpawnData> elevators = new List<ElevatorSpawnData>();
        public List<DarkZoneSpawnData> darkZones = new List<DarkZoneSpawnData>();
        public List<ColorGateSpawnData> colorGates = new List<ColorGateSpawnData>();
    }

    [Serializable]
    public class ColorGateSpawnData
    {
        public int x;
        public int y;
        public string allowedColor;
    }

    [Serializable]
    public class DarkZoneSpawnData
    {
        public int x;
        public int y;
        public int width;
        public int height;
        public int switchX;
        public int switchY;
        public bool lockCarsWhileDark = true;
    }

    [Serializable]
    public class ElevatorSpawnData
    {
        public int x;
        public int y;
        public int width;
        public int height;
        public List<ElevatorFloorData> floors = new List<ElevatorFloorData>();
    }

    [Serializable]
    public class ElevatorFloorData
    {
        public List<ElevatorCarSpawnData> cars = new List<ElevatorCarSpawnData>();
    }

    [Serializable]
    public class ElevatorCarSpawnData
    {
        public int localX;
        public int localY;
        public string color;
        public bool isMystery;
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
    public class CrateSpawnData
    {
        public int x;
        public int y;
        public string hiddenColor;
    }

    [Serializable]
    public class TunnelSpawnData
    {
        public int x;
        public int y;
        public string spawnDirection;
        public bool rotateClockwiseOnSpawn;
        public List<string> queue = new List<string>();
    }
}
