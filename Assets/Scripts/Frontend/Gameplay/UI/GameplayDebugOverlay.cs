using Incremental.Backend.Host;
using Incremental.Backend.Session;
using Mirror;
using TMPro;
using UnityEngine;

namespace Incremental.Frontend.Gameplay
{
    public sealed class GameplayDebugOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject debugPanel;
        [SerializeField] private TMP_Text fpsText;
        [SerializeField] private TMP_Text connectionStatusText;
        [SerializeField] private TMP_Text playersText;
        [SerializeField, Min(0.1f)] private float refreshInterval = 0.5f;

        private float elapsedTime;
        private int frameCount;
        private ILobbyService lobbyService;

        private void Awake()
        {
            if (debugPanel == null || fpsText == null ||
                connectionStatusText == null || playersText == null)
            {
                Debug.LogError(
                    "GameplayDebugOverlay requiere el panel y sus tres textos asignados.",
                    this);
                enabled = false;
                return;
            }

            debugPanel.SetActive(false);
        }

        private void Start()
        {
            var backendHost = GameBackendHost.Instance;
            if (backendHost != null)
            {
                lobbyService = backendHost.Lobby;
                if (lobbyService != null)
                    lobbyService.StateChanged += RefreshConnectionStatus;
            }

            RefreshConnectionStatus();
        }

        private void OnDestroy()
        {
            if (lobbyService != null)
                lobbyService.StateChanged -= RefreshConnectionStatus;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F3))
                TogglePanel();

            if (!debugPanel.activeSelf)
                return;

            elapsedTime += Time.unscaledDeltaTime;
            frameCount++;

            if (elapsedTime < refreshInterval)
                return;

            var fps = frameCount / elapsedTime;
            var millisecondsPerFrame = 1000f / fps;
            fpsText.text = $"FPS: {fps:0} ({millisecondsPerFrame:0.0} ms)";
            elapsedTime = 0f;
            frameCount = 0;
            RefreshConnectionStatus();
        }

        public void TogglePanel()
        {
            if (debugPanel != null)
            {
                debugPanel.SetActive(!debugPanel.activeSelf);
                RefreshConnectionStatus();
            }
        }

        private void RefreshConnectionStatus()
        {
            if (connectionStatusText == null)
                return;

            var steamStatus = lobbyService == null || !lobbyService.IsAvailable
                ? "Steam: desconectado"
                : lobbyService.IsInLobby
                    ? $"Steam: lobby {lobbyService.LobbyId}"
                    : "Steam: conectado, sin lobby";

            var networkManager = NetworkManager.singleton;
            var gameStatus = networkManager == null || !networkManager.isNetworkActive
                ? "Mirror: sin partida"
                : NetworkServer.active
                    ? "Mirror: host activo"
                    : "Mirror: cliente activo";

            connectionStatusText.text =
                $"{steamStatus}\n{gameStatus}\nEconomía: local (aún no sincronizada)";
            playersText.text =
                $"Jugadores visibles: {FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None).Length}";
        }
    }
}
