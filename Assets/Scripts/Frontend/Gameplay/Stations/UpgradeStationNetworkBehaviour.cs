using Incremental.Backend.Definitions;
using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(WorldInteractable))]
    public sealed class UpgradeStationNetworkBehaviour : NetworkBehaviour
    {
        [Server]
        public bool ServerTryUpgrade(PlayerRobotNetworkBehaviour robot, RobotSlot slot) =>
            robot != null && robot.ServerTryUpgradeSlot(slot);
    }
}
