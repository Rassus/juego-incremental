using System;
using Incremental.Backend.Definitions;

namespace Incremental.Backend.Player
{
    [Serializable]
    public class RobotLoadout
    {
        public string ChassisId = "player_chassis";
        public string RightArmId = "right_arm_mk1";
        public string LeftArmId = "left_arm_mk1";
        public string ChestId = "chest_mk1";
        public string HeadId = "head_mk1";
        public string LegsId = "legs_mk1";
        public string InventoryId = "inventory_mk1";
        public string PortableRefinerId = "portable_refiner_mk1";
        public string SeedBeltId = "seed_belt_mk1";
        public float Battery = 100f;

        public string GetPartId(RobotSlot slot)
        {
            return slot switch
            {
                RobotSlot.RightArm => RightArmId,
                RobotSlot.LeftArm => LeftArmId,
                RobotSlot.Chest => ChestId,
                RobotSlot.Head => HeadId,
                RobotSlot.Legs => LegsId,
                RobotSlot.Inventory => InventoryId,
                RobotSlot.PortableRefiner => PortableRefinerId,
                RobotSlot.SeedBelt => SeedBeltId,
                _ => RightArmId
            };
        }

        public void SetPartId(RobotSlot slot, string partId)
        {
            if (string.IsNullOrWhiteSpace(partId)) return;
            switch (slot)
            {
                case RobotSlot.RightArm: RightArmId = partId; break;
                case RobotSlot.LeftArm: LeftArmId = partId; break;
                case RobotSlot.Chest: ChestId = partId; break;
                case RobotSlot.Head: HeadId = partId; break;
                case RobotSlot.Legs: LegsId = partId; break;
                case RobotSlot.Inventory: InventoryId = partId; break;
                case RobotSlot.PortableRefiner: PortableRefinerId = partId; break;
                case RobotSlot.SeedBelt: SeedBeltId = partId; break;
            }
        }

        public static RobotLoadout FromDefinition(RobotDefinition definition)
        {
            var loadout = new RobotLoadout();
            if (definition == null) return loadout;

            loadout.ChassisId = definition.Id;
            for (var i = 0; i < RobotSlotNames.Count; i++)
            {
                var slot = (RobotSlot)i;
                loadout.SetPartId(slot, definition.GetDefaultPartId(slot));
            }

            return loadout;
        }
    }

    [Serializable]
    public class ConstructedRobotState
    {
        public string InstanceId;
        public string DefinitionId;
        public RobotLoadout Loadout = new();
        public float WorkElapsed;
    }
}
