using System.Collections.Generic;
using Mirror;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    [RequireComponent(typeof(NetworkIdentity))]
    [RequireComponent(typeof(Collider))]
    public sealed class TrashPileNetworkBehaviour : NetworkBehaviour
    {
        [Header("Tiempos de excavación")]
        [SerializeField, Min(0.1f)] private float baseDigDurationSeconds = 5f;
        [SerializeField, Range(0f, 0.9f)] private float helperTimeReduction = 0.2f;
        [SerializeField, Min(0.1f)] private float minimumDigDurationSeconds = 1f;
        [SerializeField, Min(0.1f)] private float defaultFallDurationSeconds = 0.45f;
        [SerializeField] private string scrapDefinitionId = "scrap_basic";
        [SerializeField] private bool startsBuried = true;

        [SyncVar] private byte digProgressPercent;

        [SyncVar] private byte activeDiggerCount;

        [Header("Excavación")]
        [SerializeField] private float groundLevel;
        [SerializeField, Min(0f)] private float surfacePadding = 0.03f;
        [SerializeField, Min(0.1f)] private float emergenceHeight = 0.6f;
        [SerializeField, Min(0.1f)] private float fallDurationSeconds = 0.45f;
        [Header("Recolección")]
        [SerializeField, Min(1)] private int startingTrashAmount = 1;

        [SyncVar] private int remainingTrashAmount = 1;

        [SyncVar(hook = nameof(OnFallingChanged))]
        private bool isFalling;

        [SyncVar(hook = nameof(OnUnearthedChanged))]
        private bool isUnearthed;

        [SyncVar(hook = nameof(OnCollectedChanged))]
        private bool isCollected;

        private readonly HashSet<PlayerTrashInventoryNetworkBehaviour> diggers = new();
        private Renderer[] cachedRenderers;
        private Collider[] cachedColliders;
        private Vector3 buriedPosition;
        private Quaternion buriedRotation;
        private Vector3 restingPosition;
        private Vector3 raisedPosition;
        private float digProgress;
        private float fallElapsed;

        public byte DigProgressPercent => digProgressPercent;
        public int ActiveDiggerCount => activeDiggerCount;
        public bool IsFalling => isFalling;
        public bool IsUnearthed => isUnearthed;
        public bool IsCollected => isCollected;
        public int RemainingTrashAmount => remainingTrashAmount;

        public void ConfigureSpawnPose(
            Vector3 position,
            Quaternion rotation,
            float surfaceLevel)
        {
            ConfigureBatch(position, rotation, surfaceLevel, startingTrashAmount, startsBuried, baseDigDurationSeconds, scrapDefinitionId, transform.localScale.x);
        }

        public void ConfigureBatch(
            Vector3 position,
            Quaternion rotation,
            float surfaceLevel,
            int trashAmount,
            bool buried,
            float digDuration,
            string scrapId,
            float visualScale)
        {
            transform.SetPositionAndRotation(position, rotation);
            transform.localScale = Vector3.one * Mathf.Max(0.2f, visualScale);
            buriedPosition = position;
            buriedRotation = rotation;
            groundLevel = surfaceLevel;
            startingTrashAmount = Mathf.Max(1, trashAmount);
            remainingTrashAmount = startingTrashAmount;
            startsBuried = buried;
            baseDigDurationSeconds = Mathf.Max(0.1f, digDuration);
            scrapDefinitionId = scrapId;
            Physics.SyncTransforms();
            CalculateRestingPose();
            if (buried)
            {
                ApplyDigPose(0f);
            }
            else
            {
                isUnearthed = true;
                SetRestingPose();
            }
        }

        private void Awake()
        {
            buriedPosition = transform.position;
            buriedRotation = transform.rotation;
            cachedRenderers = GetComponentsInChildren<Renderer>(true);
            cachedColliders = GetComponentsInChildren<Collider>(true);
            CalculateRestingPose();
        }

        public override void OnStartClient()
        {
            base.OnStartClient();

            if (isCollected)
                ApplyCollectedState();
            else if (isUnearthed)
                SetRestingPose();
            else if (isFalling)
                BeginFallAnimation();
            else
                ApplyDigPose(digProgressPercent / 100f);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            remainingTrashAmount = Mathf.Max(1, startingTrashAmount);
            isCollected = false;
            if (!startsBuried)
            {
                isUnearthed = true;
                SetRestingPose();
            }
        }

        [Server]
        public void ServerAddDigger(PlayerTrashInventoryNetworkBehaviour player)
        {
            if (player == null || isFalling || isUnearthed || isCollected)
                return;

            if (diggers.Add(player))
                activeDiggerCount = (byte)diggers.Count;
        }

        [Server]
        public void ServerRemoveDigger(PlayerTrashInventoryNetworkBehaviour player)
        {
            if (player != null && diggers.Remove(player))
                activeDiggerCount = (byte)diggers.Count;
        }

        [Server]
        public int ServerTakeTrash(int requestedAmount)
        {
            if (!isUnearthed || isCollected || requestedAmount <= 0)
                return 0;

            var amount = Mathf.Min(requestedAmount, remainingTrashAmount);
            remainingTrashAmount -= amount;
            if (remainingTrashAmount == 0)
            {
                isCollected = true;
                diggers.Clear();
                activeDiggerCount = 0;
                ApplyCollectedState();
            }

            return amount;
        }

        private void Update()
        {
            if (isServer)
                ServerUpdateDigging();

            if (isCollected)
                return;

            if (isUnearthed)
            {
                SetRestingPose();
                return;
            }

            if (isFalling)
            {
                UpdateFallAnimation();
                return;
            }

            ApplyDigPose(digProgressPercent / 100f);
        }

        [Server]
        private void ServerUpdateDigging()
        {
            if (isCollected || isFalling || isUnearthed)
                return;

            if (diggers.Count == 0)
            {
                digProgress = 0f;
                if (digProgressPercent != 0)
                    digProgressPercent = 0;
                return;
            }

            var helperCount = diggers.Count - 1;
            var digDuration = baseDigDurationSeconds;
            if (diggers.Count > 0)
            {
                foreach (var digger in diggers)
                {
                    var robot = digger != null ? digger.GetComponent<PlayerRobotNetworkBehaviour>() : null;
                    if (robot != null)
                        digDuration = Mathf.Min(digDuration, robot.DigDurationSeconds);
                }
            }

            var timeReduction = Mathf.Min(
                1f - minimumDigDurationSeconds / Mathf.Max(0.1f, digDuration),
                helperCount * helperTimeReduction);
            var requiredDuration = Mathf.Max(
                minimumDigDurationSeconds,
                digDuration * (1f - timeReduction));

            digProgress = Mathf.Min(
                1f,
                digProgress + Time.deltaTime / requiredDuration);
            var percent = (byte)Mathf.FloorToInt(digProgress * 100f);
            if (percent != digProgressPercent)
                digProgressPercent = percent;

            if (digProgress < 1f)
                return;

            isFalling = true;
            foreach (var digger in diggers)
                digger.ServerClearDigTarget(this);
            diggers.Clear();
            activeDiggerCount = 0;
        }

        private void OnFallingChanged(bool _, bool isNowFalling)
        {
            if (isNowFalling)
                BeginFallAnimation();
        }

        private void OnUnearthedChanged(bool _, bool isNowUnearthed)
        {
            if (isNowUnearthed)
                SetRestingPose();
        }

        private void OnCollectedChanged(bool _, bool isNowCollected)
        {
            if (isNowCollected)
                ApplyCollectedState();
        }

        private void ApplyCollectedState()
        {
            if (cachedRenderers != null)
            {
                foreach (var cachedRenderer in cachedRenderers)
                {
                    if (cachedRenderer != null)
                        cachedRenderer.enabled = false;
                }
            }

            if (cachedColliders == null)
                return;

            foreach (var cachedCollider in cachedColliders)
            {
                if (cachedCollider != null)
                    cachedCollider.enabled = false;
            }
        }

        private void CalculateRestingPose()
        {
            var lowestBoundsY = float.PositiveInfinity;
            foreach (var cachedCollider in cachedColliders)
            {
                if (cachedCollider == null || !cachedCollider.enabled || cachedCollider.isTrigger)
                    continue;

                lowestBoundsY = Mathf.Min(lowestBoundsY, cachedCollider.bounds.min.y);
            }

            var liftToSurface = float.IsPositiveInfinity(lowestBoundsY)
                ? 0f
                : Mathf.Max(0f, groundLevel - lowestBoundsY + surfacePadding);

            restingPosition = buriedPosition + Vector3.up * liftToSurface;
            raisedPosition = restingPosition + Vector3.up * emergenceHeight;
        }

        private void ApplyDigPose(float progress)
        {
            transform.position = Vector3.Lerp(buriedPosition, raisedPosition, progress);
            transform.rotation = buriedRotation;
        }

        private void BeginFallAnimation()
        {
            transform.position = raisedPosition;
            transform.rotation = buriedRotation;
            fallElapsed = 0f;
        }

        private void UpdateFallAnimation()
        {
            fallElapsed += Time.deltaTime;
            var duration = Mathf.Max(0.1f, fallDurationSeconds);
            var normalizedTime = Mathf.Clamp01(fallElapsed / duration);
            var easedTime = normalizedTime * normalizedTime;
            transform.position = Vector3.Lerp(raisedPosition, restingPosition, easedTime);
            transform.rotation = buriedRotation;

            if (normalizedTime >= 1f)
            {
                SetRestingPose();
                if (isServer)
                    isUnearthed = true;
            }
        }

        private void SetRestingPose()
        {
            transform.position = restingPosition;
            transform.rotation = buriedRotation;
        }
    }
}
