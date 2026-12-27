using Incremental.Backend.Host;
using Incremental.Backend.Session;
using Mirror;
using UnityEngine;

namespace Incremental.Backend.Network
{
    public sealed class SteamLobbyNetworkLauncher : MonoBehaviour
    {
        [SerializeField] private NetworkManager networkManager;

        private ILobbyService lobbyService;

        private void Start()
        {
            var backend = GameBackendHost.Instance;
            if (backend == null || backend.Lobby == null)
            {
                Debug.LogError("GameBackendHost o el servicio de lobby no está disponible.", this);
                enabled = false;
                return;
            }

            lobbyService = backend.Lobby;
            lobbyService.StateChanged += OnLobbyStateChanged;
            OnLobbyStateChanged();
        }

        private void OnDestroy()
        {
            if (lobbyService == null)
                return;

            lobbyService.StateChanged -= OnLobbyStateChanged;
        }

        public void StartGameFromLobby()
        {
            if (!TryGetLobbyHost(out _))
                return;

            if (!lobbyService.IsOwner)
            {
                Debug.LogWarning("[Amazorra][Network] Solo el host puede iniciar la partida.", this);
                return;
            }

            if (!lobbyService.AreAllMembersReady)
            {
                Debug.LogWarning(
                    "[Amazorra][Network] No se puede iniciar hasta que todos los miembros estén listos.",
                    this);
                return;
            }

            if (!TryGetNetworkManager())
                return;

            if (networkManager.isNetworkActive)
            {
                Debug.LogWarning("[Amazorra][Network] Ya hay una sesión Mirror activa.", this);
                return;
            }

            if (!lobbyService.RequestGameStart())
            {
                Debug.LogWarning("[Amazorra][Network] Steam no aceptó la solicitud de inicio.", this);
                return;
            }

            StartHost();
        }

        private void OnLobbyStateChanged()
        {
            if (lobbyService != null && lobbyService.IsGameStarted)
                OnGameStarted();
        }

        private void OnGameStarted()
        {
            if (lobbyService == null || lobbyService.IsOwner)
                return;

            if (!TryGetLobbyHost(out var lobbyHost))
                return;

            if (!TryGetNetworkManager())
                return;

            if (networkManager.isNetworkActive)
                return;

            networkManager.networkAddress = lobbyHost.SteamId.ToString();
            Debug.Log(
                $"[Amazorra][Network] El host inició la partida; conectando a {networkManager.networkAddress}.",
                this);
            networkManager.StartClient();
        }

        private void StartHost()
        {
            if (!TryGetNetworkManager())
                return;

            if (networkManager.isNetworkActive)
            {
                Debug.LogWarning("[Amazorra][Network] Ya hay una sesión Mirror activa.", this);
                return;
            }

            networkManager.playerSpawnMethod = PlayerSpawnMethod.RoundRobin;
            Debug.Log("[Amazorra][Network] Iniciando partida como host Mirror.", this);
            networkManager.StartHost();
        }

        private bool TryGetNetworkManager()
        {
            if (networkManager == null)
                networkManager = NetworkManager.singleton;

            if (networkManager != null)
                return true;

            Debug.LogError(
                "SteamLobbyNetworkLauncher requiere un NetworkManager de Mirror.",
                this);
            return false;
        }

        private bool TryGetLobbyHost(out LobbyMemberInfo lobbyHost)
        {
            lobbyHost = null;
            if (lobbyService == null || !lobbyService.IsAvailable || !lobbyService.IsInLobby)
            {
                Debug.LogError(
                    "Para iniciar la partida, primero debes entrar a un lobby Steam activo.",
                    this);
                return false;
            }

            foreach (var member in lobbyService.Members)
            {
                if (member.IsHost)
                {
                    lobbyHost = member;
                    break;
                }
            }

            if (lobbyHost != null)
                return true;

            Debug.LogError(
                "No se encontró al host en los miembros del lobby. Espera a que Steam actualice la lista.",
                this);
            return false;
        }
    }
}
