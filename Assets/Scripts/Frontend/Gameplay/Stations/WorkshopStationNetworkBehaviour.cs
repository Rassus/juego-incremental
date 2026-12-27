using Incremental.Backend.Definitions;
using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(WorldInteractable))]
    public sealed class WorkshopStationNetworkBehaviour : NetworkBehaviour
    {
        [SerializeField] private string defaultHelperRobotId = "helper_cleaner";

        public string DefaultHelperRobotId => defaultHelperRobotId;

        [Server]
        public bool ServerTryCraft(PlayerRobotNetworkBehaviour robot, string partId) =>
            robot != null && robot.ServerTryCraftPart(partId);

        [Server]
        public bool ServerTryEquip(PlayerRobotNetworkBehaviour robot, RobotSlot slot, string partId) =>
            robot != null && robot.ServerTryEquipPart(slot, partId);

        [Server]
        public bool ServerTryBuildHelper(PlayerRobotNetworkBehaviour robot, string robotId) =>
            robot != null && robot.ServerTryBuildHelper(
                string.IsNullOrEmpty(robotId) ? defaultHelperRobotId : robotId);

        [Server]
        public bool ServerTryEquipHelper(PlayerRobotNetworkBehaviour robot, RobotSlot slot, string partId) =>
            robot != null && robot.ServerTryEquipHelperPart(slot, partId);
    }
}
