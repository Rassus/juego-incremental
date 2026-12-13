using System;
using Incremental.Backend.Definitions;
using Incremental.Backend.Session;

namespace Incremental.Backend.Network
{
    public enum GameCommandType : byte
    {
        CleanScrap = 1,
        StartPlant = 2,
        Buy = 3,
        EquipTool = 4,
        RefineScrap = 5
    }

    [Serializable]
    public struct GameCommand
    {
        public GameCommandType Type;
        public int PlayerId;
        public string StringArg;
        public float X;
        public float Z;
        public int IntArg;

        public static GameCommand CleanScrap(PlayerId player) => new()
        {
            Type = GameCommandType.CleanScrap,
            PlayerId = player.Value
        };

        public static GameCommand StartPlant(PlayerId player, string treeId, float x, float z) => new()
        {
            Type = GameCommandType.StartPlant,
            PlayerId = player.Value,
            StringArg = treeId,
            X = x,
            Z = z
        };

        public static GameCommand Buy(PlayerId player, string shopItemId) => new()
        {
            Type = GameCommandType.Buy,
            PlayerId = player.Value,
            StringArg = shopItemId
        };

        public static GameCommand EquipTool(PlayerId player, ToolId tool) => new()
        {
            Type = GameCommandType.EquipTool,
            PlayerId = player.Value,
            IntArg = (int)tool
        };

        public static GameCommand RefineScrap(PlayerId player, string scrapId) => new()
        {
            Type = GameCommandType.RefineScrap,
            PlayerId = player.Value,
            StringArg = scrapId
        };
    }
}
