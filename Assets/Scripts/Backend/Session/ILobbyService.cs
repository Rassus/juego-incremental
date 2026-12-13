using System;

namespace Incremental.Backend.Session
{
    /// <summary>
    /// Abstracción de lobby. Steam implementará invites; Local sirve para SP/dev.
    /// </summary>
    public interface ILobbyService
    {
        bool IsAvailable { get; }
        event Action<string> InviteReceived;

        bool CreateLobby();
        bool LeaveLobby();
        /// <summary>Abre el diálogo nativo de invitar amigos (Steam Overlay).</summary>
        bool OpenInviteFriends();
    }

    public sealed class LocalLobbyService : ILobbyService
    {
        public bool IsAvailable => true;
        public event Action<string> InviteReceived;

        public bool CreateLobby() => true;
        public bool LeaveLobby() => true;
        public bool OpenInviteFriends()
        {
            // Sin Steam: no-op. El front puede mostrar un mensaje.
            InviteReceived?.Invoke(null);
            return false;
        }
    }

    /// <summary>
    /// Stub Steam: se cableará con Facepunch/Steamworks + FizzySteamworks en Unity.
    /// </summary>
    public sealed class SteamLobbyService : ILobbyService
    {
        public bool IsAvailable => false;
        public event Action<string> InviteReceived;

        public uint AppId { get; }

        public SteamLobbyService(uint appId = SessionConfig.SteamAppIdPlaceholder)
        {
            AppId = appId;
        }

        public bool CreateLobby()
        {
            UnityEngine.Debug.LogWarning(
                $"[Amazorra] SteamLobbyService stub (AppId={AppId}). Instala Steamworks + FizzySteamworks.");
            return false;
        }

        public bool LeaveLobby() => true;

        public bool OpenInviteFriends()
        {
            UnityEngine.Debug.LogWarning("[Amazorra] Invite Steam no disponible hasta integrar Steamworks.");
            return false;
        }
    }
}
