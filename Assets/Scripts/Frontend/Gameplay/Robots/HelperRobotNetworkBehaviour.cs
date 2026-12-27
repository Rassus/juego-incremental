using Incremental.Backend.Definitions;
using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    public sealed class HelperRobotNetworkBehaviour : NetworkBehaviour
    {
        [SerializeField] private string robotDefinitionId = "helper_cleaner";
        [SerializeField, Min(0.5f)] private float wanderRadius = 8f;
        [SerializeField, Min(0.1f)] private float moveSpeed = 3.2f;

        [SyncVar] private uint ownerNetId;
        [SyncVar] private string definitionId;
        [SyncVar] private string rightArmId;
        [SyncVar] private string leftArmId;
        [SyncVar] private string chestId;
        [SyncVar] private string headId;
        [SyncVar] private string legsId;
        [SyncVar] private string inventoryId;
        [SyncVar] private string portableRefinerId;
        [SyncVar] private string seedBeltId;

        private float workElapsed;
        private Vector3 homePosition;
        private Vector3 wanderTarget;

        public static GameObject Prefab { get; set; }
        public uint OwnerNetId => ownerNetId;
        public string DefinitionId => string.IsNullOrEmpty(definitionId) ? robotDefinitionId : definitionId;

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

        public override void OnStartServer()
        {
            base.OnStartServer();
            homePosition = transform.position;
            PickWanderTarget();
        }

        [Server]
        public void ServerConfigure(PlayerRobotNetworkBehaviour owner, RobotDefinition definition)
        {
            ownerNetId = owner != null ? owner.netId : 0;
            definitionId = definition != null ? definition.Id : robotDefinitionId;
            robotDefinitionId = definitionId;
            ApplyDefaultParts(definition);
        }

        [Server]
        public bool ServerEquipPart(RobotSlot slot, string partId)
        {
            var part = CatalogLookup.FindPart(CatalogLookup.ResolveActiveCatalog(), partId);
            if (part == null || part.Slot != slot)
                return false;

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

            return true;
        }

        [Server]
        private void ApplyDefaultParts(RobotDefinition definition)
        {
            if (definition == null) return;
            rightArmId = definition.GetDefaultPartId(RobotSlot.RightArm);
            leftArmId = definition.GetDefaultPartId(RobotSlot.LeftArm);
            chestId = definition.GetDefaultPartId(RobotSlot.Chest);
            headId = definition.GetDefaultPartId(RobotSlot.Head);
            legsId = definition.GetDefaultPartId(RobotSlot.Legs);
            inventoryId = definition.GetDefaultPartId(RobotSlot.Inventory);
            portableRefinerId = definition.GetDefaultPartId(RobotSlot.PortableRefiner);
            seedBeltId = definition.GetDefaultPartId(RobotSlot.SeedBelt);
        }

        [ServerCallback]
        private void Update()
        {
            var catalog = CatalogLookup.ResolveActiveCatalog();
            var legs = CatalogLookup.FindPart(catalog, legsId);
            var speed = legs != null ? Mathf.Max(0.1f, legs.MoveSpeed * 0.55f) : moveSpeed;
            transform.position = Vector3.MoveTowards(
                transform.position,
                wanderTarget,
                speed * Time.deltaTime);
            if ((transform.position - wanderTarget).sqrMagnitude < 0.05f)
                PickWanderTarget();

            var definition = CatalogLookup.FindRobot(catalog, DefinitionId);
            if (definition == null) return;

            var leftArm = CatalogLookup.FindPart(catalog, leftArmId);
            var seedBelt = CatalogLookup.FindPart(catalog, seedBeltId);
            var interval = definition.HelperWorkIntervalSeconds;
            if (leftArm != null)
                interval = Mathf.Max(0.4f, Mathf.Min(interval, leftArm.PickupCadenceSeconds * 3f));
            if (seedBelt != null)
                interval /= Mathf.Max(0.1f, seedBelt.PlantSpeedMultiplier);

            workElapsed += Time.deltaTime;
            if (workElapsed < interval)
                return;

            workElapsed = 0f;
            if (!NetworkServer.spawned.TryGetValue(ownerNetId, out var identity))
                return;

            var owner = identity.GetComponent<PlayerRobotNetworkBehaviour>();
            if (owner == null) return;

            if (definition.HelperTrashPerCycle > 0)
            {
                var amount = definition.HelperTrashPerCycle;
                if (leftArm != null)
                    amount = Mathf.Max(amount, leftArm.TrashPerPickup);
                var refiner = CatalogLookup.FindPart(catalog, portableRefinerId);
                if (refiner != null)
                    amount *= Mathf.Max(1, refiner.ScrapPerTrash);
                owner.ServerAddScrap(amount);
            }

            if (definition.HelperTreesPerCycle > 0)
            {
                var inventory = owner.GetComponent<PlayerTrashInventoryNetworkBehaviour>();
                if (inventory != null && inventory.TotalSeedCount > 0)
                    inventory.ServerTryPlantSeed("ceiba_joven", transform.position);
            }
        }

        [Server]
        private void PickWanderTarget()
        {
            var offset = Random.insideUnitCircle * wanderRadius;
            wanderTarget = homePosition + new Vector3(offset.x, 0f, offset.y);
        }

        [Server]
        public static void ServerSpawnForOwner(PlayerRobotNetworkBehaviour owner, RobotDefinition definition)
        {
            if (owner == null || Prefab == null)
            {
                Debug.LogError("No hay prefab de robot ayudante asignado.");
                return;
            }

            var spawnPosition = owner.transform.position + owner.transform.right * 1.6f;
            var instance = Instantiate(Prefab, spawnPosition, Quaternion.identity);
            var helper = instance.GetComponent<HelperRobotNetworkBehaviour>();
            if (helper != null)
                helper.ServerConfigure(owner, definition);
            NetworkServer.Spawn(instance);
        }
    }
}
