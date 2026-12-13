using System;
using Incremental.Backend.Definitions;

namespace Incremental.Backend.World
{
    public enum TreeGrowthStage
    {
        Growing = 0,
        Mature = 1
    }

    [Serializable]
    public class PlantedTree
    {
        public string InstanceId;
        public string TreeDefId;
        public int PlanterPlayerId;
        public float WorldX;
        public float WorldZ;
        public float GrowthProgress01;
        public TreeGrowthStage Stage;
        public float OxygenArea;
        public float Size;

        public static PlantedTree Create(TreeDefinition def, int planterId, float x, float z)
        {
            return new PlantedTree
            {
                InstanceId = Guid.NewGuid().ToString("N"),
                TreeDefId = def.Id,
                PlanterPlayerId = planterId,
                WorldX = x,
                WorldZ = z,
                GrowthProgress01 = 0f,
                Stage = TreeGrowthStage.Growing,
                OxygenArea = def.OxygenArea,
                Size = def.Size
            };
        }

        public bool TickGrowth(float dt, float growthSeconds)
        {
            if (Stage == TreeGrowthStage.Mature || growthSeconds <= 0f) return false;
            GrowthProgress01 = Math.Min(1f, GrowthProgress01 + dt / growthSeconds);
            if (GrowthProgress01 < 1f) return false;
            Stage = TreeGrowthStage.Mature;
            return true;
        }

        public float CurrentOxygenContribution =>
            Stage == TreeGrowthStage.Mature ? OxygenArea : OxygenArea * GrowthProgress01 * 0.25f;
    }
}
