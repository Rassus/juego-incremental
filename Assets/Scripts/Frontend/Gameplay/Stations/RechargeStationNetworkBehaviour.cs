using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(WorldInteractable))]
    public sealed class RechargeStationNetworkBehaviour : NetworkBehaviour
    {
        [SerializeField, Min(0.1f)] private float rechargePerSecond = 25f;
        [SerializeField, Min(0.5f)] private float holdRange = 4f;

        public float RechargePerSecond => rechargePerSecond;

        [Server]
        public void ServerRecharge(PlayerRobotNetworkBehaviour robot, float deltaSeconds)
        {
            if (robot == null) return;
            if ((robot.transform.position - transform.position).sqrMagnitude > holdRange * holdRange)
                return;

            robot.ServerRecharge(deltaSeconds);
        }
    }
}
