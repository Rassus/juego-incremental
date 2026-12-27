using Incremental.Backend.Definitions;
using TMPro;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    public sealed class StationMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text hintText;

        private PlayerRobotNetworkBehaviour localRobot;
        private WorkshopStationNetworkBehaviour workshop;
        private ShopStationNetworkBehaviour shop;
        private UpgradeStationNetworkBehaviour upgrade;
        private RechargeStationNetworkBehaviour recharge;
        private int selectedSlot;
        private float nextRechargeRequestTime;
        private bool editingHelper;

        public bool IsOpen => menuPanel != null && menuPanel.activeSelf;

        private void Awake()
        {
            EnsureMenuUi();
            if (menuPanel != null)
                menuPanel.SetActive(false);
        }

        private void EnsureMenuUi()
        {
            if (menuPanel != null && titleText != null && bodyText != null)
                return;

            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
                canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
                return;

            menuPanel = new GameObject("StationMenuPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            menuPanel.transform.SetParent(canvas.transform, false);
            var rect = menuPanel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(520f, 280f);
            menuPanel.GetComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.78f);
            titleText = CreateLabel(menuPanel.transform, "StationTitle", new Vector2(0f, 100f), 28);
            bodyText = CreateLabel(menuPanel.transform, "StationBody", new Vector2(0f, 10f), 20);
            hintText = CreateLabel(menuPanel.transform, "StationHint", new Vector2(0f, -100f), 16);
        }

        private static TMP_Text CreateLabel(Transform parent, string name, Vector2 position, int size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(480f, 80f);
            rect.anchoredPosition = position;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
            return text;
        }

        private void Update()
        {
            if (!IsOpen)
                return;

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E))
            {
                Close();
                return;
            }

            HandleSlotSelection();
            HandleStationHotkeys();
            Refresh();
        }

        public void OpenWorkshop(WorkshopStationNetworkBehaviour station, PlayerRobotNetworkBehaviour robot)
        {
            workshop = station;
            shop = null;
            upgrade = null;
            recharge = null;
            Open(robot, "Taller");
        }

        public void OpenShop(ShopStationNetworkBehaviour station, PlayerRobotNetworkBehaviour robot)
        {
            shop = station;
            workshop = null;
            upgrade = null;
            recharge = null;
            Open(robot, "Tienda");
        }

        public void OpenUpgrade(UpgradeStationNetworkBehaviour station, PlayerRobotNetworkBehaviour robot)
        {
            upgrade = station;
            workshop = null;
            shop = null;
            recharge = null;
            Open(robot, "Estación de mejoras");
        }

        public void OpenRecharge(RechargeStationNetworkBehaviour station, PlayerRobotNetworkBehaviour robot)
        {
            recharge = station;
            workshop = null;
            shop = null;
            upgrade = null;
            Open(robot, "Estación de recarga");
        }

        public void Close()
        {
            if (menuPanel != null)
                menuPanel.SetActive(false);
            workshop = null;
            shop = null;
            upgrade = null;
            recharge = null;
            editingHelper = false;
        }

        private void Open(PlayerRobotNetworkBehaviour robot, string title)
        {
            localRobot = robot;
            if (menuPanel != null)
                menuPanel.SetActive(true);
            if (titleText != null)
                titleText.text = title;
            Refresh();
        }

        private void HandleSlotSelection()
        {
            for (var i = 0; i < RobotSlotNames.Count; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                    selectedSlot = i;
            }
        }

        private void HandleStationHotkeys()
        {
            if (localRobot == null)
                return;

            var slot = (RobotSlot)selectedSlot;
            var catalog = CatalogLookup.ResolveActiveCatalog();
            var equippedId = localRobot.GetEquippedPartId(slot);
            if (editingHelper)
            {
                foreach (var helper in FindObjectsByType<HelperRobotNetworkBehaviour>(FindObjectsSortMode.None))
                {
                    if (helper != null && helper.OwnerNetId == localRobot.netId)
                        equippedId = helper.GetEquippedPartId(slot);
                }
            }

            var equipped = CatalogLookup.FindPart(catalog, equippedId);

            if (workshop != null)
            {
                if (Input.GetKeyDown(KeyCode.H))
                    editingHelper = !editingHelper;
                if (Input.GetKeyDown(KeyCode.C) && equipped != null && !string.IsNullOrEmpty(equipped.NextTierPartId))
                    localRobot.RequestCraftPart(equipped.NextTierPartId);
                if (Input.GetKeyDown(KeyCode.F) && equipped != null && !string.IsNullOrEmpty(equipped.NextTierPartId))
                {
                    if (editingHelper)
                        localRobot.RequestEquipHelperPart(slot, equipped.NextTierPartId);
                    else
                        localRobot.RequestEquipPart(slot, equipped.NextTierPartId);
                }
                if (Input.GetKeyDown(KeyCode.R))
                    localRobot.RequestBuildHelper(workshop.DefaultHelperRobotId);
                if (Input.GetKeyDown(KeyCode.Y))
                    localRobot.RequestBuildHelper("helper_planter");
                if (Input.GetKeyDown(KeyCode.T))
                    localRobot.RequestUnlock("helper_cleaner");
                if (Input.GetKeyDown(KeyCode.G))
                    localRobot.RequestUnlock("helper_planter");
            }
            else if (shop != null)
            {
                if (Input.GetKeyDown(KeyCode.C) && equipped != null && !string.IsNullOrEmpty(equipped.NextTierPartId))
                    localRobot.RequestBuyPart(equipped.NextTierPartId);
                if (Input.GetKeyDown(KeyCode.V))
                    localRobot.RequestSellScrap();
                if (Input.GetKeyDown(KeyCode.B))
                    localRobot.RequestBuySeeds();
                if (Input.GetKeyDown(KeyCode.U))
                    localRobot.RequestUnlock("helper_planter");
            }
            else if (upgrade != null && Input.GetKeyDown(KeyCode.C))
            {
                localRobot.RequestUpgrade(slot);
            }
            else if (recharge != null && Time.unscaledTime >= nextRechargeRequestTime)
            {
                nextRechargeRequestTime = Time.unscaledTime + 0.2f;
                localRobot.RequestRecharge();
            }
        }

        private void Refresh()
        {
            if (bodyText == null || localRobot == null)
                return;

            var catalog = CatalogLookup.ResolveActiveCatalog();
            var slot = (RobotSlot)selectedSlot;
            var equippedId = localRobot.GetEquippedPartId(slot);
            if (editingHelper)
            {
                foreach (var helper in FindObjectsByType<HelperRobotNetworkBehaviour>(FindObjectsSortMode.None))
                {
                    if (helper != null && helper.OwnerNetId == localRobot.netId)
                        equippedId = helper.GetEquippedPartId(slot);
                }
            }

            var part = CatalogLookup.FindPart(catalog, equippedId);
            var next = part != null ? CatalogLookup.FindPart(catalog, part.NextTierPartId) : null;

            bodyText.text =
                $"Chatarra: {localRobot.Scrap:0} | Créditos: {localRobot.Credits:0}\n" +
                $"Batería: {localRobot.BatteryPercent}% | Ayudantes: {localRobot.HelperCount}\n" +
                $"Objetivo: {(editingHelper ? "Robot construido" : "Tu robot")}\n" +
                $"Ranura {selectedSlot + 1}: {RobotSlotNames.DisplayName(slot)}\n" +
                $"Parte: {(part != null ? part.DisplayName : equippedId)}\n" +
                $"Siguiente: {(next != null ? next.DisplayName : "Máximo")}";

            if (hintText == null)
                return;

            if (workshop != null)
                hintText.text = "1-8 ranura | H tu/ayudante | C construir | F equipar | R/Y robots | T/G desbloquear | E/Esc cerrar";
            else if (shop != null)
                hintText.text = "1-8 ranura | C comprar parte | V vender chatarra | B semillas | U desbloquear | E/Esc cerrar";
            else if (upgrade != null)
                hintText.text = "1-8 ranura | C mejorar parte | E/Esc cerrar";
            else
                hintText.text = "Mantén la estación para recargar | E/Esc cerrar";
        }
    }
}
