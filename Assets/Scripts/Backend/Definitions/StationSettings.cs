using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "StationSettings", menuName = "Amazorra/Backend/Station Settings")]
    public class StationSettings : ScriptableObject
    {
        [Header("Taller")]
        [SerializeField, Min(0f)] private float workshopCraftSeconds = 2f;
        [SerializeField] private double helperRobotBuildCostScrap = 40d;
        [SerializeField, Min(1)] private int maxHelperRobots = 4;

        [Header("Tienda")]
        [SerializeField] private double scrapSellMultiplier = 1d;
        [SerializeField] private double unlockPartCostScrap = 20d;
        [SerializeField] private double unlockRobotCostScrap = 35d;

        [Header("Recarga")]
        [SerializeField, Min(0.1f)] private float rechargePerSecond = 25f;
        [SerializeField] private double rechargeCostScrapPerTick = 0d;

        [Header("Mejoras")]
        [SerializeField, Min(0f)] private float upgradeSeconds = 2.5f;
        [SerializeField, Min(1f)] private float upgradeCostMultiplier = 1f;

        [Header("Interacción")]
        [SerializeField, Min(0.5f)] private float stationUseRange = 8f;

        public float WorkshopCraftSeconds => workshopCraftSeconds;
        public double HelperRobotBuildCostScrap => helperRobotBuildCostScrap;
        public int MaxHelperRobots => maxHelperRobots;
        public double ScrapSellMultiplier => scrapSellMultiplier;
        public double UnlockPartCostScrap => unlockPartCostScrap;
        public double UnlockRobotCostScrap => unlockRobotCostScrap;
        public float RechargePerSecond => rechargePerSecond;
        public double RechargeCostScrapPerTick => rechargeCostScrapPerTick;
        public float UpgradeSeconds => upgradeSeconds;
        public float UpgradeCostMultiplier => upgradeCostMultiplier;
        public float StationUseRange => stationUseRange;

        public void ApplyRuntime(
            float craftSeconds,
            double helperCost,
            int maxHelpers,
            double sellMultiplier,
            double unlockPartCost,
            double unlockRobotCost,
            float rechargeRate,
            double rechargeCost,
            float upgradeDuration,
            float upgradeMultiplier,
            float useRange)
        {
            workshopCraftSeconds = craftSeconds;
            helperRobotBuildCostScrap = helperCost;
            maxHelperRobots = maxHelpers;
            scrapSellMultiplier = sellMultiplier;
            unlockPartCostScrap = unlockPartCost;
            unlockRobotCostScrap = unlockRobotCost;
            rechargePerSecond = rechargeRate;
            rechargeCostScrapPerTick = rechargeCost;
            upgradeSeconds = upgradeDuration;
            upgradeCostMultiplier = upgradeMultiplier;
            stationUseRange = useRange;
        }
    }
}
