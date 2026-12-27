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
        public double robotOxygen;
        public List<PlantedTree> trees = new();
    }

    [Serializable]
    public class PlayerSaveData
    {
        public int id;
        public string displayName;
        public double scrap;
        public double credits;
        public List<StringDoubleEntry> minerals = new();
        public List<StringIntEntry> seeds = new();
        public List<int> ownedTools = new();
        public int equippedTool;
        public bool hasBioElectricGenerator;
        public RobotLoadoutSave robot = new();
        public List<string> ownedPartIds = new();
        public List<string> unlockedIds = new();
        public List<ConstructedRobotSave> helperRobots = new();
    }

    [Serializable]
    public class RobotLoadoutSave
    {
        public string chassisId;
        public string rightArmId;
        public string leftArmId;
        public string chestId;
        public string headId;
        public string legsId;
        public string inventoryId;
        public string portableRefinerId;
        public string seedBeltId;
        public float battery;
    }

    [Serializable]
    public class ConstructedRobotSave
    {
        public string instanceId;
        public string definitionId;
        public RobotLoadoutSave loadout = new();
        public float workElapsed;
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
