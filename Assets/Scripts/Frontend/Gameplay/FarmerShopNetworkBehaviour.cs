using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(WorldInteractable))]
    public sealed class FarmerShopNetworkBehaviour : NetworkBehaviour
    {
        [SerializeField] private string seedId = "ceiba_joven";
        [SerializeField, Min(1)] private int seedPrice = 3;
        [SerializeField, Min(1)] private int seedsPerPurchase = 3;

        [SyncVar] private int sharedScrap;

        public static FarmerShopNetworkBehaviour Instance { get; private set; }
        public int SharedScrap => sharedScrap;
        public string SeedId => seedId;
        public int SeedPrice => seedPrice;
        public int SeedsPerPurchase => seedsPerPurchase;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError(
                    "Solo puede existir un FarmerShopNetworkBehaviour en la escena.",
                    this);
                return;
            }

            Instance = this;
        }

        [Server]
        public bool ServerTryAddScrap(int amount)
        {
            if (amount <= 0)
                return false;

            if (sharedScrap > int.MaxValue - amount)
            {
                Debug.LogError("El saldo compartido superaría el máximo permitido.", this);
                return false;
            }

            sharedScrap += amount;
            return true;
        }

        [Server]
        public bool ServerTryPurchaseSeeds(PlayerTrashInventoryNetworkBehaviour inventory)
        {
            if (inventory == null ||
                string.IsNullOrWhiteSpace(seedId) ||
                seedPrice <= 0 ||
                seedsPerPurchase <= 0)
            {
                Debug.LogError(
                    "Configura Seed Id, Seed Price y Seeds Per Purchase en el Farmer.",
                    this);
                return false;
            }

            if (sharedScrap < seedPrice)
                return false;

            if (!inventory.ServerTryAddSeeds(seedId, seedsPerPurchase))
                return false;

            sharedScrap -= seedPrice;
            return true;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
