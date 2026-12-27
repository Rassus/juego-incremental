using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "RobotPart", menuName = "Amazorra/Backend/Robot Part")]
    public class RobotPartDefinition : ScriptableObject
    {
        [Header("Identidad")]
        [SerializeField] private string id = "part";
        [SerializeField] private string displayName = "Parte";
        [SerializeField] private string description = "Mejora del robot.";
        [SerializeField] private RobotSlot slot = RobotSlot.RightArm;
        [SerializeField, Min(1)] private int tier = 1;
        [SerializeField] private int unlockBiomeIndex;
        [SerializeField] private bool unlockedByDefault = true;

        [Header("Costos")]
        [SerializeField] private double shopCostScrap = 10d;
        [SerializeField] private double craftCostScrap = 8d;
        [SerializeField] private double upgradeCostScrap = 15d;
        [SerializeField] private string nextTierPartId;

        [Header("Brazos")]
        [SerializeField, Min(0.05f)] private float digDurationSeconds = 5f;
        [SerializeField, Min(0.05f)] private float pickupCadenceSeconds = 1f;
        [SerializeField, Min(1)] private int trashPerPickup = 1;
        [SerializeField, Min(0.1f)] private float hammerDamage = 1f;
        [SerializeField, Min(0.05f)] private float hammerCadenceSeconds = 1f;
        [SerializeField, Min(0f)] private float hammerStaminaCost = 10f;
        [SerializeField, Min(0f)] private float hammerImpactRadius = 0.75f;
        [SerializeField, Min(1)] private int hammerMaximumTargets = 1;

        [Header("Pecho (batería)")]
        [SerializeField, Min(1f)] private float batteryCapacity = 100f;
        [SerializeField, Min(0f)] private float batteryRegenPerSecond = 10f;
        [SerializeField, Min(0f)] private float rechargePerSecond = 25f;

        [Header("Cabeza (oxígeno)")]
        [SerializeField, Min(0f)] private float oxygenPerSecond = 0.05f;
        [SerializeField, Min(0f)] private float oxygenFromTreesMultiplier = 1f;

        [Header("Piernas")]
        [SerializeField, Min(0.1f)] private float moveSpeed = 5f;

        [Header("Inventario")]
        [SerializeField, Min(1)] private int trashCapacity = 10;
        [SerializeField, Min(1)] private int materialCapacity = 20;

        [Header("Refinador portátil")]
        [SerializeField, Min(1)] private int refineBatchSize = 4;
        [SerializeField, Min(0.1f)] private float refineDurationSeconds = 4f;
        [SerializeField, Min(1)] private int scrapPerTrash = 1;

        [Header("Cinturón de semillas")]
        [SerializeField, Min(1)] private int seedCapacity = 10;
        [SerializeField, Min(0.1f)] private float plantSpeedMultiplier = 1f;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public string Description => description;
        public RobotSlot Slot => slot;
        public int Tier => tier;
        public int UnlockBiomeIndex => unlockBiomeIndex;
        public bool UnlockedByDefault => unlockedByDefault;
        public double ShopCostScrap => shopCostScrap;
        public double CraftCostScrap => craftCostScrap;
        public double UpgradeCostScrap => upgradeCostScrap;
        public string NextTierPartId => nextTierPartId;
        public float DigDurationSeconds => digDurationSeconds;
        public float PickupCadenceSeconds => pickupCadenceSeconds;
        public int TrashPerPickup => trashPerPickup;
        public float HammerDamage => hammerDamage;
        public float HammerCadenceSeconds => hammerCadenceSeconds;
        public float HammerStaminaCost => hammerStaminaCost;
        public float HammerImpactRadius => hammerImpactRadius;
        public int HammerMaximumTargets => hammerMaximumTargets;
        public float BatteryCapacity => batteryCapacity;
        public float BatteryRegenPerSecond => batteryRegenPerSecond;
        public float RechargePerSecond => rechargePerSecond;
        public float OxygenPerSecond => oxygenPerSecond;
        public float OxygenFromTreesMultiplier => oxygenFromTreesMultiplier;
        public float MoveSpeed => moveSpeed;
        public int TrashCapacity => trashCapacity;
        public int MaterialCapacity => materialCapacity;
        public int RefineBatchSize => refineBatchSize;
        public float RefineDurationSeconds => refineDurationSeconds;
        public int ScrapPerTrash => scrapPerTrash;
        public int SeedCapacity => seedCapacity;
        public float PlantSpeedMultiplier => plantSpeedMultiplier;

        public void ApplyRuntime(
            string partId,
            string name,
            string desc,
            RobotSlot partSlot,
            int partTier,
            int unlockBiome,
            bool unlocked,
            double shopCost,
            double craftCost,
            double upgradeCost,
            string nextPartId)
        {
            id = partId;
            displayName = name;
            description = desc;
            slot = partSlot;
            tier = partTier;
            unlockBiomeIndex = unlockBiome;
            unlockedByDefault = unlocked;
            shopCostScrap = shopCost;
            craftCostScrap = craftCost;
            upgradeCostScrap = upgradeCost;
            nextTierPartId = nextPartId;
        }

        public void ApplyArmStats(
            float digDuration,
            float pickupCadence,
            int pickupAmount,
            float damage,
            float cadence,
            float staminaCost,
            float radius,
            int maxTargets)
        {
            digDurationSeconds = digDuration;
            pickupCadenceSeconds = pickupCadence;
            trashPerPickup = pickupAmount;
            hammerDamage = damage;
            hammerCadenceSeconds = cadence;
            hammerStaminaCost = staminaCost;
            hammerImpactRadius = radius;
            hammerMaximumTargets = maxTargets;
        }

        public void ApplyChestStats(float capacity, float regen, float recharge)
        {
            batteryCapacity = capacity;
            batteryRegenPerSecond = regen;
            rechargePerSecond = recharge;
        }

        public void ApplyHeadStats(float oxygenRate, float treeMultiplier)
        {
            oxygenPerSecond = oxygenRate;
            oxygenFromTreesMultiplier = treeMultiplier;
        }

        public void ApplyLegStats(float speed) => moveSpeed = speed;

        public void ApplyInventoryStats(int trash, int materials)
        {
            trashCapacity = trash;
            materialCapacity = materials;
        }

        public void ApplyRefinerStats(int batch, float duration, int scrapYield)
        {
            refineBatchSize = batch;
            refineDurationSeconds = duration;
            scrapPerTrash = scrapYield;
        }

        public void ApplySeedBeltStats(int capacity, float plantMultiplier)
        {
            seedCapacity = capacity;
            plantSpeedMultiplier = plantMultiplier;
        }
    }
}
