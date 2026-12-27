using Incremental.Backend.Host;
using Incremental.Backend.Session;
using UnityEngine;
using UnityEngine.UI;

namespace Incremental.Frontend.UI
{
    public sealed class LobbyReadyUIController : MonoBehaviour
    {
        [SerializeField] private Button readyButton;
        [SerializeField] private Toggle readyCheckBox;
        [SerializeField] private Button startGameButton;
        [SerializeField] private Color notReadyColor = new Color(0.8f, 0.15f, 0.15f, 1f);
        [SerializeField] private Color allReadyColor = new Color(0.15f, 0.65f, 0.2f, 1f);

        private ILobbyService lobbyService;

        private void Awake()
        {
            if (readyButton == null || readyCheckBox == null || startGameButton == null ||
                startGameButton.targetGraphic == null)
            {
                Debug.LogError(
                    "LobbyReadyUIController requiere ReadyButton, ReadyCheckBox y PlayGameButton con un Graphic asignados.",
                    this);
                enabled = false;
                return;
            }

            readyCheckBox.interactable = false;
            readyCheckBox.SetIsOnWithoutNotify(false);
            readyCheckBox.gameObject.SetActive(false);
            readyButton.gameObject.SetActive(false);
            startGameButton.gameObject.SetActive(false);
            readyButton.onClick.AddListener(ToggleReady);
        }

        private void Start()
        {
            if (GameBackendHost.Instance == null || GameBackendHost.Instance.Lobby == null)
            {
                Debug.LogError("GameBackendHost o el servicio de lobby no está disponible.", this);
                enabled = false;
                return;
            }

            lobbyService = GameBackendHost.Instance.Lobby;
            lobbyService.StateChanged += RefreshControls;
            lobbyService.MembersChanged += RefreshControls;
            RefreshControls();
        }

        private void OnDestroy()
        {
            readyButton?.onClick.RemoveListener(ToggleReady);

            if (lobbyService == null)
                return;

            lobbyService.StateChanged -= RefreshControls;
            lobbyService.MembersChanged -= RefreshControls;
        }

        private void ToggleReady()
        {
            if (lobbyService == null || !lobbyService.IsInLobby)
                return;

            if (!lobbyService.SetLocalMemberReady(!lobbyService.IsLocalMemberReady))
                Debug.LogWarning("[Amazorra][UI] No se pudo actualizar el estado de listo.", this);

            RefreshControls();
        }

        private void RefreshControls()
        {
            if (lobbyService == null)
                return;

            var inLobby = lobbyService.SupportsOnlineReadiness && lobbyService.IsInLobby;
            var allReady = inLobby && lobbyService.AreAllMembersReady;

            readyButton.gameObject.SetActive(inLobby);
            readyButton.interactable = inLobby && !lobbyService.IsGameStarted;
            readyCheckBox.gameObject.SetActive(inLobby);
            readyCheckBox.SetIsOnWithoutNotify(inLobby && lobbyService.IsLocalMemberReady);

            startGameButton.gameObject.SetActive(inLobby && lobbyService.IsOwner);
            startGameButton.interactable = allReady && lobbyService.IsOwner;
            SetStartButtonColor(allReady ? allReadyColor : notReadyColor);
        }

        private void SetStartButtonColor(Color color)
        {
            var colors = startGameButton.colors;
            colors.normalColor = color;
            colors.highlightedColor = color;
            colors.pressedColor = color;
            colors.selectedColor = color;
            colors.disabledColor = color;
            colors.colorMultiplier = 1f;
            startGameButton.colors = colors;
        }
    }
}
