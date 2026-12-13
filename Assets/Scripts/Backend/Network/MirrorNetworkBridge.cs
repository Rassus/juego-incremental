using UnityEngine;

namespace Incremental.Backend.Network
{
    /// <summary>
    /// Placeholder del bridge Mirror + Steam.
    /// Cuando se importe Mirror, este componente se sustituye por NetworkBehaviour + RPCs.
    /// </summary>
    public sealed class MirrorNetworkBridge : MonoBehaviour
    {
        [SerializeField] private int maxPlayers = Session.SessionConfig.MaxPlayers;
        [SerializeField] private uint steamAppId = Session.SessionConfig.SteamAppIdPlaceholder;

        public int MaxPlayers => maxPlayers;
        public uint SteamAppId => steamAppId;

        public void LogSetupHint()
        {
            Debug.Log(
                "[Amazorra] Para multiplayer Steam: instala Mirror (git) + FizzySteamworks + Steamworks. " +
                $"MaxPlayers={maxPlayers}, AppId={steamAppId}. Ver Frontend/README.md.");
        }
    }
}
