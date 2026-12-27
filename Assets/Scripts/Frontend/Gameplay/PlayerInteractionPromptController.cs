using Mirror;
using TMPro;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    public sealed class PlayerInteractionPromptController : MonoBehaviour
    {
        private const string InteractionPrompt = "[E] Interactuar";

        [SerializeField] private TMP_Text promptText;
        [SerializeField] private TMP_Text trashInventoryText;
        [SerializeField] private TMP_Text sharedScrapText;
        [SerializeField] private TMP_Text seedInventoryText;
        [SerializeField, Min(0.1f)] private float interactionRange = 8f;
        [SerializeField] private LayerMask interactionLayers = ~0;

        private readonly RaycastHit[] raycastHits = new RaycastHit[64];
        private PlayerTrashInventoryNetworkBehaviour localInventory;
        private WorldInteractable currentInteractable;
        private TrashPileNetworkBehaviour currentTrashPile;
        private RefineryNetworkBehaviour currentRefinery;
        private ScrapPickupNetworkBehaviour currentScrapPickup;
        private FarmerShopNetworkBehaviour currentFarmerShop;
        private TrashPileNetworkBehaviour activeDigPile;
        private float timeUntilDigHeartbeat;
        private bool mustReleaseInteractKey;
        private bool hasLoggedMissingCamera;

        private void Awake()
        {
            if (promptText == null || trashInventoryText == null)
            {
                Debug.LogError(
                    "PlayerInteractionPromptController requiere asignar los textos del aviso y del inventario.",
                    this);
                enabled = false;
                return;
            }

            promptText.gameObject.SetActive(false);
            trashInventoryText.gameObject.SetActive(true);
        }

        private void Update()
        {
            localInventory = FindLocalInventory();
            if (localInventory == null)
            {
                StopDigging();
                SetCurrentInteractable(null, null, null, null, null);
                trashInventoryText.text = "Basura: --/--";
                if (sharedScrapText != null)
                    sharedScrapText.text = "Chatarra compartida: --";
                if (seedInventoryText != null)
                    seedInventoryText.text = "Semillas: --";
                return;
            }

            trashInventoryText.text =
                $"Basura: {localInventory.TrashCount}/{localInventory.TrashCapacity}\n" +
                $"Cinturón [{localInventory.ActiveBeltSlot + 1}]: " +
                $"{localInventory.ActiveBeltToolName} (1/2) | " +
                $"Semillas: {localInventory.TotalSeedCount} | " +
                $"Materiales: {localInventory.TotalMaterialCount} | " +
                $"Energía: {localInventory.StaminaPercent}%";
            if (sharedScrapText != null)
            {
                var farmer = FarmerShopNetworkBehaviour.Instance;
                sharedScrapText.text = farmer != null
                    ? $"Chatarra compartida: {farmer.SharedScrap}"
                    : "Chatarra compartida: --";
            }

            if (seedInventoryText != null)
                seedInventoryText.text = $"Semillas: {localInventory.TotalSeedCount}";

            var interactionCamera = Camera.main;
            if (interactionCamera == null)
            {
                if (!hasLoggedMissingCamera)
                {
                    Debug.LogError(
                        "PlayerInteractionPromptController requiere una cámara con el tag MainCamera.",
                        this);
                    hasLoggedMissingCamera = true;
                }

                StopDigging();
                SetCurrentInteractable(null, null, null, null, null);
                return;
            }

            var ray = interactionCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            FindCurrentInteractable(ray);
            HandleBeltInput();
            HandleInteractionInput(ray.direction);
            RefreshPrompt();
        }

        private void OnDisable()
        {
            StopDigging();
            currentInteractable = null;
            currentTrashPile = null;
            currentRefinery = null;
            currentScrapPickup = null;
            currentFarmerShop = null;
            if (promptText != null)
                promptText.gameObject.SetActive(false);
        }

        private PlayerTrashInventoryNetworkBehaviour FindLocalInventory()
        {
            if (localInventory != null &&
                (!NetworkClient.active || localInventory.isLocalPlayer))
            {
                return localInventory;
            }

            localInventory = null;
            var players = FindObjectsByType<PlayerTrashInventoryNetworkBehaviour>(
                FindObjectsSortMode.None);

            foreach (var player in players)
            {
                if (NetworkClient.active && !player.isLocalPlayer)
                    continue;

                localInventory = player;
                break;
            }

            return localInventory;
        }

        private void FindCurrentInteractable(Ray ray)
        {
            var hitCount = Physics.RaycastNonAlloc(
                ray,
                raycastHits,
                interactionRange,
                interactionLayers,
                QueryTriggerInteraction.Ignore);

            Collider nearestCollider = null;
            var nearestDistance = float.MaxValue;
            var playerTransform = localInventory.transform;

            for (var i = 0; i < hitCount; i++)
            {
                var hit = raycastHits[i];
                if (hit.collider == null)
                    continue;

                var hitTransform = hit.collider.transform;
                if (hitTransform == playerTransform || hitTransform.IsChildOf(playerTransform))
                    continue;

                if (hit.distance >= nearestDistance)
                    continue;

                nearestDistance = hit.distance;
                nearestCollider = hit.collider;
            }

            var nearestInteractable = nearestCollider != null
                ? nearestCollider.GetComponentInParent<WorldInteractable>()
                : null;
            if (nearestInteractable != null && !nearestInteractable.isActiveAndEnabled)
                nearestInteractable = null;

            var nearestTrashPile = nearestCollider != null
                ? nearestCollider.GetComponentInParent<TrashPileNetworkBehaviour>()
                : null;
            if (nearestTrashPile != null && nearestTrashPile.IsCollected)
            {
                nearestInteractable = null;
                nearestTrashPile = null;
            }

            var nearestRefinery = nearestCollider != null
                ? nearestCollider.GetComponentInParent<RefineryNetworkBehaviour>()
                : null;
            var nearestScrapPickup = nearestCollider != null
                ? nearestCollider.GetComponentInParent<ScrapPickupNetworkBehaviour>()
                : null;
            var nearestFarmerShop = nearestCollider != null
                ? nearestCollider.GetComponentInParent<FarmerShopNetworkBehaviour>()
                : null;

            if (nearestInteractable == null)
            {
                nearestTrashPile = null;
                nearestRefinery = null;
                nearestScrapPickup = null;
                nearestFarmerShop = null;
            }

            SetCurrentInteractable(
                nearestInteractable,
                nearestTrashPile,
                nearestRefinery,
                nearestScrapPickup,
                nearestFarmerShop);
        }

        private void HandleInteractionInput(Vector3 aimDirection)
        {
            var interactKeyHeld = Input.GetKey(KeyCode.E);

            if (Input.GetKeyUp(KeyCode.E))
                mustReleaseInteractKey = false;

            if (activeDigPile != null &&
                (!interactKeyHeld ||
                 currentTrashPile != activeDigPile ||
                 activeDigPile.IsFalling ||
                 activeDigPile.IsUnearthed ||
                 activeDigPile.IsCollected))
            {
                StopDigging();
                if (interactKeyHeld)
                    mustReleaseInteractKey = true;
            }

            if (Input.GetKeyDown(KeyCode.E) &&
                !mustReleaseInteractKey &&
                currentTrashPile != null)
            {
                if (currentTrashPile.IsUnearthed)
                {
                    localInventory.RequestCollectTrash(currentTrashPile, aimDirection);
                }
                else if (!currentTrashPile.IsFalling)
                {
                    activeDigPile = currentTrashPile;
                    timeUntilDigHeartbeat = 0f;
                }
            }
            else if (Input.GetKeyDown(KeyCode.E) && !mustReleaseInteractKey)
            {
                if (currentScrapPickup != null)
                    localInventory.RequestCollectScrap(currentScrapPickup, aimDirection);
                else if (currentRefinery != null)
                    localInventory.RequestUseRefinery(currentRefinery, aimDirection);
                else if (currentFarmerShop != null)
                    localInventory.RequestBuySeeds(currentFarmerShop, aimDirection);
            }

            if (activeDigPile != null && interactKeyHeld &&
                Time.unscaledTime >= timeUntilDigHeartbeat)
            {
                localInventory.RequestDigging(activeDigPile, aimDirection);
                timeUntilDigHeartbeat = Time.unscaledTime + 0.1f;
            }
        }

        private void HandleBeltInput()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1))
                localInventory.RequestSelectBeltSlot(0);
            else if (Input.GetKeyDown(KeyCode.Alpha2))
                localInventory.RequestSelectBeltSlot(1);
        }

        private void RefreshPrompt()
        {
            if (currentTrashPile == null && currentInteractable == null)
            {
                promptText.gameObject.SetActive(false);
                return;
            }

            promptText.text = InteractionPrompt;
            promptText.gameObject.SetActive(true);
        }

        private void SetCurrentInteractable(
            WorldInteractable interactable,
            TrashPileNetworkBehaviour trashPile,
            RefineryNetworkBehaviour refinery,
            ScrapPickupNetworkBehaviour scrapPickup,
            FarmerShopNetworkBehaviour farmerShop)
        {
            if (currentInteractable == interactable &&
                currentTrashPile == trashPile &&
                currentRefinery == refinery &&
                currentScrapPickup == scrapPickup &&
                currentFarmerShop == farmerShop)
                return;

            if (activeDigPile != null && activeDigPile != trashPile)
            {
                StopDigging();
                if (Input.GetKey(KeyCode.E))
                    mustReleaseInteractKey = true;
            }

            currentInteractable = interactable;
            currentTrashPile = trashPile;
            currentRefinery = refinery;
            currentScrapPickup = scrapPickup;
            currentFarmerShop = farmerShop;
        }

        private void StopDigging()
        {
            if (activeDigPile == null)
                return;

            if (localInventory != null)
                localInventory.RequestStopDigging();

            activeDigPile = null;
        }
    }
}
