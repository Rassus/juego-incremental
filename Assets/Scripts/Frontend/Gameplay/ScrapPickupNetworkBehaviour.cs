using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(WorldInteractable))]
    public sealed class ScrapPickupNetworkBehaviour : NetworkBehaviour
    {
        private const int GroundHitBufferSize = 16;
        private const float MinimumGroundNormalY = 0.5f;

        [SyncVar] private int scrapAmount;
        [SyncVar] private bool hasEjectionTrajectory;
        [SyncVar] private Vector3 ejectionStartPosition;
        [SyncVar] private Vector3 ejectionDirection;
        [SyncVar] private double ejectionStartTime;
        [SyncVar] private float ejectionDurationSeconds;
        [SyncVar] private float ejectionDistance;
        [SyncVar] private float ejectionArcHeight;
        [SyncVar] private float ejectionDropDistance;

        private readonly RaycastHit[] groundHits = new RaycastHit[GroundHitBufferSize];
        private Collider[] pickupColliders;

        public int ScrapAmount => scrapAmount;

        private void Awake()
        {
            pickupColliders = GetComponentsInChildren<Collider>();
        }

        public bool ConfigureForSpawn(
            int amount,
            Vector3 direction,
            float durationSeconds,
            float distance,
            float arcHeight,
            float dropDistance)
        {
            if (!NetworkServer.active)
            {
                Debug.LogError(
                    "Solo el servidor puede configurar un objeto de chatarra antes de crearlo en red.",
                    this);
                return false;
            }

            var horizontalDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (amount <= 0 || horizontalDirection.sqrMagnitude < 0.001f)
            {
                Debug.LogError(
                    "La cantidad y la dirección de expulsión de la chatarra deben ser válidas.",
                    this);
                return false;
            }

            scrapAmount = amount;
            ejectionStartPosition = transform.position;
            ejectionDirection = horizontalDirection.normalized;
            ejectionStartTime = NetworkTime.time;
            ejectionDurationSeconds = Mathf.Max(0.1f, durationSeconds);
            ejectionDistance = Mathf.Max(0f, distance);
            ejectionArcHeight = Mathf.Max(0f, arcHeight);
            ejectionDropDistance = Mathf.Max(0f, dropDistance);
            hasEjectionTrajectory = true;
            return true;
        }

        private void Update()
        {
            if (!hasEjectionTrajectory)
                return;

            var elapsed = Mathf.Max(0f, (float)(NetworkTime.time - ejectionStartTime));
            var progress = Mathf.Clamp01(elapsed / ejectionDurationSeconds);
            var arcHeight = 4f * ejectionArcHeight * progress * (1f - progress);
            var downwardTravel = ejectionDropDistance * progress;

            var trajectoryPosition =
                ejectionStartPosition +
                ejectionDirection * (ejectionDistance * progress) +
                Vector3.up * (arcHeight - downwardTravel);

            if (TryFindGround(trajectoryPosition, out var groundedPosition))
            {
                if (groundedPosition.y >= trajectoryPosition.y)
                {
                    transform.position = groundedPosition;
                    if (isServer)
                        hasEjectionTrajectory = false;
                    return;
                }
            }

            transform.position = trajectoryPosition;

            if (progress >= 1f && isServer)
                hasEjectionTrajectory = false;
        }

        private bool TryFindGround(Vector3 position, out Vector3 groundedPosition)
        {
            const float rayStartHeight = 2f;
            const float rayDistance = 12f;
            var rayOrigin = position + Vector3.up * rayStartHeight;
            var hitCount = Physics.RaycastNonAlloc(
                rayOrigin,
                Vector3.down,
                groundHits,
                rayDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            var nearestDistance = float.MaxValue;
            RaycastHit groundHit = default;
            var foundGround = false;

            for (var i = 0; i < hitCount; i++)
            {
                var hit = groundHits[i];
                if (hit.collider == null ||
                    hit.normal.y < MinimumGroundNormalY ||
                    IsPickupCollider(hit.collider) ||
                    hit.distance >= nearestDistance)
                {
                    continue;
                }

                nearestDistance = hit.distance;
                groundHit = hit;
                foundGround = true;
            }

            if (!foundGround)
            {
                groundedPosition = position;
                return false;
            }

            var colliderBottomOffset = 0f;
            foreach (var pickupCollider in pickupColliders)
            {
                if (pickupCollider == null || !pickupCollider.enabled)
                    continue;

                colliderBottomOffset = Mathf.Max(
                    colliderBottomOffset,
                    transform.position.y - pickupCollider.bounds.min.y);
            }

            groundedPosition = position;
            groundedPosition.y = groundHit.point.y + colliderBottomOffset;
            return true;
        }

        private bool IsPickupCollider(Collider candidate)
        {
            foreach (var pickupCollider in pickupColliders)
            {
                if (candidate == pickupCollider)
                    return true;
            }

            return false;
        }

        [Server]
        public bool ServerTryCollect()
        {
            if (scrapAmount <= 0)
            {
                Debug.LogError("El objeto recogible no tiene una cantidad de chatarra válida.", this);
                return false;
            }

            var farmer = FarmerShopNetworkBehaviour.Instance;
            if (farmer == null)
            {
                Debug.LogError(
                    "No se encontró FarmerShopNetworkBehaviour para actualizar la chatarra compartida.",
                    this);
                return false;
            }

            if (!farmer.ServerTryAddScrap(scrapAmount))
                return false;

            NetworkServer.Destroy(gameObject);
            return true;
        }
    }
}
