using System;
using System.Collections.Generic;
using Incremental.Backend.Session;

namespace Incremental.Backend.World
{
    [Serializable]
    public class WorldState
    {
        public int HighestUnlockedBiomeIndex;
        public double TotalOxygen;
        public double TotalTreesPlanted;
        public double BioElectricEnergy;
        public bool BioElectricGeneratorOwned;
        public double RobotOxygen;
        public List<PlantedTree> Trees = new();

        public double GoalProgress01 =>
            SessionConfig.GlobalTreeGoal <= 0d
                ? 0d
                : Math.Min(1d, TotalTreesPlanted / SessionConfig.GlobalTreeGoal);

        public void RecalculateOxygen()
        {
            double sum = 0d;
            foreach (var tree in Trees)
                sum += tree.CurrentOxygenContribution;
            TotalOxygen = sum + RobotOxygen;
        }
    }
}
