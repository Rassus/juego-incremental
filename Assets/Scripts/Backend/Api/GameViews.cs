using System.Collections.Generic;
using Incremental.Backend.Definitions;
using Incremental.Backend.Planting;
using Incremental.Backend.Session;
using Incremental.Backend.World;

namespace Incremental.Backend.Api
{
    public interface IWorldView
    {
        int HighestUnlockedBiomeIndex { get; }
        double TotalOxygen { get; }
        double TotalTreesPlanted { get; }
        double GoalProgress01 { get; }
        double BioElectricEnergy { get; }
        bool BioElectricGeneratorOwned { get; }
        IReadOnlyList<PlantedTree> Trees { get; }
    }

    public interface IPlayerView
    {
        PlayerId Id { get; }
        string DisplayName { get; }
        double Scrap { get; }
        double Credits { get; }
        ToolId EquippedTool { get; }
        bool HasBioElectricGenerator { get; }
        bool IsPlanting { get; }
        PlantStep CurrentPlantStep { get; }
        bool IsCleaning { get; }
        int GetSeedCount(string treeId);
        bool OwnsTool(ToolId tool);
        float Battery { get; }
        string GetEquippedPartId(RobotSlot slot);
        bool OwnsPart(string partId);
        int HelperRobotCount { get; }
    }

    public interface ILobbyView
    {
        bool IsActive { get; }
        bool IsHost { get; }
        int PlayerCount { get; }
        int MaxPlayers { get; }
        IReadOnlyList<ILobbyPlayerView> Players { get; }
    }

    public interface ILobbyPlayerView
    {
        PlayerId Id { get; }
        string DisplayName { get; }
        bool IsHost { get; }
    }

    public sealed class WorldView : IWorldView
    {
        private readonly WorldState world;
        public WorldView(WorldState world) => this.world = world;

        public int HighestUnlockedBiomeIndex => world.HighestUnlockedBiomeIndex;
        public double TotalOxygen => world.TotalOxygen;
        public double TotalTreesPlanted => world.TotalTreesPlanted;
        public double GoalProgress01 => world.GoalProgress01;
        public double BioElectricEnergy => world.BioElectricEnergy;
        public bool BioElectricGeneratorOwned => world.BioElectricGeneratorOwned;
        public IReadOnlyList<PlantedTree> Trees => world.Trees;
    }

    public sealed class PlayerView : IPlayerView
    {
        private readonly Incremental.Backend.Player.PlayerState player;
        public PlayerView(Incremental.Backend.Player.PlayerState player) => this.player = player;

        public PlayerId Id => player.Id;
        public string DisplayName => player.DisplayName;
        public double Scrap => player.Scrap;
        public double Credits => player.Credits;
        public ToolId EquippedTool => player.EquippedTool;
        public bool HasBioElectricGenerator => player.HasBioElectricGenerator;
        public bool IsPlanting => player.ActivePlanting != null && player.ActivePlanting.IsActive;
        public PlantStep CurrentPlantStep =>
            player.ActivePlanting != null ? player.ActivePlanting.Step : PlantStep.Done;
        public bool IsCleaning => player.ActiveClean != null && player.ActiveClean.IsActive;
        public int GetSeedCount(string treeId) => player.GetSeedCount(treeId);
        public bool OwnsTool(ToolId tool) => player.OwnsTool(tool);
        public float Battery => player.Robot != null ? player.Robot.Battery : 0f;
        public string GetEquippedPartId(RobotSlot slot) =>
            player.Robot != null ? player.Robot.GetPartId(slot) : null;
        public bool OwnsPart(string partId) => player.OwnsPart(partId);
        public int HelperRobotCount => player.HelperRobots != null ? player.HelperRobots.Count : 0;
    }
}
