using Incremental.Backend.Core;
using Incremental.Backend.Session;
using UnityEngine;

namespace Incremental.Backend.Network
{
    /// <summary>
    /// Orquesta lobby + bridge de red. En v1 usa loopback; Steam/Mirror en Fase 2.
    /// </summary>
    public sealed class NetworkSession
    {
        private readonly ILobbyService lobbyService;
        private readonly IGameNetworkBridge bridge;
        private GameSimulation simulation;

        public ILobbyService LobbyService => lobbyService;
        public IGameNetworkBridge Bridge => bridge;
        public bool IsOnlineReady => lobbyService is SteamLobbyService steam && steam.IsAvailable;

        public NetworkSession(ILobbyService lobbyService = null, IGameNetworkBridge bridge = null)
        {
            this.lobbyService = lobbyService ?? new LocalLobbyService();
            this.bridge = bridge ?? new LocalLoopbackBridge();
        }

        public void Bind(GameSimulation simulation)
        {
            this.simulation = simulation;
            bridge.BindSimulation(simulation);
        }

        public bool StartHostSession(string hostDisplayName)
        {
            if (simulation == null) return false;
            lobbyService.CreateLobby();
            simulation.CreateLobby(hostDisplayName);
            bridge.StartHost();
            return true;
        }

        public void StopSession()
        {
            bridge.Stop();
            lobbyService.LeaveLobby();
            simulation?.LeaveLobby();
        }

        public bool InviteFriends() => lobbyService.OpenInviteFriends();

        public static NetworkSession CreateDefault(SteamworksRuntime steamRuntime = null)
        {
            ILobbyService lobby = steamRuntime != null
                ? new SteamLobbyService(steamRuntime)
                : new LocalLobbyService();
            return new NetworkSession(lobby, new LocalLoopbackBridge());
        }
    }
}
