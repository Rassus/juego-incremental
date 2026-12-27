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
        [SerializeField] private TMP_Text scrapCreditsText;
        [SerializeField] private TMP_Text seedInventoryText;
        [SerializeField] private StationMenuController stationMenu;
        [SerializeField, Min(0.1f)] private float interactionRange = 8f;
        [SerializeField] private LayerMask interactionLayers = ~0;

        private readonly RaycastHit[] raycastHits = new RaycastHit[64];
        private PlayerTrashInventoryNetworkBehaviour localInventory;
        private PlayerRobotNetworkBehaviour localRobot;
        private WorldInteractable currentInteractable;
        private TrashPileNetworkBehaviour currentTrashPile;
        private RefineryNetworkBehaviour currentRefinery;
        private ScrapPickupNetworkBehaviour currentScrapPickup;
        private ShopStationNetworkBehaviour currentShop;
        private WorkshopStationNetworkBehaviour currentWorkshop;
        private UpgradeStationNetworkBehaviour currentUpgrade;
        private RechargeStationNetworkBehaviour currentRecharge;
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
            if (stationMenu == null)
                stationMenu = FindFirstObjectByType<StationMenuController>();
        }

        private void Update()
        {
            localInventory = FindLocalInventory();
            localRobot = localInventory != null
                ? localInventory.GetComponent<PlayerRobotNetworkBehaviour>()
                : null;
            if (localInventory == null)
            {
                StopDigging();
                SetCurrentInteractable(null, null, null, null);
                trashInventoryText.text = "Basura: --/--";
                if (scrapCreditsText != null)
                    scrapCreditsText.text = "Chatarra: --";
                if (seedInventoryText != null)
                    seedInventoryText.text = "Semillas: --";
                return;
            }

            if (stationMenu != null && stationMenu.IsOpen)
                return;

            var battery = localRobot != null ? localRobot.BatteryPercent : 0;
            var seedCapacity = localRobot != null ? localRobot.SeedCapacity : 0;
            trashInventoryText.text =
                $"Basura: {localInventory.TrashCount}/{localInventory.TrashCapacity}\n" +
                $"Semillas: {localInventory.TotalSeedCount}/{seedCapacity} | " +
                $"Batería: {battery}%";
            if (scrapCreditsText != null)
            {
                scrapCreditsText.text = localRobot != null
                    ? $"Chatarra: {localRobot.Scrap:0} | Créditos: {localRobot.Credits:0}"
                    : "Chatarra: --";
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
                SetCurrentInteractable(null, null, null, null);
                return;
            }

            var ray = interactionCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            FindCurrentInteractable(ray);
            HandleRobotHotkeys();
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
            currentShop = null;
            currentWorkshop = null;
            currentUpgrade = null;
            currentRecharge = null;
            if (stationMenu != null)
                stationMenu.Close();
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
            currentShop = nearestCollider != null
                ? nearestCollider.GetComponentInParent<ShopStationNetworkBehaviour>()
                : null;
            currentWorkshop = nearestCollider != null
                ? nearestCollider.GetComponentInParent<WorkshopStationNetworkBehaviour>()
                : null;
            currentUpgrade = nearestCollider != null
                ? nearestCollider.GetComponentInParent<UpgradeStationNetworkBehaviour>()
                : null;
            currentRecharge = nearestCollider != null
                ? nearestCollider.GetComponentInParent<RechargeStationNetworkBehaviour>()
                : null;

            if (nearestInteractable == null)
            {
                nearestTrashPile = null;
                nearestRefinery = null;
                nearestScrapPickup = null;
                currentShop = null;
                currentWorkshop = null;
                currentUpgrade = null;
                currentRecharge = null;
            }

            SetCurrentInteractable(
                nearestInteractable,
                nearestTrashPile,
                nearestRefinery,
                nearestScrapPickup);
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
                else if (currentShop != null && stationMenu != null && localRobot != null)
                    stationMenu.OpenShop(currentShop, localRobot);
                else if (currentWorkshop != null && stationMenu != null && localRobot != null)
                    stationMenu.OpenWorkshop(currentWorkshop, localRobot);
                else if (currentUpgrade != null && stationMenu != null && localRobot != null)
                    stationMenu.OpenUpgrade(currentUpgrade, localRobot);
                else if (currentRecharge != null && stationMenu != null && localRobot != null)
                    stationMenu.OpenRecharge(currentRecharge, localRobot);
            }

            if (activeDigPile != null && interactKeyHeld &&
                Time.unscaledTime >= timeUntilDigHeartbeat)
            {
                localInventory.RequestDigging(activeDigPile, aimDirection);
                timeUntilDigHeartbeat = Time.unscaledTime + 0.1f;
            }
        }

        private void HandleRobotHotkeys()
        {
            if (localRobot == null)
                return;

            if (Input.GetKeyDown(KeyCode.F))
                localRobot.RequestPortableRefine();
            if (Input.GetKeyDown(KeyCode.Q))
                localRobot.RequestPlantSeed("ceiba_joven");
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
            ScrapPickupNetworkBehaviour scrapPickup)
        {
            if (currentInteractable == interactable &&
                currentTrashPile == trashPile &&
                currentRefinery == refinery &&
                currentScrapPickup == scrapPickup)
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
