namespace Incremental.Backend.Definitions
{
    public enum RobotSlot
    {
        RightArm = 0,
        LeftArm = 1,
        Chest = 2,
        Head = 3,
        Legs = 4,
        Inventory = 5,
        PortableRefiner = 6,
        SeedBelt = 7
    }

    public static class RobotSlotNames
    {
        public const int Count = 8;

        public static string DisplayName(RobotSlot slot)
        {
            return slot switch
            {
                RobotSlot.RightArm => "Brazo derecho",
                RobotSlot.LeftArm => "Brazo izquierdo",
                RobotSlot.Chest => "Pecho (batería)",
                RobotSlot.Head => "Cabeza (oxígeno)",
                RobotSlot.Legs => "Piernas",
                RobotSlot.Inventory => "Inventario",
                RobotSlot.PortableRefiner => "Refinador portátil",
                RobotSlot.SeedBelt => "Cinturón de semillas",
                _ => slot.ToString()
            };
        }
    }
}
