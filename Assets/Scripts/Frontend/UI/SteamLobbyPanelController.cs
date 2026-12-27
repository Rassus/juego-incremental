using Incremental.Backend.Host;
using Incremental.Backend.Session;
using TMPro;
using UnityEngine;

namespace Incremental.Frontend.UI
{
    public sealed class SteamLobbyPanelController : MonoBehaviour
    {
        [SerializeField] private TMP_Text statusText;

        private ILobbyService lobbyService;

        private void Start()
        {
            if (statusText == null)
            {
                Debug.LogError("SteamLobbyPanelController requiere un texto de estado asignado.", this);
                enabled = false;
                return;
            }

            if (GameBackendHost.Instance == null || GameBackendHost.Instance.Lobby == null)
            {
                statusText.text = "GameBackendHost o el servicio de lobby no está disponible.";
                Debug.LogError(statusText.text, this);
                enabled = false;
                return;
            }

            lobbyService = GameBackendHost.Instance.Lobby;
            lobbyService.StateChanged += RefreshStatus;
            lobbyService.InviteReceived += OnInviteReceived;
            RefreshStatus();
        }

        private void OnDestroy()
        {
            if (lobbyService == null)
                return;

            lobbyService.StateChanged -= RefreshStatus;
            lobbyService.InviteReceived -= OnInviteReceived;
        }

        public void CreateLobby()
        {
            if (!EnsureLobbyService())
                return;

            if (!lobbyService.CreateLobby())
            {
                Debug.LogWarning($"[Amazorra][UI] No se inició la creación del lobby: {lobbyService.StatusMessage}");
                RefreshStatus();
            }
        }

        public void OpenInviteDialog()
        {
            if (!EnsureLobbyService())
                return;

            if (!lobbyService.OpenInviteFriends())
            {
                Debug.LogWarning($"[Amazorra][UI] No se abrió la invitación: {lobbyService.StatusMessage}");
                RefreshStatus();
            }
        }

        public void CopyLobbyId()
        {
            if (!EnsureLobbyService() || !lobbyService.IsInLobby)
            {
                Debug.LogWarning("[Amazorra][UI] No hay un Steam Lobby ID para copiar.");
                return;
            }

            GUIUtility.systemCopyBuffer = lobbyService.LobbyId;
            statusText.text = $"{lobbyService.StatusMessage}\nSteam Lobby ID copiado.";
            Debug.Log($"[Amazorra][UI] Steam Lobby ID copiado: {lobbyService.LobbyId}.");
        }

        public void LeaveLobby()
        {
            if (!EnsureLobbyService())
                return;

            if (!lobbyService.LeaveLobby())
                Debug.LogWarning($"[Amazorra][UI] No se abandonó el lobby: {lobbyService.StatusMessage}");

            RefreshStatus();
        }

        private bool EnsureLobbyService()
        {
            if (lobbyService != null)
                return true;

            Debug.LogError("SteamLobbyPanelController todavía no encontró el servicio de lobby.", this);
            return false;
        }

        private void RefreshStatus()
        {
            if (statusText == null || lobbyService == null)
                return;

            statusText.text = lobbyService.StatusMessage;
            if (lobbyService.IsInLobby)
            {
                statusText.text +=
                    $"\nSteam Lobby ID: {lobbyService.LobbyId}" +
                    "\nMarca Estoy listo; el host iniciará cuando todos estén preparados.";
            }
        }

        private void OnInviteReceived(string lobbyId)
        {
            statusText.text =
                $"Invitación recibida para el lobby {lobbyId}. " +
                "Solicitando unirse a la sala Steam...";
            Debug.Log($"[Amazorra][Steam] Solicitando unirse al lobby de la invitación {lobbyId}.");
        }
    }
}
