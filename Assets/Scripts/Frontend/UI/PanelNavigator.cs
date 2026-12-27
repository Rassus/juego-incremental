using UnityEngine;

namespace Incremental.Frontend.UI
{
    public sealed class PanelNavigator : MonoBehaviour
    {
        private static bool showHostRoomOnNextLoad;

        [Header("Paneles")]
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject lobbyPanel;
        [SerializeField] private GameObject roomBrowserPanel;
        [SerializeField] private GameObject hostPanel;

        private void Awake()
        {
            if (!HasRequiredPanels())
            {
                enabled = false;
                return;
            }

            if (showHostRoomOnNextLoad)
            {
                showHostRoomOnNextLoad = false;
                ShowHostRoom();
            }
            else
            {
                ShowMainMenu();
            }
        }

        public static void ShowHostRoomOnNextLoad()
        {
            showHostRoomOnNextLoad = true;
        }

        public void ShowMainMenu()
        {
            if (!HasRequiredPanels()) return;

            mainMenuPanel.SetActive(true);
            lobbyPanel.SetActive(false);
        }

        public void ShowLobbyBrowser()
        {
            if (!HasRequiredPanels()) return;

            mainMenuPanel.SetActive(false);
            lobbyPanel.SetActive(true);
            roomBrowserPanel.SetActive(true);
            hostPanel.SetActive(false);
        }

        public void ShowHostRoom()
        {
            if (!HasRequiredPanels()) return;

            mainMenuPanel.SetActive(false);
            lobbyPanel.SetActive(true);
            roomBrowserPanel.SetActive(false);
            hostPanel.SetActive(true);
        }

        private bool HasRequiredPanels()
        {
            if (mainMenuPanel != null &&
                lobbyPanel != null &&
                roomBrowserPanel != null &&
                hostPanel != null)
            {
                return true;
            }

            Debug.LogError(
                "PanelNavigator requiere Main Menu, Lobby, Room Browser y Host Panel asignados.",
                this);
            return false;
        }
    }
}
