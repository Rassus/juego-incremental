using System;
using System.Collections.Generic;
using Incremental.Backend.Definitions;
using Incremental.Backend.World;

namespace Incremental.Backend.Core
{
    [Serializable]
    public class AmazorraSaveData
    {
        public long savedUnixMs;
        public WorldSaveData world = new();
        public List<PlayerSaveData> players = new();
    }

    [Serializable]
    public class WorldSaveData
    {
        public int highestUnlockedBiomeIndex;
        public double totalOxygen;
        public double totalTreesPlanted;
        public double bioElectricEnergy;
        public bool bioElectricGeneratorOwned;
        public List<PlantedTree> trees = new();
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int id;
        public string displayName;
        public double scrap;
        public List<StringDoubleEntry> minerals = new();
        public List<StringIntEntry> seeds = new();
        public List<int> ownedTools = new();
        public int equippedTool;
        public bool hasBioElectricGenerator;
    }

    [Serializable]
    public class StringDoubleEntry
    {
        public string key;
        public double value;
    }

    [Serializable]
    public class StringIntEntry
    {
        public string key;
        public int value;
    }
}
