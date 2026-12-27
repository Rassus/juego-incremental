using Incremental.Backend.Definitions;
using Incremental.Backend.Player;
using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    public sealed class PlayerRobotNetworkBehaviour : NetworkBehaviour
    {
        [SerializeField] private string chassisId = "player_chassis";
        [SerializeField] private string startingRightArmId = "right_arm_mk1";
        [SerializeField] private string startingLeftArmId = "left_arm_mk1";
        [SerializeField] private string startingChestId = "chest_mk1";
        [SerializeField] private string startingHeadId = "head_mk1";
        [SerializeField] private string startingLegsId = "legs_mk1";
        [SerializeField] private string startingInventoryId = "inventory_mk1";
        [SerializeField] private string startingPortableRefinerId = "portable_refiner_mk1";
        [SerializeField] private string startingSeedBeltId = "seed_belt_mk1";

        [SyncVar] private string rightArmId;
        [SyncVar] private string leftArmId;
        [SyncVar] private string chestId;
        [SyncVar] private string headId;
        [SyncVar] private string legsId;
        [SyncVar] private string inventoryId;
        [SyncVar] private string portableRefinerId;
        [SyncVar] private string seedBeltId;
        [SyncVar] private float battery = 100f;
        [SyncVar] private double scrap;
        [SyncVar] private double credits;
        [SyncVar] private int helperCount;
        [SyncVar] private bool isRefining;
        [SyncVar] private float refineProgress;

        private readonly SyncList<string> ownedPartIds = new();
        private readonly SyncList<string> unlockedIds = new();
        private readonly SyncList<string> helperRobotIds = new();
        private float refineElapsed;
        private int refineTrashReserved;
        private AmazorraCatalog catalog;

        public string ChassisId => chassisId;
        public float Battery => battery;
        public double Scrap => scrap;
        public double Credits => credits;
        public int HelperCount => helperCount;
        public bool IsRefining => isRefining;
        public float RefineProgress => refineProgress;
        public SyncList<string> OwnedPartIds => ownedPartIds;
        public SyncList<string> UnlockedIds => unlockedIds;
        public SyncList<string> HelperRobotIds => helperRobotIds;

        public string GetEquippedPartId(RobotSlot slot)
        {
            return slot switch
            {
                RobotSlot.RightArm => rightArmId,
                RobotSlot.LeftArm => leftArmId,
                RobotSlot.Chest => chestId,
                RobotSlot.Head => headId,
                RobotSlot.Legs => legsId,
                RobotSlot.Inventory => inventoryId,
                RobotSlot.PortableRefiner => portableRefinerId,
                RobotSlot.SeedBelt => seedBeltId,
                _ => rightArmId
            };
        }

        public RobotPartDefinition GetEquippedPart(RobotSlot slot) =>
            CatalogLookup.FindPart(ResolveCatalog(), GetEquippedPartId(slot));

        public float MoveSpeed
        {
            get
            {
                var legs = GetEquippedPart(RobotSlot.Legs);
                return legs != null ? legs.MoveSpeed : 5f;
            }
        }

        public float DigDurationSeconds
        {
            get
            {
                var arm = GetEquippedPart(RobotSlot.RightArm);
                return arm != null ? arm.DigDurationSeconds : 5f;
            }
        }

        public int TrashCapacity
        {
            get
            {
                var inventory = GetEquippedPart(RobotSlot.Inventory);
                return inventory != null ? inventory.TrashCapacity : 10;
            }
        }

        public int TrashPerPickup
        {
            get
            {
                var arm = GetEquippedPart(RobotSlot.LeftArm);
                return arm != null ? arm.TrashPerPickup : 1;
            }
        }

        public float PickupCadenceSeconds
        {
            get
            {
                var arm = GetEquippedPart(RobotSlot.LeftArm);
                return arm != null ? arm.PickupCadenceSeconds : 1f;
            }
        }

        public int SeedCapacity
        {
            get
            {
                var belt = GetEquippedPart(RobotSlot.SeedBelt);
                return belt != null ? belt.SeedCapacity : 10;
            }
        }

        public float BatteryCapacity
        {
            get
            {
                var chest = GetEquippedPart(RobotSlot.Chest);
                return chest != null ? chest.BatteryCapacity : 100f;
            }
        }

        public byte BatteryPercent
        {
            get
            {
                var max = Mathf.Max(1f, BatteryCapacity);
                return (byte)Mathf.Clamp(Mathf.RoundToInt(battery / max * 100f), 0, 100);
            }
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            catalog = ResolveCatalog();
            ApplyStartingLoadout();
        }

        [ServerCallback]
        private void Update()
        {
            ServerTickBattery();
            ServerTickPortableRefiner();
        }

        [Server]
        public void ServerAddScrap(double amount)
        {
            if (amount <= 0d) return;
            scrap += amount;
        }

        [Server]
        public bool ServerTrySpend(double cost)
        {
            if (cost <= 0d) return true;
            if (credits >= cost)
            {
                credits -= cost;
                return true;
            }

            if (scrap >= cost)
            {
                scrap -= cost;
                return true;
            }

            return false;
        }

        [Server]
        public bool ServerTrySellScrap(double amount)
        {
            if (amount <= 0d || scrap < amount) return false;
            var catalogRef = ResolveCatalog();
            var scrapDef = CatalogLookup.FindScrap(catalogRef, "scrap_basic");
            var unitPrice = scrapDef != null ? scrapDef.SellPrice : 1d;
            var multiplier = catalogRef.Stations != null ? catalogRef.Stations.ScrapSellMultiplier : 1d;
            scrap -= amount;
            credits += amount * unitPrice * multiplier;
            return true;
        }

        [Server]
        public bool ServerTryUnlock(string unlockId)
        {
            if (string.IsNullOrEmpty(unlockId) || unlockedIds.Contains(unlockId))
                return !string.IsNullOrEmpty(unlockId);

            var catalogRef = ResolveCatalog();
            var cost = catalogRef.Stations != null ? catalogRef.Stations.UnlockPartCostScrap : 20d;
            if (CatalogLookup.FindRobot(catalogRef, unlockId) != null && catalogRef.Stations != null)
                cost = catalogRef.Stations.UnlockRobotCostScrap;
            if (!ServerTrySpend(cost)) return false;

            unlockedIds.Add(unlockId);
            return true;
        }

        [Server]
        public bool ServerTryBuyPart(string partId)
        {
            var part = CatalogLookup.FindPart(ResolveCatalog(), partId);
            if (part == null) return false;
            if (!part.UnlockedByDefault && !unlockedIds.Contains(part.Id)) return false;
            if (ownedPartIds.Contains(part.Id)) return true;
            if (!ServerTrySpend(part.ShopCostScrap)) return false;
            ownedPartIds.Add(part.Id);
            return true;
        }

        [Server]
        public bool ServerTryCraftPart(string partId)
        {
            var part = CatalogLookup.FindPart(ResolveCatalog(), partId);
            if (part == null) return false;
            if (!part.UnlockedByDefault && !unlockedIds.Contains(part.Id)) return false;
            if (ownedPartIds.Contains(part.Id)) return true;
            if (!ServerTrySpend(part.CraftCostScrap)) return false;
            ownedPartIds.Add(part.Id);
            return true;
        }

        [Server]
        public bool ServerTryEquipPart(RobotSlot slot, string partId)
        {
            var part = CatalogLookup.FindPart(ResolveCatalog(), partId);
            if (part == null || part.Slot != slot || !ownedPartIds.Contains(partId))
                return false;

            SetEquipped(slot, partId);
            if (slot == RobotSlot.Chest)
                battery = Mathf.Min(battery, part.BatteryCapacity);

            var inventory = GetComponent<PlayerTrashInventoryNetworkBehaviour>();
            if (inventory != null)
                inventory.ServerApplyRobotStats(this);
            return true;
        }

        [Server]
        public bool ServerTryEquipHelperPart(RobotSlot slot, string partId)
        {
            var part = CatalogLookup.FindPart(ResolveCatalog(), partId);
            if (part == null || part.Slot != slot || !ownedPartIds.Contains(partId))
                return false;

            HelperRobotNetworkBehaviour target = null;
            foreach (var helper in FindObjectsByType<HelperRobotNetworkBehaviour>(FindObjectsSortMode.None))
            {
                if (helper != null && helper.OwnerNetId == netId)
                    target = helper;
            }

            return target != null && target.ServerEquipPart(slot, partId);
        }

        [Server]
        public bool ServerTryUpgradeSlot(RobotSlot slot)
        {
            var current = GetEquippedPart(slot);
            if (current == null || string.IsNullOrEmpty(current.NextTierPartId))
                return false;

            var next = CatalogLookup.FindPart(ResolveCatalog(), current.NextTierPartId);
            if (next == null) return false;

            var multiplier = ResolveCatalog().Stations != null
                ? ResolveCatalog().Stations.UpgradeCostMultiplier
                : 1f;
            if (!ServerTrySpend(current.UpgradeCostScrap * Mathf.Max(0.1f, multiplier)))
                return false;

            if (!ownedPartIds.Contains(next.Id))
                ownedPartIds.Add(next.Id);
            if (!unlockedIds.Contains(next.Id))
                unlockedIds.Add(next.Id);
            return ServerTryEquipPart(slot, next.Id);
        }

        [Server]
        public void ServerRecharge(float deltaSeconds)
        {
            var chest = GetEquippedPart(RobotSlot.Chest);
            var catalogRef = ResolveCatalog();
            var rate = chest != null ? chest.RechargePerSecond : 25f;
            if (catalogRef.Stations != null)
                rate = Mathf.Max(rate, catalogRef.Stations.RechargePerSecond);
            battery = Mathf.Min(BatteryCapacity, battery + rate * Mathf.Max(0f, deltaSeconds));
        }

        [Server]
        public bool ServerTryBuildHelper(string robotId)
        {
            var catalogRef = ResolveCatalog();
            var robot = CatalogLookup.FindRobot(catalogRef, robotId);
            if (robot == null || robot.IsPlayerChassis) return false;
            if (!robot.UnlockedByDefault && !unlockedIds.Contains(robot.Id)) return false;

            var maxHelpers = catalogRef.Stations != null ? catalogRef.Stations.MaxHelperRobots : 4;
            if (helperRobotIds.Count >= maxHelpers) return false;

            var cost = robot.BuildCostScrap;
            if (catalogRef.Stations != null)
                cost = System.Math.Max(cost, catalogRef.Stations.HelperRobotBuildCostScrap);
            if (!ServerTrySpend(cost)) return false;

            helperRobotIds.Add(robot.Id);
            helperCount = helperRobotIds.Count;
            HelperRobotNetworkBehaviour.ServerSpawnForOwner(this, robot);
            return true;
        }

        [Server]
        public bool ServerTryStartPortableRefine()
        {
            if (isRefining) return false;
            var inventory = GetComponent<PlayerTrashInventoryNetworkBehaviour>();
            var refiner = GetEquippedPart(RobotSlot.PortableRefiner);
            if (inventory == null || refiner == null) return false;

            var taken = inventory.ServerTakeTrash(refiner.RefineBatchSize);
            if (taken <= 0) return false;

            refineTrashReserved = taken;
            refineElapsed = 0f;
            refineProgress = 0f;
            isRefining = true;
            return true;
        }

        [Server]
        private void ServerTickPortableRefiner()
        {
            if (!isRefining) return;
            var refiner = GetEquippedPart(RobotSlot.PortableRefiner);
            var duration = refiner != null ? Mathf.Max(0.1f, refiner.RefineDurationSeconds) : 4f;
            refineElapsed += Time.deltaTime;
            refineProgress = Mathf.Clamp01(refineElapsed / duration);
            if (refineProgress < 1f) return;

            var yield = refiner != null ? Mathf.Max(1, refiner.ScrapPerTrash) : 1;
            scrap += refineTrashReserved * yield;
            refineTrashReserved = 0;
            isRefining = false;
            refineProgress = 0f;
        }

        [Server]
        private void ServerTickBattery()
        {
            var chest = GetEquippedPart(RobotSlot.Chest);
            if (chest == null) return;
            if (battery >= chest.BatteryCapacity) return;
            battery = Mathf.Min(
                chest.BatteryCapacity,
                battery + chest.BatteryRegenPerSecond * Time.deltaTime);
        }

        [Server]
        private void ApplyStartingLoadout()
        {
            var catalogRef = ResolveCatalog();
            var chassis = CatalogLookup.FindRobot(catalogRef, chassisId) ??
                          CatalogLookup.FindPlayerChassis(catalogRef);
            if (chassis != null)
            {
                chassisId = chassis.Id;
                startingRightArmId = chassis.GetDefaultPartId(RobotSlot.RightArm);
                startingLeftArmId = chassis.GetDefaultPartId(RobotSlot.LeftArm);
                startingChestId = chassis.GetDefaultPartId(RobotSlot.Chest);
                startingHeadId = chassis.GetDefaultPartId(RobotSlot.Head);
                startingLegsId = chassis.GetDefaultPartId(RobotSlot.Legs);
                startingInventoryId = chassis.GetDefaultPartId(RobotSlot.Inventory);
                startingPortableRefinerId = chassis.GetDefaultPartId(RobotSlot.PortableRefiner);
                startingSeedBeltId = chassis.GetDefaultPartId(RobotSlot.SeedBelt);
            }

            rightArmId = startingRightArmId;
            leftArmId = startingLeftArmId;
            chestId = startingChestId;
            headId = startingHeadId;
            legsId = startingLegsId;
            inventoryId = startingInventoryId;
            portableRefinerId = startingPortableRefinerId;
            seedBeltId = startingSeedBeltId;

            GrantStartingPart(rightArmId);
            GrantStartingPart(leftArmId);
            GrantStartingPart(chestId);
            GrantStartingPart(headId);
            GrantStartingPart(legsId);
            GrantStartingPart(inventoryId);
            GrantStartingPart(portableRefinerId);
            GrantStartingPart(seedBeltId);

            var chest = GetEquippedPart(RobotSlot.Chest);
            battery = chest != null ? chest.BatteryCapacity : 100f;

            var inventory = GetComponent<PlayerTrashInventoryNetworkBehaviour>();
            if (inventory != null)
                inventory.ServerApplyRobotStats(this);
        }

        [Server]
        private void GrantStartingPart(string partId)
        {
            if (string.IsNullOrEmpty(partId)) return;
            if (!ownedPartIds.Contains(partId))
                ownedPartIds.Add(partId);
            if (!unlockedIds.Contains(partId))
                unlockedIds.Add(partId);
        }

        [Server]
        private void SetEquipped(RobotSlot slot, string partId)
        {
            switch (slot)
            {
                case RobotSlot.RightArm: rightArmId = partId; break;
                case RobotSlot.LeftArm: leftArmId = partId; break;
                case RobotSlot.Chest: chestId = partId; break;
                case RobotSlot.Head: headId = partId; break;
                case RobotSlot.Legs: legsId = partId; break;
                case RobotSlot.Inventory: inventoryId = partId; break;
                case RobotSlot.PortableRefiner: portableRefinerId = partId; break;
                case RobotSlot.SeedBelt: seedBeltId = partId; break;
            }
        }

        private AmazorraCatalog ResolveCatalog()
        {
            if (catalog != null) return catalog;
            catalog = CatalogLookup.ResolveActiveCatalog();
            return catalog;
        }

        public void RequestCraftPart(string partId)
        {
            if (isLocalPlayer) CmdCraftPart(partId);
        }

        public void RequestEquipPart(RobotSlot slot, string partId)
        {
            if (isLocalPlayer) CmdEquipPart((byte)slot, partId);
        }

        public void RequestEquipHelperPart(RobotSlot slot, string partId)
        {
            if (isLocalPlayer) CmdEquipHelperPart((byte)slot, partId);
        }

        public void RequestBuyPart(string partId)
        {
            if (isLocalPlayer) CmdBuyPart(partId);
        }

        public void RequestUnlock(string unlockId)
        {
            if (isLocalPlayer) CmdUnlock(unlockId);
        }

        public void RequestSellScrap()
        {
            if (isLocalPlayer) CmdSellScrap();
        }

        public void RequestUpgrade(RobotSlot slot)
        {
            if (isLocalPlayer) CmdUpgrade((byte)slot);
        }

        public void RequestBuildHelper(string robotId)
        {
            if (isLocalPlayer) CmdBuildHelper(robotId);
        }

        public void RequestRecharge()
        {
            if (isLocalPlayer) CmdRecharge();
        }

        public void RequestPortableRefine()
        {
            if (isLocalPlayer) CmdPortableRefine();
        }

        public void RequestPlantSeed(string seedId)
        {
            if (isLocalPlayer) CmdPlantSeed(seedId);
        }

        public void RequestBuySeeds()
        {
            if (isLocalPlayer) CmdBuySeeds();
        }

        [Command]
        private void CmdCraftPart(string partId)
        {
            var workshop = FindNearby<WorkshopStationNetworkBehaviour>();
            if (workshop != null) workshop.ServerTryCraft(this, partId);
        }

        [Command]
        private void CmdEquipPart(byte slot, string partId)
        {
            var workshop = FindNearby<WorkshopStationNetworkBehaviour>();
            if (workshop != null) workshop.ServerTryEquip(this, (RobotSlot)slot, partId);
        }

        [Command]
        private void CmdEquipHelperPart(byte slot, string partId)
        {
            var workshop = FindNearby<WorkshopStationNetworkBehaviour>();
            if (workshop != null) workshop.ServerTryEquipHelper(this, (RobotSlot)slot, partId);
        }

        [Command]
        private void CmdBuyPart(string partId)
        {
            var shop = FindNearby<ShopStationNetworkBehaviour>();
            if (shop != null) shop.ServerTryBuyPart(this, partId);
        }

        [Command]
        private void CmdUnlock(string unlockId)
        {
            var shop = FindNearby<ShopStationNetworkBehaviour>();
            if (shop != null) shop.ServerTryUnlock(this, unlockId);
        }

        [Command]
        private void CmdSellScrap()
        {
            var shop = FindNearby<ShopStationNetworkBehaviour>();
            if (shop != null) shop.ServerTrySellAllScrap(this);
        }

        [Command]
        private void CmdBuySeeds()
        {
            var shop = FindNearby<ShopStationNetworkBehaviour>();
            var inventory = GetComponent<PlayerTrashInventoryNetworkBehaviour>();
            if (shop != null) shop.ServerTryBuySeeds(this, inventory);
        }

        [Command]
        private void CmdUpgrade(byte slot)
        {
            var station = FindNearby<UpgradeStationNetworkBehaviour>();
            if (station != null) station.ServerTryUpgrade(this, (RobotSlot)slot);
        }

        [Command]
        private void CmdBuildHelper(string robotId)
        {
            var workshop = FindNearby<WorkshopStationNetworkBehaviour>();
            if (workshop != null) workshop.ServerTryBuildHelper(this, robotId);
        }

        [Command]
        private void CmdRecharge()
        {
            var station = FindNearby<RechargeStationNetworkBehaviour>();
            if (station != null) station.ServerRecharge(this, 0.35f);
        }

        [Command]
        private void CmdPortableRefine() => ServerTryStartPortableRefine();

        [Command]
        private void CmdPlantSeed(string seedId)
        {
            var inventory = GetComponent<PlayerTrashInventoryNetworkBehaviour>();
            if (inventory != null)
                inventory.ServerTryPlantSeed(seedId, transform.position + transform.forward * 1.4f);
        }

        private T FindNearby<T>() where T : NetworkBehaviour
        {
            var range = 8f;
            var catalogRef = ResolveCatalog();
            if (catalogRef.Stations != null)
                range = catalogRef.Stations.StationUseRange;

            var stations = FindObjectsByType<T>(FindObjectsSortMode.None);
            T best = null;
            var bestDistance = range * range;
            foreach (var station in stations)
            {
                var distance = (station.transform.position - transform.position).sqrMagnitude;
                if (distance > bestDistance) continue;
                bestDistance = distance;
                best = station;
            }

            return best;
        }
    }
}
