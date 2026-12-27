using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    public enum RobotBeltTool : byte
    {
        Hammer = 0,
        Shovel = 1
    }

    [RequireComponent(typeof(NetworkIdentity))]
    public sealed class PlayerTrashInventoryNetworkBehaviour : NetworkBehaviour
    {
        private const float DigInputTimeoutSeconds = 0.75f;
        private const float StaminaSyncIntervalSeconds = 0.1f;

        [SerializeField, Min(0.1f)] private float interactionRange = 8f;
        [SerializeField, Min(0.1f)] private float eyeHeight = 1.4f;
        [SerializeField, Min(10)] private int startingTrashCapacity = 10;
        [Header("Atributos del martillo")]
        [SerializeField, Min(0.05f)] private float hammerAttackCadenceSeconds = 1f;
        [SerializeField, Min(0.1f)] private float hammerDamage = 1f;
        [SerializeField, Min(0f)] private float hammerStaminaCost = 10f;
        [SerializeField, Min(0f)] private float hammerImpactRadius = 0.75f;
        [SerializeField, Min(1)] private int hammerMaximumTargets = 1;
        [Header("Atributos de la pala")]
        [SerializeField, Min(1)] private int shovelTrashPerPickup = 1;
        [SerializeField, Min(0.05f)] private float shovelPickupCadenceSeconds = 1f;
        [Header("Resistencia del robot")]
        [SerializeField, Min(1f)] private float startingMaximumStamina = 100f;
        [SerializeField, Min(0f)] private float staminaRegenerationPerSecond = 10f;

        [SyncVar] private int trashCount;
        [SyncVar] private int trashCapacity = 10;
        [SyncVar] private RobotBeltTool activeBeltTool = RobotBeltTool.Shovel;
        [SyncVar] private byte staminaPercent = 100;

        private readonly SyncDictionary<string, int> seedCounts =
            new SyncDictionary<string, int>();
        private readonly SyncDictionary<string, int> materialCounts =
            new SyncDictionary<string, int>();
        private readonly RaycastHit[] aimHits = new RaycastHit[32];
        private TrashPileNetworkBehaviour activeDigPile;
        private float lastDigInputTime;
        private float nextTrashCollectionTime;
        private float currentStamina;
        private float staminaSyncTimer;
        private bool hasLoggedUnspawnedTarget;

        public int TrashCount => trashCount;
        public int TrashCapacity => trashCapacity;
        public RobotBeltTool ActiveBeltTool => activeBeltTool;
        public int ActiveBeltSlot => (int)activeBeltTool;
        public string ActiveBeltToolName =>
            activeBeltTool == RobotBeltTool.Hammer ? "Martillo" : "Pala";
        public byte StaminaPercent => staminaPercent;
        public float HammerAttackCadenceSeconds => hammerAttackCadenceSeconds;
        public float HammerDamage => hammerDamage;
        public float HammerStaminaCost => hammerStaminaCost;
        public float HammerImpactRadius => hammerImpactRadius;
        public int HammerMaximumTargets => hammerMaximumTargets;
        public int ShovelTrashPerPickup => shovelTrashPerPickup;
        public float ShovelPickupCadenceSeconds => shovelPickupCadenceSeconds;
        public int TotalSeedCount
        {
            get
            {
                var total = 0;
                foreach (var seed in seedCounts)
                    total += seed.Value;
                return total;
            }
        }
        public int TotalMaterialCount
        {
            get
            {
                var total = 0;
                foreach (var material in materialCounts)
                    total += material.Value;
                return total;
            }
        }

        public int GetSeedCount(string seedId)
        {
            return !string.IsNullOrWhiteSpace(seedId) &&
                   seedCounts.TryGetValue(seedId, out var count)
                ? count
                : 0;
        }

        public int GetMaterialCount(string materialId)
        {
            return !string.IsNullOrWhiteSpace(materialId) &&
                   materialCounts.TryGetValue(materialId, out var count)
                ? count
                : 0;
        }

        public void RequestSelectBeltSlot(byte slot)
        {
            if (!isLocalPlayer || !NetworkClient.active || slot > 1)
                return;

            CmdSelectBeltSlot(slot);
        }

        public void RequestDigging(TrashPileNetworkBehaviour pile, Vector3 aimDirection)
        {
            if (!CanSendInteraction(pile))
                return;

            CmdSetDigging(pile.netId, true, aimDirection);
        }

        public void RequestStopDigging()
        {
            if (isLocalPlayer && NetworkClient.active)
                CmdSetDigging(0, false, Vector3.zero);
        }

        public void RequestCollectTrash(TrashPileNetworkBehaviour pile, Vector3 aimDirection)
        {
            if (!CanSendInteraction(pile))
                return;

            CmdCollectTrash(pile.netId, aimDirection);
        }

        public void RequestUseRefinery(
            RefineryNetworkBehaviour refinery,
            Vector3 aimDirection)
        {
            if (!CanSendInteraction(refinery))
                return;

            CmdUseRefinery(refinery.netId, aimDirection);
        }

        public void RequestCollectScrap(
            ScrapPickupNetworkBehaviour pickup,
            Vector3 aimDirection)
        {
            if (!CanSendInteraction(pickup))
                return;

            CmdCollectScrap(pickup.netId, aimDirection);
        }

        public void RequestBuySeeds(
            FarmerShopNetworkBehaviour farmer,
            Vector3 aimDirection)
        {
            if (!CanSendInteraction(farmer))
                return;

            CmdBuySeeds(farmer.netId, aimDirection);
        }

        [Command]
        private void CmdSetDigging(uint pileNetId, bool isDigging, Vector3 aimDirection)
        {
            if (!isDigging)
            {
                ServerStopDigging();
                return;
            }

            if (!NetworkServer.spawned.TryGetValue(pileNetId, out var identity))
            {
                ServerStopDigging();
                return;
            }

            var pile = identity.GetComponent<TrashPileNetworkBehaviour>();
            if (activeBeltTool != RobotBeltTool.Shovel ||
                pile == null || pile.IsFalling || pile.IsUnearthed || pile.IsCollected ||
                !IsAimingAt(pile.transform, aimDirection))
            {
                ServerStopDigging();
                return;
            }

            if (activeDigPile != pile)
            {
                ServerStopDigging();
                activeDigPile = pile;
                activeDigPile.ServerAddDigger(this);
            }

            lastDigInputTime = Time.time;
        }

        [Command]
        private void CmdCollectTrash(uint pileNetId, Vector3 aimDirection)
        {
            if (!NetworkServer.spawned.TryGetValue(pileNetId, out var identity))
                return;

            var pile = identity.GetComponent<TrashPileNetworkBehaviour>();
            if (activeBeltTool != RobotBeltTool.Shovel ||
                pile == null || !pile.IsUnearthed || pile.IsCollected ||
                Time.time < nextTrashCollectionTime ||
                trashCount >= trashCapacity ||
                !IsAimingAt(pile.transform, aimDirection))
            {
                return;
            }

            var collectionAmount = Mathf.Min(
                shovelTrashPerPickup,
                Mathf.Min(trashCapacity - trashCount, pile.RemainingTrashAmount));
            var collectedAmount = pile.ServerTakeTrash(collectionAmount);
            if (collectedAmount <= 0)
                return;

            ServerStopDigging();
            trashCount += collectedAmount;
            nextTrashCollectionTime = Time.time + shovelPickupCadenceSeconds;
        }

        [Command]
        private void CmdSelectBeltSlot(byte slot)
        {
            if (slot > 1)
                return;

            activeBeltTool = (RobotBeltTool)slot;
            if (activeBeltTool != RobotBeltTool.Shovel)
                ServerStopDigging();
        }

        [Command]
        private void CmdUseRefinery(uint refineryNetId, Vector3 aimDirection)
        {
            if (!NetworkServer.spawned.TryGetValue(refineryNetId, out var identity))
                return;

            var refinery = identity.GetComponent<RefineryNetworkBehaviour>();
            if (refinery == null || !IsAimingAt(refinery.transform, aimDirection))
                return;

            refinery.ServerTryDepositTrash(this);
        }

        [Command]
        private void CmdCollectScrap(uint pickupNetId, Vector3 aimDirection)
        {
            if (!NetworkServer.spawned.TryGetValue(pickupNetId, out var identity))
                return;

            var pickup = identity.GetComponent<ScrapPickupNetworkBehaviour>();
            if (pickup == null || !IsAimingAt(pickup.transform, aimDirection))
                return;

            pickup.ServerTryCollect();
        }

        [Command]
        private void CmdBuySeeds(uint farmerNetId, Vector3 aimDirection)
        {
            if (!NetworkServer.spawned.TryGetValue(farmerNetId, out var identity))
                return;

            var farmer = identity.GetComponent<FarmerShopNetworkBehaviour>();
            if (farmer == null || !IsAimingAt(farmer.transform, aimDirection))
                return;

            farmer.ServerTryPurchaseSeeds(this);
        }

        [Server]
        public void ServerSetTrashCapacity(int capacity)
        {
            trashCapacity = Mathf.Max(10, capacity);
        }

        [Server]
        public int ServerTakeTrash(int maximumAmount)
        {
            if (maximumAmount <= 0 || trashCount <= 0)
                return 0;

            var amount = Mathf.Min(trashCount, maximumAmount);
            trashCount -= amount;
            return amount;
        }

        [Server]
        public bool ServerTryAddSeeds(string seedId, int amount)
        {
            if (string.IsNullOrWhiteSpace(seedId) || amount <= 0)
                return false;

            seedCounts.TryGetValue(seedId, out var currentCount);
            if (currentCount > int.MaxValue - amount)
            {
                Debug.LogError($"El inventario superaría el máximo de semillas para '{seedId}'.", this);
                return false;
            }

            seedCounts[seedId] = currentCount + amount;
            return true;
        }

        [Server]
        public bool ServerTryAddMaterials(string materialId, int amount)
        {
            if (string.IsNullOrWhiteSpace(materialId) || amount <= 0)
                return false;

            materialCounts.TryGetValue(materialId, out var currentCount);
            if (currentCount > int.MaxValue - amount)
            {
                Debug.LogError(
                    $"El inventario superaría el máximo de materiales para '{materialId}'.",
                    this);
                return false;
            }

            materialCounts[materialId] = currentCount + amount;
            return true;
        }

        [Server]
        public bool ServerTrySpendStamina(float amount)
        {
            if (amount < 0f || float.IsNaN(amount) || float.IsInfinity(amount))
                return false;

            if (currentStamina < amount)
                return false;

            currentStamina -= amount;
            UpdateStaminaPercent();
            return true;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            trashCapacity = Mathf.Max(10, startingTrashCapacity);
            activeBeltTool = RobotBeltTool.Shovel;
            currentStamina = Mathf.Max(1f, startingMaximumStamina);
            staminaPercent = 100;
            staminaSyncTimer = 0f;
        }

        public override void OnStopServer()
        {
            ServerStopDigging();
            base.OnStopServer();
        }

        [ServerCallback]
        private void Update()
        {
            if (isServer)
                ServerUpdateStamina();

            if (activeDigPile != null &&
                Time.time - lastDigInputTime > DigInputTimeoutSeconds)
            {
                ServerStopDigging();
            }
        }

        [Server]
        private void ServerUpdateStamina()
        {
            var maximumStamina = Mathf.Max(1f, startingMaximumStamina);
            if (currentStamina >= maximumStamina)
                return;

            staminaSyncTimer += Time.deltaTime;
            if (staminaSyncTimer < StaminaSyncIntervalSeconds)
                return;

            currentStamina = Mathf.Min(
                maximumStamina,
                currentStamina + staminaRegenerationPerSecond * staminaSyncTimer);
            staminaSyncTimer = 0f;
            UpdateStaminaPercent();
        }

        [Server]
        private void UpdateStaminaPercent()
        {
            var maximumStamina = Mathf.Max(1f, startingMaximumStamina);
            staminaPercent = (byte)Mathf.Clamp(
                Mathf.RoundToInt(currentStamina / maximumStamina * 100f),
                0,
                100);
        }

        [Server]
        private void ServerStopDigging()
        {
            if (activeDigPile == null)
                return;

            activeDigPile.ServerRemoveDigger(this);
            activeDigPile = null;
        }

        [Server]
        public void ServerClearDigTarget(TrashPileNetworkBehaviour pile)
        {
            if (activeDigPile == pile)
                activeDigPile = null;
        }

        private bool CanSendInteraction(NetworkBehaviour target)
        {
            if (!isLocalPlayer || target == null || !NetworkClient.active)
                return false;

            if (target.netId != 0)
                return true;

            if (!hasLoggedUnspawnedTarget)
            {
                Debug.LogError(
                    "El objeto interactuable necesita NetworkIdentity y debe estar registrado en la escena online.",
                    target);
                hasLoggedUnspawnedTarget = true;
            }

            return false;
        }

        private bool IsAimingAt(Transform target, Vector3 aimDirection)
        {
            if (target == null || aimDirection.sqrMagnitude < 0.5f)
                return false;

            var origin = transform.position + Vector3.up * eyeHeight;
            var targetColliders = target.GetComponentsInChildren<Collider>();
            Collider closestCollider = null;
            var closestPoint = Vector3.zero;
            var closestDistanceSquared = float.MaxValue;

            foreach (var targetCollider in targetColliders)
            {
                if (targetCollider == null || targetCollider.isTrigger)
                    continue;

                var point = targetCollider.ClosestPoint(origin);
                var distanceSquared = (point - origin).sqrMagnitude;
                if (distanceSquared >= closestDistanceSquared)
                    continue;

                closestCollider = targetCollider;
                closestPoint = point;
                closestDistanceSquared = distanceSquared;
            }

            if (closestCollider == null)
                return false;

            var toTarget = closestPoint - origin;
            if (toTarget.sqrMagnitude > interactionRange * interactionRange)
                return false;

            var directionToTarget = toTarget.normalized;
            if (Vector3.Dot(aimDirection.normalized, directionToTarget) < 0.5f)
                return false;

            var hitCount = Physics.RaycastNonAlloc(
                origin,
                directionToTarget,
                aimHits,
                toTarget.magnitude + 0.1f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            var nearestDistance = float.MaxValue;
            Collider nearestCollider = null;

            for (var i = 0; i < hitCount; i++)
            {
                var hit = aimHits[i];
                if (hit.collider == null)
                    continue;

                var hitTransform = hit.collider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform))
                    continue;

                if (hit.distance >= nearestDistance)
                    continue;

                nearestDistance = hit.distance;
                nearestCollider = hit.collider;
            }

            return nearestCollider != null &&
                   (nearestCollider.transform == target ||
                    nearestCollider.transform.IsChildOf(target));
        }
    }
}
