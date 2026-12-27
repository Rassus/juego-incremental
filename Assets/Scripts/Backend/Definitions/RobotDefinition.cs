using UnityEngine;

namespace Incremental.Backend.Definitions
{
    [CreateAssetMenu(fileName = "Robot", menuName = "Amazorra/Backend/Robot")]
    public class RobotDefinition : ScriptableObject
    {
        [SerializeField] private string id = "robot";
        [SerializeField] private string displayName = "Robot";
        [SerializeField] private string description = "Chasis del robot.";
        [SerializeField] private bool isPlayerChassis = true;
        [SerializeField] private int unlockBiomeIndex;
        [SerializeField] private bool unlockedByDefault = true;
        [SerializeField] private double shopCostScrap = 0d;
        [SerializeField] private double buildCostScrap = 40d;
        [SerializeField, Min(0.1f)] private float helperWorkIntervalSeconds = 4f;
        [SerializeField, Min(0)] private int helperTrashPerCycle = 1;
        [SerializeField, Min(0)] private int helperTreesPerCycle = 0;
        [SerializeField, Min(0f)] private float helperOxygenPerSecond = 0.02f;
        [SerializeField] private string defaultRightArmId = "right_arm_mk1";
        [SerializeField] private string defaultLeftArmId = "left_arm_mk1";
        [SerializeField] private string defaultChestId = "chest_mk1";
        [SerializeField] private string defaultHeadId = "head_mk1";
        [SerializeField] private string defaultLegsId = "legs_mk1";
        [SerializeField] private string defaultInventoryId = "inventory_mk1";
        [SerializeField] private string defaultPortableRefinerId = "portable_refiner_mk1";
        [SerializeField] private string defaultSeedBeltId = "seed_belt_mk1";

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public string Description => description;
        public bool IsPlayerChassis => isPlayerChassis;
        public int UnlockBiomeIndex => unlockBiomeIndex;
        public bool UnlockedByDefault => unlockedByDefault;
        public double ShopCostScrap => shopCostScrap;
        public double BuildCostScrap => buildCostScrap;
        public float HelperWorkIntervalSeconds => helperWorkIntervalSeconds;
        public int HelperTrashPerCycle => helperTrashPerCycle;
        public int HelperTreesPerCycle => helperTreesPerCycle;
        public float HelperOxygenPerSecond => helperOxygenPerSecond;

        public string GetDefaultPartId(RobotSlot slot)
        {
            return slot switch
            {
                RobotSlot.RightArm => defaultRightArmId,
                RobotSlot.LeftArm => defaultLeftArmId,
                RobotSlot.Chest => defaultChestId,
                RobotSlot.Head => defaultHeadId,
                RobotSlot.Legs => defaultLegsId,
                RobotSlot.Inventory => defaultInventoryId,
                RobotSlot.PortableRefiner => defaultPortableRefinerId,
                RobotSlot.SeedBelt => defaultSeedBeltId,
                _ => defaultRightArmId
            };
        }

        public void ApplyRuntime(
            string robotId,
            string name,
            string desc,
            bool playerChassis,
            int unlockBiome,
            bool unlocked,
            double shopCost,
            double buildCost,
            float workInterval,
            int trashPerCycle,
            int treesPerCycle,
            float oxygenPerSecond)
        {
            id = robotId;
            displayName = name;
            description = desc;
            isPlayerChassis = playerChassis;
            unlockBiomeIndex = unlockBiome;
            unlockedByDefault = unlocked;
            shopCostScrap = shopCost;
            buildCostScrap = buildCost;
            helperWorkIntervalSeconds = workInterval;
            helperTrashPerCycle = trashPerCycle;
            helperTreesPerCycle = treesPerCycle;
            helperOxygenPerSecond = oxygenPerSecond;
        }

        public void ApplyDefaultParts(
            string rightArm,
            string leftArm,
            string chest,
            string head,
            string legs,
            string inventory,
            string portableRefiner,
            string seedBelt)
        {
            defaultRightArmId = rightArm;
            defaultLeftArmId = leftArm;
            defaultChestId = chest;
            defaultHeadId = head;
            defaultLegsId = legs;
            defaultInventoryId = inventory;
            defaultPortableRefinerId = portableRefiner;
            defaultSeedBeltId = seedBelt;
        }
    }
}
