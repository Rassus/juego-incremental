using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(WorldInteractable))]
    public sealed class ShopStationNetworkBehaviour : NetworkBehaviour
    {
        [SerializeField] private string seedId = "ceiba_joven";
        [SerializeField, Min(1)] private int seedPrice = 3;
        [SerializeField, Min(1)] private int seedsPerPurchase = 3;

        public string SeedId => seedId;
        public int SeedPrice => seedPrice;
        public int SeedsPerPurchase => seedsPerPurchase;

        [Server]
        public bool ServerTryBuySeeds(PlayerRobotNetworkBehaviour robot, PlayerTrashInventoryNetworkBehaviour inventory)
        {
            if (robot == null || inventory == null) return false;
            if (inventory.TotalSeedCount + seedsPerPurchase > robot.SeedCapacity) return false;
            if (!robot.ServerTrySpend(seedPrice)) return false;
            return inventory.ServerTryAddSeeds(seedId, seedsPerPurchase);
        }

        [Server]
        public bool ServerTryBuyPart(PlayerRobotNetworkBehaviour robot, string partId) =>
            robot != null && robot.ServerTryBuyPart(partId);

        [Server]
        public bool ServerTryUnlock(PlayerRobotNetworkBehaviour robot, string unlockId) =>
            robot != null && robot.ServerTryUnlock(unlockId);

        [Server]
        public bool ServerTrySellAllScrap(PlayerRobotNetworkBehaviour robot) =>
            robot != null && robot.Scrap > 0d && robot.ServerTrySellScrap(robot.Scrap);
    }
}
